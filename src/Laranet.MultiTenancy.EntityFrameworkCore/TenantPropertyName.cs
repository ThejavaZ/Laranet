namespace Laranet.MultiTenancy;

/// <summary>
/// Resolves the entity property names that identify a tenant.
/// </summary>
internal static class TenantPropertyName
{
    public static string[] Resolve(MultiTenancyOptions? options)
    {
        var configured = string.IsNullOrWhiteSpace(options?.TenantPropertyName)
            ? "TenantId"
            : options.TenantPropertyName;

        return new[] { configured, "CompanyId", "TenantId" }
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }
}
