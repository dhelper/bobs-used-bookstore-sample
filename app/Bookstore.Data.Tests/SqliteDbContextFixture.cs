using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Bookstore.Data.Tests;

/// <summary>SQLite in-memory database; the connection stays open for the test's lifetime.</summary>
public abstract class SqliteTestBase : IDisposable
{
    private readonly SqliteConnection connection;
    private readonly DbContextOptions<ApplicationDbContext> options;

    protected SqliteTestBase()
    {
        connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;

        using var context = NewContext();
        context.Database.EnsureCreated();
    }

    /// <summary>A fresh context on the same database, so reads hit the DB, not the change tracker.</summary>
    protected ApplicationDbContext NewContext() => new SqliteApplicationDbContext(options);

    public void Dispose()
    {
        connection.Dispose();
        GC.SuppressFinalize(this);
    }
}

/// <summary>
/// SQL Server generates the [Timestamp] RowVersion column; SQLite does not, so it is made
/// optional here. Production code is untouched.
/// </summary>
internal sealed class SqliteApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : ApplicationDbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var rowVersion = entityType.FindProperty(nameof(Domain.Entity.RowVersion));
            if (rowVersion is not null)
            {
                rowVersion.IsNullable = true;
                rowVersion.ValueGenerated = Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.Never;
                rowVersion.IsConcurrencyToken = false;
            }
        }
    }
}
