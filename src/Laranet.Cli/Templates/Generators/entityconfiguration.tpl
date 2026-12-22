using {{EntityNamespace}};
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace {{Namespace}};

/// <summary>
/// Table shape for <see cref="{{Name}}"/>. Discovered by
/// <c>ApplyConfigurationsFromAssembly</c>.
/// </summary>
public sealed class {{Name}}Configuration : IEntityTypeConfiguration<{{Name}}>
{
    public void Configure(EntityTypeBuilder<{{Name}}> builder)
    {
        builder.ToTable("{{Table}}");

        builder.HasIndex(entity => entity.UUID)
            .IsUnique();
{{Configuration}}    }
}
