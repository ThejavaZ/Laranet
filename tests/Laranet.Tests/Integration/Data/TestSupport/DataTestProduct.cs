namespace Laranet.Tests.Integration.Data.TestSupport;

internal sealed class DataTestProduct
{
    public int Id { get; set; }

    public string? Name { get; set; }

    public string? Description { get; set; }

    /// <summary>
    /// A nullable column used to verify how providers treat a nullable keyset
    /// comparison. It is null for most seeds.
    /// </summary>
    public int? Rank { get; set; }
}
