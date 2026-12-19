{{Usings}}namespace {{Namespace}};

public sealed class {{Repository}}({{Context}} db) : {{RepositoryInterface}}
{
    public async Task<IReadOnlyList<{{Entity}}>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await db.Set<{{Entity}}>()
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<{{Entity}}?> GetByIdAsync({{KeyType}} id, CancellationToken cancellationToken)
    {
        return await db.Set<{{Entity}}>()
            .AsNoTracking()
            .SingleOrDefaultAsync({{EntityVariable}} => {{EntityVariable}}.{{KeyName}} == id, cancellationToken);
    }

    public async Task AddAsync({{Entity}} {{EntityVariable}}, CancellationToken cancellationToken)
    {
        db.Set<{{Entity}}>().Add({{EntityVariable}});
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync({{Entity}} {{EntityVariable}}, CancellationToken cancellationToken)
    {
        db.Set<{{Entity}}>().Update({{EntityVariable}});
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync({{Entity}} {{EntityVariable}}, CancellationToken cancellationToken)
    {
        {{DeleteOperation}}
        await db.SaveChangesAsync(cancellationToken);
    }
}
