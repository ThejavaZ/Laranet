# ADR-0022: Provide an Identity-Based Permission Model

- **Status:** Proposed
- **Date:** 2026-12-25
- **Related:** [ADR-0012](0012-admin-boundary-and-prototype.md),
  [ADR-0013](0013-admin-architecture-and-security.md),
  [ADR-0016](0016-synthesized-operation-policies.md),
  [ADR-0017](0017-optional-standalone-admin-authentication.md),
  [Version 6 roadmap](../../roadmap/v6.md),
  [Enhancements analysis](../../ROADMAP-FRAMEWORK-ENHANCEMENTS.md)

## Context and Problem Statement

`NexoSchool` and the `laranet` template use ASP.NET Core Identity
(`AddIdentity<User, IdentityRole>`), which already owns users, password hashing,
`AspNetRoles`, `AspNetRoleClaims`, and `AspNetUserRoles`. Applications currently protect
endpoints with `[Authorize]` only. There is no first-class way to declare a named
permission such as `students.view`, assign it to a role, or grant an explicit exception
(or denial) directly to a user.

Earlier decisions (ADR-0012, ADR-0013, ADR-0017, `docs/architecture/ecosystem.md`,
`docs/roadmap/v6.md` §2.6) place `Laranet.Security` and a general authorization/role
system **out of scope**, allowing only policy-name conventions or an endpoint metadata
attribute that defer to native ASP.NET Core Authorization. A new ADR is required to
amend that boundary for **permissions only**, without re-entering authentication.

## Decision Drivers

- Never reinvent Identity: no users, passwords, roles, tokens, or role storage.
- Defer to native `IAuthorizationService`, `IAuthorizationPolicyProvider`, and
  `[Authorize]` semantics.
- Keep the package optional; do not make permissions mandatory in `laranet new`.
- Support multiple roles, direct user grants, and explicit denials with clear precedence.
- Avoid duplicated tables with two sources of truth for roles.

## Considered Options

- **Five new tables (`Roles`, `Permissions`, `RolePermissions`, `UserRoles`,
  `UserPermissions`).** Rejected: `Roles` and `UserRoles` duplicate Identity's
  `AspNetRoles` and `AspNetUserRoles`, breaking `RoleManager<IdentityRole>` and
  requiring a second role management path.
- **Only `[Authorize(Policy = "...")]` plus manual policy registration.** Already
  possible natively, but repeated wiring across endpoints and no direct user grants.
- **New optional `Laranet.Permission` integration over Identity + Authorization.**
  Chosen: three new tables, native policy integration, service API, and cache.

## Decision Outcome

Chosen option: **a new optional `Laranet.Permission` package that reuses Identity roles
and adds only permission-specific storage and authorization helpers**.

### Data model (three new tables)

| Table | Responsibility |
| --- | --- |
| `Permissions` | Permission catalog (`Id`, unique `Name` such as `students.view`, `Description`). |
| `RolePermissions` | Join between `AspNetRoles` and `Permissions`; unique `(RoleId, PermissionId)`. |
| `UserPermissions` | Direct grants and explicit denials (`UserId`, `PermissionId`, `IsDenied`, unique `(UserId, PermissionId)`). |

`AspNetRoles`, `AspNetRoleClaims`, and `AspNetUserRoles` from Identity remain the single
source of truth for roles and user-role membership. Role CRUD delegates to
`RoleManager<IdentityRole>`; no role model is introduced.

### Authorization and API

```csharp
[Permission("students.view")]
[HttpGet]
public IActionResult Index() => ...

await permissionService.AssignToRoleAsync("Administrator", "students.create");
await permissionService.RevokeFromRoleAsync("Administrator", "students.create");
await permissionService.AssignToUserAsync(userId, "students.delete");
await permissionService.DenyToUserAsync(userId, "students.delete");
var effective = await permissionService.GetEffectivePermissionsAsync(userId);
```

- `[Permission("...")]` implements `IAuthorizeData` (or maps to a policy name through a
  `PermissionPolicyProvider` following ADR-0016's pattern: explicit
  `AuthorizationOptions` registrations win).
- `PermissionAuthorizationHandler` + `PermissionRequirement` integrate with native
  `IAuthorizationService`; 401/403 handling stays native.
- Effective-permission precedence:
  **direct user denial > direct user grant > union of role grants > deny by default**.
- Permissions are cached in `IMemoryCache` with an in-process epoch/version invalidated
  on every mutation. Multi-node cache invalidation is out of scope for 0.x and must be
  documented.
- Deleting a permission or role cascades join rows only through explicit service
  operations with guards/warnings; no silent orphan rows.

### Relationship to prior decisions

This ADR **amends ADR-0012, ADR-0013, ADR-0017, `docs/architecture/ecosystem.md`
(`Laranet.Security`), and `docs/roadmap/v6.md` §2.6** strictly to allow a permission
catalog and authorization helpers over Identity. It does **not** introduce
`Laranet.Security`, an authentication engine, a user store, a role model, or a
replacement for ASP.NET Core Authorization. Admin's internal
`AdminAuthorizationPolicyProvider` and `AdminPermissionClaimTypes` remain unchanged and
independent.

## Consequences

### Positive

- Applications can express `[Permission("students.view")]` and direct user grants
  without writing a bespoke authorization handler per project.
- Identity stays the only user/role authority; no migration conflicts with existing
  `AspNet*` tables.
- Builds on native policies, claims, and handlers without breaking `[Authorize]`.

### Negative

- One more optional package, three more tables, and EF Core migrations in consuming
  applications.
- In-process cache invalidation does not propagate across multiple nodes; documented as
  a 1.x concern.
- Permission naming and deletion semantics become a long-term contract that must be
  documented and tested carefully.

## Confirmation

Integration tests with SQLite + Identity cover role grants, multiple roles, direct
grants, explicit denials, deny-by-default, cache invalidation, policy attributes, and
deletion guards. `laranet install:permission` (ADR-0023) is validated against a
generated project.
