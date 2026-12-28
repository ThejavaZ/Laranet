# Laranet.MultiTenancy.EntityFrameworkCore

Optional EF Core adapter for `Laranet.MultiTenancy`: composable tenant query filters
and save-time tenant validation (ADR-0025).

Implement `ITenantDbContext` on your `DbContext` and call
`modelBuilder.ApplyLaranetMultiTenancy(tenantContextAccessor, this);` in
`OnModelCreating`, then register
`services.AddLaranetMultiTenancyEntityFrameworkCore<AppDbContext>();`.

Query filters compose with the soft-delete filters from `Laranet.EntityFrameworkCore`
(ADR-0009). `IgnoreQueryFilters()` bypasses both and must be treated as a privileged
operation. Entities must explicitly opt in with a `TenantId` (or `CompanyId`) string
property; shared tables are unaffected.

## License

Laranet is licensed under the [MIT License](https://github.com/TheJavaZ/Laranet/blob/main/LICENSE).
