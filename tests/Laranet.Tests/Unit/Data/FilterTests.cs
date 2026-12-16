using Laranet.Data.Extensions;
using Laranet.Data.Filtering;

namespace Laranet.Tests.Unit.Data;

public class FilterTests
{
    private sealed record Product(
        string? Name,
        decimal Price,
        int Stock,
        string? Description,
        DateTime? ReleasedAt);

    private static IQueryable<Product> Products =>
        new[]
        {
            new Product("Keyboard", 99.99m, 5, "Mechanical", new DateTime(2024, 1, 1)),
            new Product("Mouse", 24.50m, 0, null, new DateTime(2025, 6, 1)),
            new Product("Monitor", 249.00m, 12, "27 inch", null),
            new Product("keyboard", 49.99m, 3, "Compact", null),
        }.AsQueryable();

    [Theory]
    [InlineData(FilterOperator.Equals, "Keyboard", 1)]
    [InlineData(FilterOperator.NotEquals, "Keyboard", 3)]
    [InlineData(FilterOperator.Contains, "ey", 2)]
    [InlineData(FilterOperator.StartsWith, "key", 1)]
    public void WhereFilter_ShouldApplyStringComparison(
        FilterOperator @operator,
        string value,
        int expectedCount)
    {
        var results = Products
            .WhereFilter(product => product.Name, @operator, value)
            .ToList();

        Assert.Equal(expectedCount, results.Count);
    }

    [Fact]
    public void WhereFilter_ShouldCompareStringsCaseSensitively_InMemory()
    {
        // LINQ to Objects compares ordinally. Providers use the database collation
        // instead, so the same filter can differ between providers.
        Assert.Single(Products.WhereFilter(
            product => product.Name,
            FilterOperator.Equals,
            "Keyboard"));

        Assert.Single(Products.WhereFilter(
            product => product.Name,
            FilterOperator.Equals,
            "keyboard"));

        Assert.Empty(Products.WhereFilter(
            product => product.Name,
            FilterOperator.StartsWith,
            "KEY"));
    }

    [Theory]
    [InlineData(FilterOperator.GreaterThan, 50, 2)]
    [InlineData(FilterOperator.GreaterThanOrEqual, 49.99, 3)]
    [InlineData(FilterOperator.LessThan, 50, 2)]
    [InlineData(FilterOperator.LessThanOrEqual, 24.50, 1)]
    public void WhereFilter_ShouldApplyNumericComparison(
        FilterOperator @operator,
        decimal threshold,
        int expectedCount)
    {
        var results = Products
            .WhereFilter(product => product.Price, @operator, threshold)
            .ToList();

        Assert.Equal(expectedCount, results.Count);
    }

    [Fact]
    public void WhereFilter_ShouldCompareNullableDates()
    {
        var results = Products
            .WhereFilter(
                product => product.ReleasedAt,
                FilterOperator.LessThan,
                new DateTime(2025, 1, 1))
            .ToList();

        // Null dates never satisfy a comparison, so only the 2024 record matches.
        Assert.Single(results);
        Assert.Equal(new DateTime(2024, 1, 1), results[0].ReleasedAt);
    }

    [Fact]
    public void WhereIn_ShouldMatchAnyAllowedValue()
    {
        var results = Products
            .WhereIn(product => product.Name, ["Keyboard", "Monitor"])
            .ToList();

        Assert.Equal(2, results.Count);
    }

    [Fact]
    public void WhereIn_ShouldMatchNothing_WhenSetIsEmpty()
    {
        // An empty IN clause is a syntax error in SQL; matching nothing keeps the
        // query translatable instead of falling back to in-memory evaluation.
        var results = Products
            .WhereIn(product => product.Name, Array.Empty<string>())
            .ToList();

        Assert.Empty(results);
    }

    [Fact]
    public void WhereBetween_ShouldApplyInclusiveBounds()
    {
        var results = Products
            .WhereBetween(product => product.Price, 49.99m, 99.99m)
            .ToList();

        Assert.Equal(2, results.Count);
        Assert.Contains(results, product => product.Price == 49.99m);
        Assert.Contains(results, product => product.Price == 99.99m);
    }

    [Fact]
    public void WhereBetween_ShouldMatchNothing_WhenLowerBoundExceedsUpperBound()
    {
        var results = Products
            .WhereBetween(product => product.Price, 100m, 10m)
            .ToList();

        Assert.Empty(results);
    }

