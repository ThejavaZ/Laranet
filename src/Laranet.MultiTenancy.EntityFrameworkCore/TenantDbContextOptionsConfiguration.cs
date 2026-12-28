using Laranet.MultiTenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Attaches <see cref="TenantSaveChangesInterceptor"/> to the application's
/// <see cref="DbContext"/> options when registered with <c>AddDbContext</c>.
/// </summary>
/// <typeparam name="TContext">The application's DbContext implementing <see cref="ITenantDbContext"/>.</typeparam>
internal sealed class TenantDbContextOptionsConfiguration<TContext>
    : IDbContextOptionsConfiguration<TContext>
    where TContext : DbContext, ITenantDbContext
{
    /// <inheritdoc />
    public void Configure(IServiceProvider serviceProvider, DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.AddInterceptors(
            serviceProvider.GetRequiredService<TenantSaveChangesInterceptor>());
    }
}
