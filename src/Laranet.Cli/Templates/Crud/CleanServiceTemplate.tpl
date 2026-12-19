{{Usings}}namespace {{Namespace}};

public sealed class {{Service}}({{RepositoryInterface}} repository)
{
    public async Task<IReadOnlyList<{{Response}}>> GetAllAsync(CancellationToken cancellationToken)
    {
        var items = await repository.GetAllAsync(cancellationToken);

        return items
            .Select({{EntityVariable}} => new {{Response}}({{ResponseArguments}}))
            .ToList();
    }

    public async Task<{{Response}}?> GetByIdAsync({{KeyType}} id, CancellationToken cancellationToken)
    {
        var {{EntityVariable}} = await repository.GetByIdAsync(id, cancellationToken);

        if ({{EntityVariable}} is null)
        {
            return null;
        }

        return new {{Response}}({{ResponseArguments}});
    }

    public async Task<{{Response}}> CreateAsync({{Request}} request, CancellationToken cancellationToken)
    {
        var {{EntityVariable}} = new {{Entity}}
        {
{{Initializers}}
        };

        await repository.AddAsync({{EntityVariable}}, cancellationToken);

        return new {{Response}}({{ResponseArguments}});
    }

    public async Task<bool> UpdateAsync({{KeyType}} id, {{Request}} request, CancellationToken cancellationToken)
    {
        var {{EntityVariable}} = await repository.GetByIdAsync(id, cancellationToken);

        if ({{EntityVariable}} is null)
        {
            return false;
        }

{{Assignments}}
        await repository.UpdateAsync({{EntityVariable}}, cancellationToken);

        return true;
    }

    public async Task<bool> DeleteAsync({{KeyType}} id, CancellationToken cancellationToken)
    {
        var {{EntityVariable}} = await repository.GetByIdAsync(id, cancellationToken);

        if ({{EntityVariable}} is null)
        {
            return false;
        }

        await repository.DeleteAsync({{EntityVariable}}, cancellationToken);

        return true;
    }
}
