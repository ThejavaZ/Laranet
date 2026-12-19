{{Usings}}namespace {{Namespace}};

public sealed class {{Service}}({{Context}} db)
{
    public async Task<IReadOnlyList<{{Response}}>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await db.Set<{{Entity}}>()
            .AsNoTracking()
            .Select({{EntityVariable}} => new {{Response}}({{ResponseArguments}}))
            .ToListAsync(cancellationToken);
    }

    public async Task<{{Response}}?> GetByIdAsync({{KeyType}} id, CancellationToken cancellationToken)
    {
        return await db.Set<{{Entity}}>()
            .AsNoTracking()
            .Where({{EntityVariable}} => {{EntityVariable}}.{{KeyName}} == id)
            .Select({{EntityVariable}} => new {{Response}}({{ResponseArguments}}))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<{{Response}}> CreateAsync({{Request}} request, CancellationToken cancellationToken)
    {
        var {{EntityVariable}} = new {{Entity}}
        {
{{Initializers}}
        };

        db.Set<{{Entity}}>().Add({{EntityVariable}});
        await db.SaveChangesAsync(cancellationToken);

        return new {{Response}}({{ResponseArguments}});
    }

    public async Task<bool> UpdateAsync({{KeyType}} id, {{Request}} request, CancellationToken cancellationToken)
    {
        var {{EntityVariable}} = await db.Set<{{Entity}}>()
            .SingleOrDefaultAsync({{EntityVariable}} => {{EntityVariable}}.{{KeyName}} == id, cancellationToken);

        if ({{EntityVariable}} is null)
        {
            return false;
        }

{{Assignments}}
        await db.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<bool> DeleteAsync({{KeyType}} id, CancellationToken cancellationToken)
    {
        var {{EntityVariable}} = await db.Set<{{Entity}}>()
            .SingleOrDefaultAsync({{EntityVariable}} => {{EntityVariable}}.{{KeyName}} == id, cancellationToken);

        if ({{EntityVariable}} is null)
        {
            return false;
        }

        {{DeleteOperation}}
        await db.SaveChangesAsync(cancellationToken);

        return true;
    }
}
