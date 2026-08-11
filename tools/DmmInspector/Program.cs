using Microsoft.Data.Sqlite;

SQLitePCL.raw.SetProvider(new SQLitePCL.SQLite3Provider_winsqlite3());

var folder = args.Length > 0
    ? args[0]
    : @"C:\Users\haisl\Documents\DMM-Line\Test";

foreach (var file in Directory.EnumerateFiles(folder, "*.dmm").OrderBy(Path.GetFileName))
{
    using var connection = new SqliteConnection($"Data Source={file}");
    connection.Open();

    Console.WriteLine($"FILE {Path.GetFileName(file)}");

    using (var config = connection.CreateCommand())
    {
        config.CommandText = "PRAGMA table_info(HantekConfiguration);";
        using var reader = config.ExecuteReader();
        Console.Write("  CONFIG_COLUMNS");
        while (reader.Read())
        {
            Console.Write($" {reader.GetString(1)}");
        }
        Console.WriteLine();
    }

    using (var config = connection.CreateCommand())
    {
        config.CommandText = "SELECT * FROM HantekConfiguration LIMIT 1;";
        using var reader = config.ExecuteReader();
        if (reader.Read())
        {
            Console.Write("  CONFIG_ROW");
            for (var i = 0; i < reader.FieldCount; i++)
            {
                Console.Write($" {reader.GetName(i)}={reader.GetValue(i)}");
            }
            Console.WriteLine();
        }
    }

    using (var stats = connection.CreateCommand())
    {
        stats.CommandText = "PRAGMA table_info(HantekMeasurements);";
        using var reader = stats.ExecuteReader();
        Console.Write("  MEAS_COLUMNS");
        while (reader.Read())
        {
            Console.Write($" {reader.GetString(1)}");
        }
        Console.WriteLine();
    }

    using (var distinct = connection.CreateCommand())
    {
        distinct.CommandText = "SELECT * FROM HantekMeasurements LIMIT 3;";
        using var reader = distinct.ExecuteReader();
        while (reader.Read())
        {
            Console.Write("  SAMPLE_ROW");
            for (var i = 0; i < reader.FieldCount; i++)
            {
                Console.Write($" {reader.GetName(i)}={reader.GetValue(i)}");
            }
            Console.WriteLine();
        }
    }

    Console.WriteLine();
}
