using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using Laranet.Data.Filtering;

namespace Laranet.Data.Extensions;

/// <summary>
/// Provides filtering operations for queryable collections.
/// </summary>
/// <remarks>
/// <para>
/// Every filter builds a single expression tree that the provider translates. Nothing is
/// materialized, and no filter is evaluated in memory.
/// </para>
/// <para>
/// The typed overloads are the primary contract. The overload that takes a property name
/// is opt-in for external input such as query strings and validates the name against an
/// allowlist before building anything.
/// </para>
/// </remarks>
public static class QueryableFilterExtensions
{
    /// <summary>
    /// Filters a query using a strongly typed property and comparison.
    /// </summary>
    /// <typeparam name="T">The type of the collection items.</typeparam>
    /// <typeparam name="TValue">The type of the property being compared.</typeparam>
    /// <param name="source">The queryable collection.</param>
    /// <param name="property">The property to compare.</param>
    /// <param name="operator">The comparison to apply.</param>
    /// <param name="value">The value to compare against.</param>
    /// <returns>A query restricted to the matching items.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="source"/> or <paramref name="property"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="operator"/> is <see cref="FilterOperator.In"/>,
    /// <see cref="FilterOperator.Between"/>, or <see cref="FilterOperator.IsNull"/>,
    /// which require a different overload; or the operator is
    /// <see cref="FilterOperator.Contains"/> or <see cref="FilterOperator.StartsWith"/>
    /// and <typeparamref name="TValue"/> is not <see cref="string"/>; or the operator is
    /// one of those two and <paramref name="value"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="operator"/> is not a defined <see cref="FilterOperator"/>.
    /// </exception>
    /// <remarks>
    /// <para>
    /// The value is captured as a constant, so providers parameterize it instead of
    /// embedding it in SQL.
    /// </para>
    /// <para>
    /// <see cref="FilterOperator.Contains"/> and <see cref="FilterOperator.StartsWith"/>
    /// delegate to <see cref="string.Contains(string)"/> and
    /// <see cref="string.StartsWith(string)"/>, so case sensitivity and collation follow
    /// the provider and the database collation. Null properties never match.
    /// </para>
    /// <para>
    /// Comparison operators such as <see cref="FilterOperator.GreaterThan"/> rely on the
    /// provider's ordering for the property type. Ordering of strings, and of
    /// <see cref="DateTimeOffset"/> across providers, is provider-dependent.
    /// </para>
    /// </remarks>
    public static IQueryable<T> WhereFilter<T, TValue>(
        this IQueryable<T> source,
        Expression<Func<T, TValue>> property,
        FilterOperator @operator,
        TValue value)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(property);

        if (@operator is FilterOperator.In
            or FilterOperator.Between
            or FilterOperator.IsNull)
        {
            throw new ArgumentException(
                $"The operator '{@operator}' requires its own overload.",
                nameof(@operator));
        }

        if (@operator is FilterOperator.Contains or FilterOperator.StartsWith)
        {
            if (typeof(TValue) != typeof(string))
            {
                throw new ArgumentException(
                    $"The operator '{@operator}' requires a string property, but the " +
                    $"property is of type '{typeof(TValue).Name}'.",
                    nameof(@operator));
            }

            if (value is null)
            {
                throw new ArgumentException(
                    $"The operator '{@operator}' requires a non-null value.",
                    nameof(value));
            }
        }

        var access = property.Body;
        var body = BuildComparison(access, @operator, MakeValue(value, access.Type));

