# ADR-0017: Allow an Optional Standalone Admin Authentication Flow

- **Status:** Accepted — implemented, pending real-application validation
- **Date:** 2026-11-27
- **Amends:** The security model and authentication non-goal of
  [ADR-0013](0013-admin-architecture-and-security.md); it does not change that
  ADR's package boundary, resource registration, adapter contract, or Razor
  integration decisions.

## Context

ADR-0013 left authentication to the application:

> Does not create users, roles, cookies, tokens, password storage, or audit storage.

That was the right default: ASP.NET Core Identity (or an application's existing
scheme) owns credentials, and `IAdminAuthorization` only bridges to native
authorization policies.

In practice, adopting the panel on a fresh application still meant wiring
Identity, a user store, an `Admin.Products` policy, and an Identity UI login
page before a developer could see a single admin screen. The sample had to carry
a Development-only bypass (`RequireAssertion(_ => true)`), which is exactly the
kind of insecure default that must never ship.

The project also needs a path that does not require Identity for a small
internal tool, without forking the panel or shipping an anonymous demo.

## Decision

Authentication remains the **application's** responsibility and native ASP.NET
Core authorization stays the only authorization mechanism. On top of that, the
UI package may offer an **optional, opt-in standalone login** built entirely on
platform primitives:

1. **Opt-in registration.** `AddLaranetAdminAuthentication(...)` registers the
   flow; `AddLaranetAdmin()` does not. Applications using Identity or another
   scheme simply do not call it.
2. **Platform primitives only.** The flow uses `AddAuthentication` +
   `.AddCookie`, `ClaimsPrincipal`, antiforgery, `IStringLocalizer`, and
   `TimeProvider`-style clock abstractions. It does not introduce a new session
   store, token format, ORM, or role system.
3. **Provider-neutral contracts.** Credentials and secrets live behind
   `IAdminUserStore`, `IAdminPasswordHasher`, `IAdminPasswordResetTokenStore`,
   `IAdminPasswordResetSender`, `IAdminMfaProvider`, and `IAdminAuditSink`.
   The core and UI packages ship only no-op or in-memory defaults; persistence
   belongs to an integration package such as
   `Laranet.Admin.EntityFrameworkCore`.
4. **Native authorization is unchanged.** Whichever scheme authenticates the
   request, `IAdminAuthorization` resolves the resource's base or
   `Resource.Operation` policy through `IAuthorizationService`. The standalone
   flow never grants permissions by itself.
5. **Secure defaults.** Passwords use PBKDF2-SHA256; reset tokens are
   single-use, hashed, and short-lived; login is rate-limited; sessions carry a
   `SecurityStamp` that is revalidated on every request; TOTP MFA is available
   before a cookie is issued; and failures return a generic message.
6. **No `Laranet.Security`.** The flow lives in `Laranet.Admin.AspNetCore`
   because it is admin-specific. No general authentication, mail, storage, or
   audit package is created.

### Alternatives considered

- **Identity-only (status quo from ADR-0013)** — rejected as the *only* path:
  correct for applications that already have users, but it forces a heavy
  dependency and UI on internal tools, and it produced the sample's anonymous
  Development bypass.
- **A general-purpose `Laranet.Security` authentication system** — rejected:
  it violates ADR-0006's toolkit boundary and duplicates the platform.
- **Anonymous-by-default admin** — rejected: an admin panel must deny by
  default; the sample bypass was removed rather than documented as a feature.

## Consequences

### Positive

- A fresh application gets a working, secure login in one call.
- Identity-based applications are unaffected; the flow is fully optional.
- Every credential concern is replaceable through a provider-neutral
  interface, so EF Core, Dapper, or an external IdP can take over.
- The anonymous sample bypass is gone.

### Negative

- The package now ships password hashing, reset, and MFA logic that ADR-0013
  originally placed outside the admin surface; this increases the security
  review surface.
- In-memory stores are for development only; production must register a
  persistent `IAdminUserStore` and `IAdminPasswordResetSender`.
- Real-application validation and a formal security review are still required
  before the flow is considered stable.

## Validation gates

Before the standalone flow is considered stable (or the UI package is
published):

1. Review this ADR against a real application alongside ADR-0013.
2. Register a persistent store and prove login, reset, MFA, and revocation
   end to end.
3. Test `Challenge`, `Forbid`, antiforgery, rate limiting, and open-redirect
   rejection for every mutating and authentication endpoint.
4. Confirm that an Identity-consuming application registers and runs without
   calling `AddLaranetAdminAuthentication`.

## Related

- [ADR-0013: Define the Admin Architecture and Security Boundary](0013-admin-architecture-and-security.md)
- [ADR-0002: Use Optional Framework Integrations](0002-optional-integrations.md)
- [ADR-0006: Toolkit with Framework Tooling](0006-toolkit-with-framework-tooling.md)
- [Version 4 roadmap](../../roadmap/v4.md)
- [Admin guide: security boundary](../../guides/admin.md#security-boundary)

## Amendments

- [ADR-0022: Provide an Identity-Based Permission Model](0022-identity-based-permission-model.md)
  (Accepted; implementation pending) allows an optional permission catalog over Identity for applications that
  need `[Permission(...)]` policies; the standalone Admin authentication flow still
  grants no permissions by itself and introduces no role system.
