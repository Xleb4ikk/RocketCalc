using Microsoft.Data.Sqlite;
using RocketCalc.Core;
using RocketCalc.Core.Models;

namespace RocketCalc.Data;

/// <summary>
/// Читает справочники из файла SQLite.
/// </summary>
public class SqliteReferenceRepository : IReferenceRepository
{
    private readonly string _dbPath;

    public SqliteReferenceRepository(string dbPath)
    {
        _dbPath = dbPath;
    }

    public List<Propellant> GetPropellants()
    {
        return Query(
            "SELECT id, name, fuel_density, oxidizer_density, default_ratio FROM propellants ORDER BY id",
            row => new Propellant(
                row.GetInt32(0),
                row.GetString(1),
                row.GetDouble(2),
                row.GetDouble(3),
                row.GetDouble(4)));
    }

    public List<Engine> GetEngines()
    {
        return Query(
            "SELECT id, name, propellant_id, thrust_n, isp_s, mass_kg, length_m FROM engines ORDER BY id",
            row => new Engine(
                row.GetInt32(0),
                row.GetString(1),
                row.GetInt32(2),
                row.GetDouble(3),
                row.GetDouble(4),
                row.GetDouble(5),
                row.GetDouble(6)));
    }

    public List<TankMaterial> GetMaterials()
    {
        return Query(
            "SELECT id, name, density FROM materials ORDER BY id",
            row => new TankMaterial(
                row.GetInt32(0),
                row.GetString(1),
                row.GetDouble(2)));
    }

    /// <summary>Выполняет запрос и превращает каждую строку результата в объект с помощью readRow.</summary>
    private List<T> Query<T>(string sql, Func<SqliteDataReader, T> readRow)
    {
        var rows = new List<T>();

        using var connection = SqliteHelper.OpenConnection(_dbPath);
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            rows.Add(readRow(reader));
        }

        return rows;
    }
}
