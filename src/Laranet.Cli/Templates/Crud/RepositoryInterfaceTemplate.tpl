{{Usings}}namespace {{Namespace}};

public interface {{RepositoryInterface}}
{
    Task<IReadOnlyList<{{Entity}}>> GetAllAsync(CancellationToken cancellationToken);

    Task<{{Entity}}?> GetByIdAsync({{KeyType}} id, CancellationToken cancellationToken);

    Task AddAsync({{Entity}} {{EntityVariable}}, CancellationToken cancellationToken);

    Task UpdateAsync({{Entity}} {{EntityVariable}}, CancellationToken cancellationToken);

    Task DeleteAsync({{Entity}} {{EntityVariable}}, CancellationToken cancellationToken);
}
