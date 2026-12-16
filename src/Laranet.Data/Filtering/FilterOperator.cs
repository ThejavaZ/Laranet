namespace Laranet.Data.Filtering;

/// <summary>
/// Identifies the comparison applied by a filter.
/// </summary>
/// <remarks>
/// The set is deliberately small. Each member maps to one construct that LINQ providers
/// translate without an expression parser, a free-form DSL, or an in-memory fallback.
/// </remarks>
public enum FilterOperator
{
    /// <summary>Equality comparison, translated as SQL <c>=</c>.</summary>
    Equals,

    /// <summary>Inequality comparison, translated as SQL <c>&lt;&gt;</c>.</summary>
    NotEquals,

    /// <summary>Substring match on a string property.</summary>
    Contains,

    /// <summary>Prefix match on a string property.</summary>
    StartsWith,

    /// <summary>Strictly greater-than comparison.</summary>
    GreaterThan,

    /// <summary>Greater-than-or-equal comparison.</summary>
    GreaterThanOrEqual,

    /// <summary>Strictly less-than comparison.</summary>
    LessThan,

    /// <summary>Less-than-or-equal comparison.</summary>
    LessThanOrEqual,

    /// <summary>Membership in a set of values.</summary>
    In,

    /// <summary>Inclusive range between two values.</summary>
    Between,

    /// <summary>Null check on a nullable property.</summary>
    IsNull,
}
