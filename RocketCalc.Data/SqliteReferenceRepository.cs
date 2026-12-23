using Microsoft.Data.Sqlite;
using RocketCalc.Core;
using RocketCalc.Core.Models;

namespace RocketCalc.Data;

/// <summary>
/// Читает справочники из файла SQLite, а также добавляет, изменяет и удаляет двигатели,
/// топливные пары и материалы бака.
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
            "SELECT id, name, fuel_density, oxidizer_density FROM propellants ORDER BY id",
            row => new Propellant(
                row.GetInt32(0),
                row.GetString(1),
                row.GetDouble(2),
                row.GetDouble(3)));
    }

    public List<Engine> GetEngines()
    {
        return Query(
            "SELECT id, name, propellant_id, thrust_n, isp_s, mixture_ratio, mass_kg, length_m FROM engines ORDER BY id",
            row => new Engine(
                row.GetInt32(0),
                row.GetString(1),
                row.GetInt32(2),
                row.GetDouble(3),
                row.GetDouble(4),
                row.GetDouble(5),
                row.GetDouble(6),
                row.GetDouble(7)));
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

    // ---------- Изменение двигателей ----------

    public int AddEngine(Engine engine)
    {
        return Insert(
            """
            INSERT INTO engines (name, propellant_id, thrust_n, isp_s, mixture_ratio, mass_kg, length_m)
            VALUES ($name, $propellantId, $thrust, $isp, $ratio, $mass, $length)
            """,
            ("$name", engine.Name.Trim()),
            ("$propellantId", engine.PropellantId),
            ("$thrust", engine.Thrust),
            ("$isp", engine.Isp),
            ("$ratio", engine.MixtureRatio),
            ("$mass", engine.Mass),
            ("$length", engine.Length));
    }

    public void UpdateEngine(Engine engine)
    {
        Execute(
            """
            UPDATE engines
            SET name = $name, propellant_id = $propellantId,
                thrust_n = $thrust, isp_s = $isp, mixture_ratio = $ratio,
                mass_kg = $mass, length_m = $length
            WHERE id = $id
            """,
            ("$id", engine.Id),
            ("$name", engine.Name.Trim()),
            ("$propellantId", engine.PropellantId),
            ("$thrust", engine.Thrust),
            ("$isp", engine.Isp),
            ("$ratio", engine.MixtureRatio),
            ("$mass", engine.Mass),
            ("$length", engine.Length));
    }

    public void DeleteEngine(int engineId)
    {
        Execute("DELETE FROM engines WHERE id = $id", ("$id", engineId));
    }

    // ---------- Изменение топливных пар ----------

    public int AddPropellant(Propellant propellant)
    {
        return Insert(
            """
            INSERT INTO propellants (name, fuel_density, oxidizer_density)
            VALUES ($name, $fuelDensity, $oxidizerDensity)
            """,
            ("$name", propellant.Name.Trim()),
            ("$fuelDensity", propellant.FuelDensity),
            ("$oxidizerDensity", propellant.OxidizerDensity));
    }

    public void UpdatePropellant(Propellant propellant)
    {
        Execute(
            """
            UPDATE propellants
            SET name = $name, fuel_density = $fuelDensity,
                oxidizer_density = $oxidizerDensity
            WHERE id = $id
            """,
            ("$id", propellant.Id),
            ("$name", propellant.Name.Trim()),
            ("$fuelDensity", propellant.FuelDensity),
            ("$oxidizerDensity", propellant.OxidizerDensity));
    }

    public void DeletePropellant(int propellantId)
    {
        Execute("DELETE FROM propellants WHERE id = $id", ("$id", propellantId));
    }

    // ---------- Изменение материалов бака ----------

    public int AddMaterial(TankMaterial material)
    {
        return Insert(
            """
            INSERT INTO materials (name, density)
            VALUES ($name, $density)
            """,
            ("$name", material.Name.Trim()),
            ("$density", material.Density));
    }

    public void UpdateMaterial(TankMaterial material)
    {
        Execute(
            """
            UPDATE materials
            SET name = $name, density = $density
            WHERE id = $id
            """,
            ("$id", material.Id),
            ("$name", material.Name.Trim()),
            ("$density", material.Density));
    }

    public void DeleteMaterial(int materialId)
    {
        Execute("DELETE FROM materials WHERE id = $id", ("$id", materialId));
    }

    // ---------- Общий код запросов ----------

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

    /// <summary>Выполняет INSERT, UPDATE или DELETE. Значения передаются параметрами, а не вставляются в текст запроса.</summary>
    private void Execute(string sql, params (string Name, object Value)[] parameters)
    {
        using var connection = SqliteHelper.OpenConnection(_dbPath);
        using var command = CreateCommand(connection, sql, parameters);
        command.ExecuteNonQuery();
    }

    /// <summary>Выполняет INSERT и возвращает номер (id) добавленной строки.</summary>
    private int Insert(string sql, params (string Name, object Value)[] parameters)
    {
        using var connection = SqliteHelper.OpenConnection(_dbPath);
        using var command = CreateCommand(connection, sql + "; SELECT last_insert_rowid()", parameters);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static SqliteCommand CreateCommand(
        SqliteConnection connection, string sql, (string Name, object Value)[] parameters)
    {
        SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;

        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return command;
    }
}