    [Fact]
    public void WhereIsNull_ShouldMatchOnlyNullValues()
    {
        var results = Products
            .WhereIsNull(product => product.Description)
            .ToList();

        Assert.Single(results);
        Assert.Null(results[0].Description);
    }

    [Fact]
    public void WhereIsNull_ShouldRejectNonNullableProperty()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => Products.WhereIsNull(product => product.Stock));

        Assert.Contains("cannot be null", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void WhereFilter_ShouldRejectOperatorsThatNeedAnotherOverload()
    {
        Assert.Throws<ArgumentException>(() => Products.WhereFilter(
            product => product.Price,
            FilterOperator.In,
            10m));

        Assert.Throws<ArgumentException>(() => Products.WhereFilter(
            product => product.Price,
            FilterOperator.Between,
            10m));

        Assert.Throws<ArgumentException>(() => Products.WhereFilter(
            product => product.Price,
            FilterOperator.IsNull,
            10m));
    }

    [Fact]
    public void WhereFilter_ShouldRejectContainsOnNonStringProperty()
    {
        // The compiler already rejects a string value for a decimal property, so this
        // passes a decimal to reach the runtime check.
        var exception = Assert.Throws<ArgumentException>(() => Products.WhereFilter(
            product => product.Price,
            FilterOperator.Contains,
            10m));

        Assert.Contains("requires a string property", exception.Message,
            StringComparison.Ordinal);
    }

    [Fact]
    public void WhereFilter_ShouldRejectNullValueForStringOperators()
    {
        Assert.Throws<ArgumentException>(() => Products.WhereFilter(
            product => product.Name,
            FilterOperator.Contains,
            null as string));
    }

    [Fact]
    public void WhereFilter_ByName_ShouldApplyTheConvertedValue()
    {
        var results = Products
            .WhereFilter(
                "Price",
                FilterOperator.GreaterThan,
                ["100"],
                ["Price", "Stock"])
            .ToList();

        Assert.Single(results);
        Assert.Equal(249.00m, results[0].Price);
    }

    [Fact]
    public void WhereFilter_ByName_ShouldRejectPropertyOutsideAllowlist()
    {
        var exception = Assert.Throws<ArgumentException>(() => Products.WhereFilter(
            "Name",
            FilterOperator.Equals,
            ["Keyboard"],
            ["Price"]));

        Assert.Contains("not allowed for filtering", exception.Message,
            StringComparison.Ordinal);
    }

    [Fact]
    public void WhereFilter_ByName_ShouldRejectUnknownProperty()
    {
        Assert.Throws<ArgumentException>(() => Products.WhereFilter(
            "Missing",
            FilterOperator.Equals,
            ["value"],
            ["Missing"]));
    }

    [Fact]
    public void WhereFilter_ByName_ShouldRejectWrongValueCount()
    {
        Assert.Throws<ArgumentException>(() => Products.WhereFilter(
            "Price",
            FilterOperator.Between,
            ["10"],
            ["Price"]));

        Assert.Throws<ArgumentException>(() => Products.WhereFilter(
            "Price",
            FilterOperator.Equals,
            ["10", "20"],
            ["Price"]));
    }

    [Fact]
    public void WhereFilter_ByName_ShouldRejectUnconvertibleValue()
    {
        var exception = Assert.Throws<ArgumentException>(() => Products.WhereFilter(
            "Price",
            FilterOperator.Equals,
            ["not-a-number"],
            ["Price"]));

        Assert.Contains("cannot be converted", exception.Message,
            StringComparison.Ordinal);
    }

    [Fact]
    public void WhereFilter_ByName_ShouldRejectIsNullOnNonNullableProperty()
    {
        Assert.Throws<ArgumentException>(() => Products.WhereFilter(
            "Stock",
            FilterOperator.IsNull,
            [],
            ["Stock"]));
    }

    [Fact]
    public void WhereFilter_ShouldComposeWithSearchAndSort()
    {
        var results = Products
            .Search(product => product.Name, "o")
            .WhereFilter(product => product.Price, FilterOperator.LessThan, 60m)
            .OrderBy(product => product.Price)
            .ToList();

        Assert.Equal(2, results.Count);
        Assert.Equal(24.50m, results[0].Price);
        Assert.Equal(49.99m, results[1].Price);
    }
}
