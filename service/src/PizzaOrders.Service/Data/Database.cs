using System.Reflection;
using Dapper;
using Microsoft.Data.Sqlite;

namespace PizzaOrders.Data;

/// <summary>Opens connections to the SQLite file and creates its tables on first use.</summary>
public sealed class Database
{
    private readonly string _connectionString;

    public Database(string connectionString) =>
        _connectionString = new SqliteConnectionStringBuilder(connectionString) { ForeignKeys = true }.ToString();

    public SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }

    /// <summary>Runs the scripts in Data/Sql in name order. Every script is safe to run again.</summary>
    public void Initialize()
    {
        using var connection = Open();
        connection.Execute("PRAGMA journal_mode = WAL"); // reads carry on while an order is being saved

        var assembly = Assembly.GetExecutingAssembly();
        var scripts = assembly.GetManifestResourceNames().Where(name => name.EndsWith(".sql")).Order(StringComparer.Ordinal);
        foreach (var script in scripts)
        {
            using var reader = new StreamReader(assembly.GetManifestResourceStream(script)!);
            connection.Execute(reader.ReadToEnd());
        }
    }
}
