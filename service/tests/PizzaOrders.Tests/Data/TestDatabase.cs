using Microsoft.Data.Sqlite;
using PizzaOrders.Data;

namespace PizzaOrders.Tests.Data;

/// <summary>A real SQLite file that is deleted after the test.</summary>
public sealed class TestDatabase : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"pizza-{Guid.NewGuid():N}.db");

    public TestDatabase()
    {
        Database = new Database(ConnectionString);
        Database.Initialize();
    }

    public string ConnectionString => $"Data Source={_path}";

    public Database Database { get; }

    public void Dispose()
    {
        using (var connection = Database.Open())
            SqliteConnection.ClearPool(connection);
        foreach (var suffix in new[] { "", "-wal", "-shm" })
            File.Delete(_path + suffix);
    }
}
