using System.Text.RegularExpressions;

namespace Laranet.Cli.Generation;

/// <summary>
/// Reads the source shape of an existing entity for CRUD generation.
/// </summary>
internal static partial class EntityIntrospector
{
    public static EntityMetadata? TryRead(
        string outputDirectory,
        string entityName,
        CrudSettings? settings = null)
    {
        settings ??= CrudSettings.Load(outputDirectory);

        var shape = ReadShape(outputDirectory, entityName);

        if (shape is null)
        {
            return null;
        }

        var properties = shape.Properties;
        var key = ResolveKey(properties, settings, entityName);
        var interfaces = shape.Interfaces;
        var requestProperties = properties
            .Where(property => !IsServerManaged(property, key, settings))
            .Select(ToCrudField)
            .ToArray();
        var responseProperties = properties
            .Where(property => !settings.IsSoftDeleteState(property.Name))
            .Select(ToCrudField)
            .ToArray();

        var softDelete = ResolveSoftDelete(interfaces, properties, settings, entityName);

        return new EntityMetadata(
            entityName,
            shape.Namespace,
            key.Type,
            key.Name,
            responseProperties,
            requestProperties,
            softDelete is not null,
            interfaces.Contains("IAuditable"),
            properties.Any(property =>
                string.Equals(property.Name, "CompanyId", StringComparison.Ordinal)),
            softDelete?.Property ?? settings.EffectiveSoftDelete,
            softDelete?.DeletedAt ?? settings.EffectiveDeletedAt);
    }

    /// <summary>
    /// Reads the response fields of an existing entity for a view model. Unlike
    /// <see cref="TryRead"/> it does not require a key, because a view model has no
    /// route constraint to derive from one.
    /// </summary>
    /// <param name="outputDirectory">The directory to search from.</param>
    /// <param name="entityName">The entity type name.</param>
    /// <param name="settings">The explicit convention settings, or the defaults.</param>
    /// <returns>The response fields, or <see langword="null"/> when the entity is absent.</returns>
    public static IReadOnlyList<CrudField>? TryReadResponseFields(
        string outputDirectory,
        string entityName,
        CrudSettings? settings = null)
    {
        settings ??= CrudSettings.Load(outputDirectory);

        return ReadShape(outputDirectory, entityName)?.Properties
            .Where(property => !settings.IsSoftDeleteState(property.Name))
            .Select(ToCrudField)
            .ToArray();
    }

    /// <summary>
    /// Reads only the namespace of an existing entity, without requiring the key and
    /// convention metadata that full introspection validates.
    /// </summary>
    /// <param name="outputDirectory">The directory to search from.</param>
    /// <param name="entityName">The entity type name.</param>
    /// <returns>The entity namespace, or <see langword="null"/> when it is not found.</returns>
    public static string? TryReadNamespace(string outputDirectory, string entityName)
    {
        var files = FindEntityFiles(outputDirectory, entityName);

        if (files.Length == 0)
        {
            return null;
        }

        var match = NamespaceRegex().Match(File.ReadAllText(files[0]));

        return match.Success ? match.Groups["name"].Value : null;
    }