        return source.Where(Expression.Lambda<Func<T, bool>>(body, property.Parameters[0]));
    }

    /// <summary>
    /// Filters a query to items whose property is one of a set of values.
    /// </summary>
    /// <typeparam name="T">The type of the collection items.</typeparam>
    /// <typeparam name="TValue">The type of the property being matched.</typeparam>
    /// <param name="source">The queryable collection.</param>
    /// <param name="property">The property to match.</param>
    /// <param name="values">
    /// The allowed values. An empty collection matches nothing, which keeps the query
    /// translatable instead of falling back to an in-memory evaluation.
    /// </param>
    /// <returns>A query restricted to the matching items.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="source"/>, <paramref name="property"/>, or
    /// <paramref name="values"/> is <see langword="null"/>.
    /// </exception>
    /// <remarks>
    /// The set is captured as a constant and translated to the provider's <c>IN</c>
    /// construct. Very large sets can exceed the provider's parameter or expression
    /// limits; chunk them or use a temporary table instead.
    /// </remarks>
    public static IQueryable<T> WhereIn<T, TValue>(
        this IQueryable<T> source,
        Expression<Func<T, TValue>> property,
        IEnumerable<TValue> values)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(values);

        var items = values.ToArray();
        var body = property.Body;

        if (items.Length == 0)
        {
            return source.Where(Expression.Lambda<Func<T, bool>>(
                Expression.Constant(false),
                property.Parameters[0]));
        }

        var contains = Expression.Call(
            typeof(Enumerable),
            nameof(Enumerable.Contains),
            [typeof(TValue)],
            Expression.Constant(items, typeof(IEnumerable<TValue>)),
            body);

        return source.Where(Expression.Lambda<Func<T, bool>>(
            contains,
            property.Parameters[0]));
    }

    /// <summary>
    /// Filters a query to items whose property falls inside an inclusive range.
    /// </summary>
    /// <typeparam name="T">The type of the collection items.</typeparam>
    /// <typeparam name="TValue">The type of the property being compared.</typeparam>
    /// <param name="source">The queryable collection.</param>
    /// <param name="property">The property to compare.</param>
    /// <param name="from">The inclusive lower bound.</param>
    /// <param name="to">The inclusive upper bound.</param>
    /// <returns>A query restricted to the matching items.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="source"/> or <paramref name="property"/> is
    /// <see langword="null"/>.
    /// </exception>
    /// <remarks>
    /// Both bounds are inclusive. A <paramref name="from"/> greater than
    /// <paramref name="to"/> matches nothing rather than swapping the bounds, so the
    /// caller keeps control over what an invalid range means.
    /// </remarks>
    public static IQueryable<T> WhereBetween<T, TValue>(
        this IQueryable<T> source,
        Expression<Func<T, TValue>> property,
        TValue from,
        TValue to)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(property);

        var access = property.Body;
        var lower = MakeValue(from, access.Type);
        var upper = MakeValue(to, access.Type);

        var body = Expression.AndAlso(
            Expression.GreaterThanOrEqual(access, lower),
            Expression.LessThanOrEqual(access, upper));

        return source.Where(Expression.Lambda<Func<T, bool>>(body, property.Parameters[0]));
    }

    /// <summary>
    /// Filters a query to items whose property is <see langword="null"/>.
    /// </summary>
    /// <typeparam name="T">The type of the collection items.</typeparam>
    /// <typeparam name="TValue">The type of the property being tested.</typeparam>
    /// <param name="source">The queryable collection.</param>
    /// <param name="property">The nullable property to test.</param>
    /// <returns>A query restricted to the matching items.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="source"/> or <paramref name="property"/> is
    /// <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <typeparamref name="TValue"/> is a non-nullable value type and therefore cannot
    /// be <see langword="null"/>.
    /// </exception>
    public static IQueryable<T> WhereIsNull<T, TValue>(
        this IQueryable<T> source,
        Expression<Func<T, TValue>> property)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(property);

        var access = property.Body;

        if (access.Type.IsValueType && Nullable.GetUnderlyingType(access.Type) is null)
        {
            throw new ArgumentException(
                $"The property is of type '{access.Type.Name}', which cannot be null.",
                nameof(property));
        }

        var body = Expression.Equal(access, Expression.Constant(null, access.Type));

        return source.Where(Expression.Lambda<Func<T, bool>>(body, property.Parameters[0]));
    }

    /// <summary>
    /// Filters a query using a property name that came from external input.
    /// </summary>
    /// <typeparam name="T">The type of the collection items.</typeparam>
    /// <param name="source">The queryable collection.</param>
    /// <param name="propertyName">The name of the public property to compare.</param>
    /// <param name="operator">The comparison to apply.</param>
    /// <param name="values">
    /// The raw values to compare against, already separated. Scalar operators accept one
    /// value, <see cref="FilterOperator.Between"/> accepts two, and
    /// <see cref="FilterOperator.In"/> accepts any number. <see cref="FilterOperator.IsNull"/>
    /// accepts none.
    /// </param>
    /// <param name="allowedProperties">
    /// The property names that may be filtered. The comparison is ordinal and
    /// case-sensitive. An empty collection rejects every property.
    /// </param>
    /// <returns>A query restricted to the matching items.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="source"/>, <paramref name="propertyName"/>,
    /// <paramref name="values"/>, or <paramref name="allowedProperties"/> is
    /// <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="propertyName"/> is not in <paramref name="allowedProperties"/>,
    /// does not identify a public, readable, non-static instance property on
    /// <typeparamref name="T"/>, the number of values does not match the operator, or a
    /// value cannot be converted to the property type.
    /// </exception>
    /// <remarks>
    /// <para>
    /// Use this overload when the property name or the values originate from a query
    /// string. Both are validated before any expression is built, so an unknown
    /// property or a malformed value fails loudly instead of silently matching nothing.
    /// </para>
    /// <para>
    /// The allowlist is the security boundary: it decides which properties a caller may
    /// filter on. Without it, a query string could reach any property of the entity.
    /// </para>
    /// </remarks>
    public static IQueryable<T> WhereFilter<T>(
        this IQueryable<T> source,
        string propertyName,
        FilterOperator @operator,
        IReadOnlyCollection<string> values,
        IReadOnlyCollection<string> allowedProperties)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(propertyName);
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(allowedProperties);

        if (!allowedProperties.Contains(propertyName, StringComparer.Ordinal))
        {
            throw new ArgumentException(
                $"Property '{propertyName}' is not allowed for filtering.",
                nameof(propertyName));
        }

        var property = typeof(T).GetProperty(
            propertyName,
            BindingFlags.Public | BindingFlags.Instance);

        if (property?.GetMethod is not { IsPublic: true, IsStatic: false }
            || property.GetIndexParameters().Length != 0)
        {
            throw new ArgumentException(
                $"Property '{propertyName}' does not exist or is not publicly readable on type '{typeof(T).Name}'.",
                nameof(propertyName));
        }

        var expected = @operator switch
        {
            FilterOperator.IsNull => 0,
            FilterOperator.Between => 2,
            FilterOperator.In => -1,
            _ => 1,
        };

        var hasWrongCount = expected < 0
            ? values.Count < 1
            : values.Count != expected;

        if (hasWrongCount)
        {
            var requirement = expected < 0
                ? "at least one value"
                : $"{expected} value(s)";

            throw new ArgumentException(
                $"The '{@operator}' operator requires {requirement}, but {values.Count} were supplied.",
                nameof(values));
        }

        if (@operator is FilterOperator.Contains or FilterOperator.StartsWith
            && property.PropertyType != typeof(string))
        {
            throw new ArgumentException(
                $"The '{@operator}' operator requires a string property, but " +
                $"'{propertyName}' is of type '{property.PropertyType.Name}'.",
                nameof(propertyName));
        }

        if (@operator == FilterOperator.IsNull
            && property.PropertyType.IsValueType
            && Nullable.GetUnderlyingType(property.PropertyType) is null)
        {
            throw new ArgumentException(
                $"The property '{propertyName}' is of type " +
                $"'{property.PropertyType.Name}', which cannot be null.",
                nameof(propertyName));
        }

        var converted = values
            .Select(value => ConvertFilterValue(value, property.PropertyType, propertyName))
            .ToArray();

        return ApplyByName(source, property, @operator, converted);
    }

    private static IQueryable<T> ApplyByName<T>(
        IQueryable<T> source,
        PropertyInfo property,
        FilterOperator @operator,
        object?[] values)
    {
        var parameter = Expression.Parameter(typeof(T), "entity");
        var access = Expression.Property(parameter, property);
        Expression body;

        switch (@operator)
        {
            case FilterOperator.IsNull:
                body = Expression.Equal(access, Expression.Constant(null, access.Type));
                break;

            case FilterOperator.In:
                var items = values.Cast<object>().ToArray();
                body = items.Length == 0
                    ? Expression.Constant(false)
                    : Expression.Call(
                        typeof(Enumerable),
                        nameof(Enumerable.Contains),
                        [access.Type],
                        Expression.Constant(items, typeof(IEnumerable<>).MakeGenericType(access.Type)),
                        access);
                break;

            case FilterOperator.Between:
                body = Expression.AndAlso(
                    Expression.GreaterThanOrEqual(access, MakeValue(values[0], access.Type)),
                    Expression.LessThanOrEqual(access, MakeValue(values[1], access.Type)));
                break;

            default:
                body = BuildComparison(
                    access,
                    @operator,
                    MakeValue(values[0], access.Type));
                break;
        }

        return source.Where(Expression.Lambda<Func<T, bool>>(body, parameter));
    }

    private static Expression BuildComparison(
        Expression access,
        FilterOperator @operator,
        Expression constant)
    {
        if (@operator is FilterOperator.Contains or FilterOperator.StartsWith)
        {
            var notNull = Expression.NotEqual(
                access,
                Expression.Constant(null, access.Type));
            var call = Expression.Call(
                access,
                @operator == FilterOperator.Contains
                    ? nameof(string.Contains)
                    : nameof(string.StartsWith),
                Type.EmptyTypes,
                constant);

            return Expression.AndAlso(notNull, call);
        }

        return @operator switch
        {
            FilterOperator.Equals => Expression.Equal(access, constant),
            FilterOperator.NotEquals => Expression.NotEqual(access, constant),
            FilterOperator.GreaterThan => Expression.GreaterThan(access, constant),
            FilterOperator.GreaterThanOrEqual =>
                Expression.GreaterThanOrEqual(access, constant),
            FilterOperator.LessThan => Expression.LessThan(access, constant),
            FilterOperator.LessThanOrEqual => Expression.LessThanOrEqual(access, constant),
            _ => throw new ArgumentException(
                $"The operator '{@operator}' is not supported.",
                nameof(@operator)),
        };
    }

    private static Expression MakeValue(object? value, Type type)
    {
        if (value is null
            && type.IsValueType
            && Nullable.GetUnderlyingType(type) is null)
        {
            throw new ArgumentException(
                $"A null value is not valid for the non-nullable type '{type.Name}'.");
        }

        // Backing the value with a StrongBox makes the provider extract it as a query
        // parameter. A plain ConstantExpression is inlined as a SQL literal, which
        // defeats plan reuse for values that come from a query string.
        var holder = new StrongBox<object?>(value);
        var field = Expression.Field(
            Expression.Constant(holder, typeof(StrongBox<object?>)),
            nameof(StrongBox<object?>.Value));

        return Expression.Convert(field, type);
    }

    private static object? ConvertFilterValue(
        string raw,
        Type propertyType,
        string propertyName)
    {
        var type = Nullable.GetUnderlyingType(propertyType) ?? propertyType;

        try
        {
            if (type == typeof(string))
            {
                return raw;
            }

            if (type == typeof(Guid))
            {
                return Guid.Parse(raw);
            }

            if (type.IsEnum)
            {
                return Enum.Parse(type, raw, ignoreCase: true);
            }

            if (type == typeof(DateTime))
            {
                return DateTime.Parse(
                    raw,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind);
            }

            if (type == typeof(DateTimeOffset))
            {
                return DateTimeOffset.Parse(
                    raw,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind);
            }

            if (type == typeof(DateOnly))
            {
                return DateOnly.Parse(raw, CultureInfo.InvariantCulture);
            }

            return Convert.ChangeType(raw, type, CultureInfo.InvariantCulture);
        }
        catch (Exception exception) when (
            exception is FormatException
                or InvalidCastException
                or OverflowException
                or ArgumentException)
        {
            throw new ArgumentException(
                $"The value '{raw}' cannot be converted to '{type.Name}' " +
                $"for property '{propertyName}'.",
                exception);
        }
    }
}
