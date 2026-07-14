using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RecipeChecker.Infrastructure.Data;

namespace RecipeChecker.Tests;

/// <summary>Creates an isolated in-memory SQLite database per test.</summary>
public sealed class TestDbFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public AppDbContext Db { get; }

    public TestDbFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        Db = new AppDbContext(options);
        Db.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Db.Dispose();
        _connection.Dispose();
    }
}
