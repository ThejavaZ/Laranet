using System.Data;
using System.Text;
using Microsoft.EntityFrameworkCore.Migrations;

namespace {{RootNamespace}}.Database;

/// <summary>
/// History repository for MariaDB.
/// </summary>
/// <remarks>
/// MySql.EntityFrameworkCore waits for its migrations lock with a negative timeout, which
/// MariaDB rejects by returning NULL and the provider then fails to apply migrations.
/// This repository keeps the provider's MySQL table format and uses a positive
/// <c>GET_LOCK</c> timeout instead.
/// </remarks>
public sealed class MariaDbHistoryRepository(HistoryRepositoryDependencies dependencies)
    : HistoryRepository(dependencies)
{
    private const string LockName = "__EFMigrationsLock";
    private const int LockTimeoutSeconds = 10;

    /// <inheritdoc />
    public override LockReleaseBehavior LockReleaseBehavior => LockReleaseBehavior.Connection;

    /// <inheritdoc />
    protected override string ExistsSql
    {
        get
        {
            var builder = new StringBuilder();
            builder.Append("SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA=");

            if (TableSchema is null)
            {
                builder.Append("DATABASE()");
            }
            else
            {
                builder.Append('\'').Append(Escape(TableSchema)).Append('\'');
            }

            builder.Append(" AND TABLE_NAME='").Append(Escape(TableName)).Append("';");

            return builder.ToString();
        }
    }

    /// <inheritdoc />
    protected override bool InterpretExistsResult(object? value) =>
        value is not null && value != DBNull.Value && Convert.ToInt64(value) != 0;

    /// <inheritdoc />
    public override string GetCreateIfNotExistsScript() =>
        $"CREATE TABLE IF NOT EXISTS `{TableName}` (\n" +
        $"    `{MigrationIdColumnName}` varchar(150) NOT NULL,\n" +
        $"    `{ProductVersionColumnName}` varchar(32) NOT NULL,\n" +
        $"    PRIMARY KEY (`{MigrationIdColumnName}`)\n" +
        ");\n";

    /// <inheritdoc />
    public override string GetBeginIfNotExistsScript(string migrationId) =>
        $"IF NOT EXISTS(SELECT * FROM `{TableName}` WHERE `{MigrationIdColumnName}` = '{Escape(migrationId)}')\nBEGIN\n";

    /// <inheritdoc />
    public override string GetBeginIfExistsScript(string migrationId) =>
        $"IF EXISTS(SELECT * FROM `{TableName}` WHERE `{MigrationIdColumnName}` = '{Escape(migrationId)}')\nBEGIN\n";

    /// <inheritdoc />
    public override string GetEndIfScript() => "END;\n";

    /// <inheritdoc />
    public override IMigrationsDatabaseLock AcquireDatabaseLock()
    {
        AcquireLock();
        return new MariaDbDatabaseLock(this);
    }

    /// <inheritdoc />
    public override async Task<IMigrationsDatabaseLock> AcquireDatabaseLockAsync(
        CancellationToken cancellationToken = default)
    {
        await AcquireLockAsync(cancellationToken);
        return new MariaDbDatabaseLock(this);
    }

    internal void AcquireLock()
    {
        Dependencies.Connection.Open();

        using var command = Dependencies.Connection.DbConnection.CreateCommand();
        command.CommandText = $"SELECT GET_LOCK('{LockName}', {LockTimeoutSeconds});";

        if (!IsAcquired(command.ExecuteScalar()))
        {
            throw new InvalidOperationException(
                "Could not acquire the EF Core migrations lock.");
        }
    }

    internal async Task AcquireLockAsync(CancellationToken cancellationToken)
    {
        await Dependencies.Connection.OpenAsync(cancellationToken);

        await using var command = Dependencies.Connection.DbConnection.CreateCommand();
        command.CommandText = $"SELECT GET_LOCK('{LockName}', {LockTimeoutSeconds});";

        if (!IsAcquired(await command.ExecuteScalarAsync(cancellationToken)))
        {
            throw new InvalidOperationException(
                "Could not acquire the EF Core migrations lock.");
        }
    }

    internal void Release()
    {
        if (Dependencies.Connection.DbConnection.State != ConnectionState.Open)
        {
            return;
        }

        using var command = Dependencies.Connection.DbConnection.CreateCommand();
        command.CommandText = $"SELECT RELEASE_LOCK('{LockName}');";
        command.ExecuteScalar();
    }

    private static bool IsAcquired(object? value) =>
        value is not null && value != DBNull.Value && Convert.ToInt64(value) == 1;

    private static string Escape(string value) =>
        value.Replace("'", "''", StringComparison.Ordinal);

    private sealed class MariaDbDatabaseLock : IMigrationsDatabaseLock
    {
        private readonly MariaDbHistoryRepository owner;
        private bool released;

        public MariaDbDatabaseLock(MariaDbHistoryRepository owner)
        {
            this.owner = owner;
        }

        public IHistoryRepository HistoryRepository => owner;

        public IMigrationsDatabaseLock ReacquireIfNeeded(
            bool connectionReopened,
            bool? transactionRestarted)
        {
            if (connectionReopened)
            {
                owner.AcquireLock();
            }

            return this;
        }

        public async Task<IMigrationsDatabaseLock> ReacquireIfNeededAsync(
            bool connectionReopened,
            bool? transactionRestarted,
            CancellationToken cancellationToken = default)
        {
            if (connectionReopened)
            {
                await owner.AcquireLockAsync(cancellationToken);
            }

            return this;
        }

        public void Dispose()
        {
            if (released)
            {
                return;
            }

            released = true;
            owner.Release();
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
