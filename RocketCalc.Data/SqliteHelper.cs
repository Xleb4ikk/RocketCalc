using Microsoft.Data.Sqlite;

namespace RocketCalc.Data;

/// <summary>
/// Общий код открытия соединения с файлом базы данных.
/// </summary>
internal static class SqliteHelper
{
    public static SqliteConnection OpenConnection(string dbPath)
    {
        // Pooling=False: соединение закрывается сразу, файл базы не остаётся занятым
        var connection = new SqliteConnection($"Data Source={dbPath};Pooling=False");
        connection.Open();
        return connection;
    }
}
