using Microsoft.Data.Sqlite;

namespace RocketCalc.Data;

/// <summary>
/// Создаёт файл базы данных с таблицами и заполняет справочники начальными данными.
/// Если база уже есть и не пуста, ничего не меняет.
/// Чтобы вернуть справочники в исходное состояние, достаточно удалить файл базы.
/// </summary>
public static class DatabaseInitializer
{
    // Единицы в базе: плотности — кг/м³, тяга — Н, масса — кг, длина — м, Isp — с.
    private const string CreateTablesSql = """
        CREATE TABLE IF NOT EXISTS propellants (
            id               INTEGER PRIMARY KEY,
            name             TEXT NOT NULL,
            fuel_density     REAL NOT NULL,
            oxidizer_density REAL NOT NULL,
            default_ratio    REAL NOT NULL
        );

        CREATE TABLE IF NOT EXISTS engines (
            id            INTEGER PRIMARY KEY,
            name          TEXT NOT NULL,
            propellant_id INTEGER NOT NULL REFERENCES propellants(id),
            thrust_n      REAL NOT NULL,
            isp_s         REAL NOT NULL,
            mass_kg       REAL NOT NULL,
            length_m      REAL NOT NULL
        );

        CREATE TABLE IF NOT EXISTS materials (
            id      INTEGER PRIMARY KEY,
            name    TEXT NOT NULL,
            density REAL NOT NULL
        );
        """;

    // Двигатели — по открытым справочным данным (вакуумные тяга и Isp); длины округлены.
    private const string SeedSql = """
        INSERT INTO propellants (id, name, fuel_density, oxidizer_density, default_ratio) VALUES
            (1, 'Керосин RP-1 + жидкий кислород',      810, 1141, 2.6),
            (2, 'Жидкий водород + жидкий кислород',     71, 1141, 6.0);

        INSERT INTO engines (id, name, propellant_id, thrust_n, isp_s, mass_kg, length_m) VALUES
            (1, 'Merlin 1D Vacuum', 1,  981000, 348.0,  470, 3.5),
            (2, 'RD-180',           1, 4150000, 338.0, 5480, 3.56),
            (3, 'F-1',              1, 7770000, 304.0, 8400, 5.6),
            (4, 'RL10B-2',          2,  110100, 465.5,  301, 4.15),
            (5, 'J-2',              2, 1033100, 421.0, 1788, 3.4),
            (6, 'RS-25',            2, 2279000, 452.3, 3177, 4.3);

        INSERT INTO materials (id, name, density) VALUES
            (1, 'Алюминиевый сплав',  2700),
            (2, 'Нержавеющая сталь',  7900),
            (3, 'Титановый сплав',    4430),
            (4, 'Углепластик',        1600);
        """;

    public static void EnsureCreated(string dbPath)
    {
        using var connection = SqliteHelper.OpenConnection(dbPath);

        Execute(connection, CreateTablesSql);

        if (IsEmpty(connection, "propellants"))
            Execute(connection, SeedSql);
    }

    private static void Execute(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static bool IsEmpty(SqliteConnection connection, string table)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM {table}";
        long count = (long)command.ExecuteScalar()!;
        return count == 0;
    }
}
