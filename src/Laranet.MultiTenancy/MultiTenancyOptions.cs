namespace Laranet.MultiTenancy;

/// <summary>How Identity users, roles, and permissions are scoped.</summary>
public enum IdentityScope
{
    /// <summary>Identity and permission tables are shared across tenants.</summary>
    Shared = 0,

    /// <summary>Identity and permission data are scoped per tenant.</summary>
    PerTenant = 1,
}

/// <summary>
/// Options bound from the <c>MultiTenancy</c> configuration section.
/// </summary>
public sealed class MultiTenancyOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "MultiTenancy";

    /// <summary>Identity claim holding the tenant identifier.</summary>
    public string TenantClaimType { get; set; } = "TenantId";

    /// <summary>Entity property holding the tenant identifier; <c>CompanyId</c> is also recognized.</summary>
    public string TenantPropertyName { get; set; } = "TenantId";

    /// <summary>When <see langword="true"/>, requests without a tenant fail closed with 401/403.</summary>
    public bool RequireTenant { get; set; }

    /// <summary>Header used by the opt-in <see cref="HeaderTenantResolver"/>.</summary>
    public string HeaderName { get; set; } = "X-Tenant";

    /// <summary>Allowlist of tenant identifiers accepted by <see cref="HeaderTenantResolver"/>.</summary>
    public IReadOnlyCollection<string> AllowedTenants { get; set; } = [];

    /// <summary>Whether Identity and permission tables are shared or per-tenant.</summary>
    public IdentityScope IdentityScope { get; set; } = IdentityScope.Shared;

    /// <summary>When <see langword="true"/>, new tenant-scoped entities are stamped from <see cref="ITenantContext"/>.</summary>
    public bool StampNewEntities { get; set; }
}