    private static string[] FindEntityFiles(string outputDirectory, string entityName)
    {
        return Directory
            .EnumerateFiles(outputDirectory, "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Split(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar).Any(segment => segment is "bin" or "obj"))
            .Where(path => string.Equals(
                Path.GetFileNameWithoutExtension(path),
                entityName,
                StringComparison.Ordinal))
            .OrderBy(path => IsModelPath(path) ? 0 : 1)
            .ThenBy(path => path, StringComparer.Ordinal)
            .ToArray();
    }

    private static EntityShape? ReadShape(string outputDirectory, string entityName)
    {
        var files = FindEntityFiles(outputDirectory, entityName);

        if (files.Length == 0)
        {
            return null;
        }

        var definitions = new Dictionary<string, SourceEntity>(StringComparer.Ordinal);

        foreach (var file in Directory.EnumerateFiles(
                     outputDirectory,
                     "*.cs",
                     SearchOption.AllDirectories))
        {
            if (file.Split(
                    Path.DirectorySeparatorChar,
                    Path.AltDirectorySeparatorChar).Any(segment => segment is "bin" or "obj"))
            {
                continue;
            }

            var source = File.ReadAllText(file);
            var definition = Parse(source, file);

            if (definition is not null)
            {
                definitions[definition.Name] = definition;
            }
        }

        var current = definitions.GetValueOrDefault(entityName);

        if (current is null)
        {
            current = Parse(File.ReadAllText(files[0]), files[0]);
        }

        if (current is null)
        {
            return null;
        }

        var chain = new List<SourceEntity>();
        var visited = new HashSet<string>(StringComparer.Ordinal);

        while (current is not null && visited.Add(current.Name))
        {
            chain.Add(current);
            current = current.BaseTypes
                .Select(definitions.GetValueOrDefault)
                .FirstOrDefault(definition => definition is not null);
        }

        var properties = chain
            .SelectMany(item => item.Properties)
            .GroupBy(property => property.Name, StringComparer.Ordinal)
            .Select(group => group.First())
            .ToArray();
        var interfaces = chain.SelectMany(item => item.Interfaces).ToHashSet(
            StringComparer.Ordinal);

        // Identity entities inherit their string Id from ASP.NET Core Identity,
        // whose source lives outside the generated project.
        if (chain[0].BaseTypes.Any(IsIdentityEntityBase) &&
            !properties.Any(property => property.IsKey ||
                string.Equals(property.Name, "Id", StringComparison.OrdinalIgnoreCase)))
        {
            properties =
            [
                .. properties,
                new SourceProperty("Id", "string", IsNullable: false, IsKey: true, MaxLength: null),
            ];
        }

        return new EntityShape(chain[0].Namespace, properties, interfaces);
    }

    private static bool IsInterfaceName(string name) =>
        name.Length > 1 && name[0] == 'I' && char.IsUpper(name[1]);

    private static bool IsIdentityEntityBase(string name) =>
        name is "IdentityUser" or "IdentityRole" or "IdentityUser<string>" or "IdentityRole<string>";

    private static SourceProperty ResolveKey(
        IReadOnlyList<SourceProperty> properties,
        CrudSettings settings,
        string entityName)
    {
        if (settings.KeyProperty is not null)
        {
            var configured = properties.FirstOrDefault(property =>
                string.Equals(
                    property.Name,
                    settings.KeyProperty,
                    StringComparison.OrdinalIgnoreCase));

            if (configured is null)
            {
                throw new CliException(
                    $"The existing entity '{entityName}' does not declare a property " +
                    $"named '{settings.KeyProperty}'. Fix .laranet/crud.json or add the property.");
            }

            return configured;
        }

        return properties.FirstOrDefault(property => property.IsKey)
            ?? properties.FirstOrDefault(property =>
                string.Equals(property.Name, "Id", StringComparison.OrdinalIgnoreCase))
            ?? throw new CliException(
                $"The existing entity '{entityName}' does not expose a key property. " +
                "Add an Id property or [Key] before using make:crud.");
    }

    private static bool IsServerManaged(
        SourceProperty property,
        SourceProperty key,
        CrudSettings settings) =>
        string.Equals(property.Name, key.Name, StringComparison.Ordinal) ||
        settings.IsServerManaged(property.Name);

    private static (string Property, string DeletedAt)? ResolveSoftDelete(
        IReadOnlySet<string> interfaces,
        IReadOnlyList<SourceProperty> properties,
        CrudSettings settings,
        string entityName)
    {
        var declared = interfaces.Contains("ISoftDeletable");
        var configured = settings.DeclaresSoftDelete;

        if (!declared && !configured)
        {
            return null;
        }

        if (configured)
        {
            // Trusting a configured name is only safe when the property exists;
            // otherwise the generated code would not compile.
            foreach (var name in new[] { settings.EffectiveSoftDelete, settings.EffectiveDeletedAt })
            {
                if (!properties.Any(property =>
                        string.Equals(property.Name, name, StringComparison.Ordinal)))
                {
                    throw new CliException(
                        $"The existing entity '{entityName}' does not declare a property " +
                        $"named '{name}'. Fix .laranet/crud.json or add the property.");
                }
            }
        }

        return (settings.EffectiveSoftDelete, settings.EffectiveDeletedAt);
    }

    private static SourceEntity? Parse(string source, string path)
    {
        var namespaceMatch = NamespaceRegex().Match(source);
        var typeMatch = TypeRegex().Match(source);

        if (!typeMatch.Success)
        {
            return null;
        }

        var baseTypes = (typeMatch.Groups["bases"].Value ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(value => value.Split('.').Last())
            .ToArray();
        var interfaces = baseTypes
            .Where(IsInterfaceName)
            .ToArray();
        var attributes = AttributesBefore(source, typeMatch.Index);
        var tableName = TableRegex().Match(attributes).Groups["name"].Value;
        var properties = PropertyRegex()
            .Matches(source)
            .Select(match =>
            {
                var propertyAttributes = match.Groups["attributes"].Value;
                var type = match.Groups["type"].Value;
                var name = match.Groups["name"].Value;
                var isNullable = type.EndsWith('?')
                    || propertyAttributes.Contains("AllowNull", StringComparison.Ordinal);
                var baseType = type.TrimEnd('?');
                var isKey = name.Equals("Id", StringComparison.OrdinalIgnoreCase)
                    || propertyAttributes.Contains("[Key", StringComparison.Ordinal);
                var maxLength = MaxLengthRegex().Match(propertyAttributes).Groups["length"].Value;

                return new SourceProperty(
                    name,
                    baseType,
                    isNullable,
                    isKey,
                    maxLength.Length > 0 ? int.Parse(maxLength) : null);
            })
            .ToArray();

        return new SourceEntity(
            typeMatch.Groups["name"].Value,
            namespaceMatch.Groups["name"].Value,
            baseTypes.Where(value => !interfaces.Contains(value)).ToArray(),
            interfaces,
            properties,
            tableName.Length == 0 ? null : tableName,
            path);
    }

    private static CrudField ToCrudField(SourceProperty property)
    {
        return new CrudField(
            property.Name,
            property.Type,
            property.IsNullable,
            property.MaxLength);
    }

    private static string AttributesBefore(string source, int index)
    {
        var start = source.LastIndexOf('\n', Math.Max(0, index - 1)) + 1;
        var previous = source[..start];
        var sameLine = source[start..index];
        var lines = previous
            .Split('\n')
            .Reverse()
            .TakeWhile(line =>
            {
                var trimmed = line.TrimStart();

                return trimmed.StartsWith('[')
                    && !trimmed.Contains(" public ", StringComparison.Ordinal)
                    && !trimmed.Contains(" protected ", StringComparison.Ordinal)
                    && !trimmed.Contains(" internal ", StringComparison.Ordinal)
                    && !trimmed.Contains(" private ", StringComparison.Ordinal);
            })
            .Reverse();

        return sameLine + string.Join('\n', lines);
    }

    private static bool IsModelPath(string path)
    {
        return path.Split(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar)
            .Any(segment => segment is "Models" or "Entities");
    }

    [GeneratedRegex(@"namespace\s+(?<name>[A-Za-z_][A-Za-z0-9_.]*)")]
    private static partial Regex NamespaceRegex();

    [GeneratedRegex(
        @"(?:class|record)\s+(?<name>[A-Za-z_][A-Za-z0-9_]*)(?:\s*:\s*(?<bases>[^{]+))?")]
    private static partial Regex TypeRegex();

    [GeneratedRegex(
        @"(?<attributes>(?:\[[^\]]+\]\s*)*)(?:public|protected|internal|private)\s+(?:virtual\s+|override\s+|required\s+|static\s+)*(?!(?:class|record|interface|struct|enum)\b)(?<type>[A-Za-z_][A-Za-z0-9_.]*(?:\?)?(?:<[^>]+>)?)\s+(?<name>[A-Za-z_][A-Za-z0-9_]*)\s*\{")]
    private static partial Regex PropertyRegex();

    [GeneratedRegex(@"\[Table\s*\(\s*""(?<name>[^""]+)""")]
    private static partial Regex TableRegex();

    [GeneratedRegex(@"\[(?:MaxLength|StringLength)\s*\(\s*(?<length>\d+)")]
    private static partial Regex MaxLengthRegex();

    private sealed record SourceEntity(
        string Name,
        string Namespace,
        IReadOnlyList<string> BaseTypes,
        IReadOnlyList<string> Interfaces,
        IReadOnlyList<SourceProperty> Properties,
        string? TableName,
        string Path);

    private sealed record SourceProperty(
        string Name,
        string Type,
        bool IsNullable,
        bool IsKey,
        int? MaxLength);

    private sealed record EntityShape(
        string Namespace,
        IReadOnlyList<SourceProperty> Properties,
        IReadOnlySet<string> Interfaces);
}

internal sealed record EntityMetadata(
    string Name,
    string Namespace,
    string KeyType,
    string KeyName,
    IReadOnlyList<CrudField> ResponseFields,
    IReadOnlyList<CrudField> RequestFields,
    bool IsSoftDeletable,
    bool IsAuditable,
    bool HasCompanyId,
    string SoftDeleteProperty,
    string DeletedAtProperty);
