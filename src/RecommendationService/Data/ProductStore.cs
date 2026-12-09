using Microsoft.Data.Sqlite;

namespace RecommendationService.Data;

public class ProductStore
{
    private readonly string connectionString;

    public ProductStore(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        connectionString = new SqliteConnectionStringBuilder { DataSource = path }.ToString();
        using var db = Open();
        using var command = db.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS Products (Id INTEGER PRIMARY KEY, Name TEXT NOT NULL);
            INSERT OR IGNORE INTO Products (Id, Name) VALUES (1, 'Kaffebønner'), (2, 'Kaffefilter');
            """;
        command.ExecuteNonQuery();
    }

    private SqliteConnection Open()
    {
        var db = new SqliteConnection(connectionString);
        db.Open();
        return db;
    }

    public string[] GetNames()
    {
        using var db = Open();
        using var command = db.CreateCommand();
        command.CommandText = "SELECT Name FROM Products ORDER BY Id";
        using var rows = command.ExecuteReader();
        var names = new List<string>();
        while (rows.Read()) names.Add(rows.GetString(0));
        return names.ToArray();
    }
}
