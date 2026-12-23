using Microsoft.Data.Sqlite;

namespace RocketCalc.Data;

/// <summary>
/// Создаёт файл базы данных с таблицами и заполняет справочники начальными данными.
/// Если база уже есть и не пуста, ничего не меняет.
/// Чтобы вернуть справочники в исходное состояние, достаточно удалить файл базы.
/// </summary>
public static class DatabaseInitializer
{
    // Единицы в базе: плотности — кг/м³, тяга — Н, масса — кг, длина — м, Isp — с, O/F — безразмерное.
    private const string CreateTablesSql = """
        CREATE TABLE IF NOT EXISTS propellants (
            id               INTEGER PRIMARY KEY,
            name             TEXT NOT NULL,
            fuel_density     REAL NOT NULL,
            oxidizer_density REAL NOT NULL
        );

        CREATE TABLE IF NOT EXISTS engines (
            id            INTEGER PRIMARY KEY,
            name          TEXT NOT NULL,
            propellant_id INTEGER NOT NULL REFERENCES propellants(id),
            thrust_n      REAL NOT NULL,
            isp_s         REAL NOT NULL,
            mixture_ratio REAL NOT NULL,
            mass_kg       REAL NOT NULL,
            length_m      REAL NOT NULL
        );

        CREATE TABLE IF NOT EXISTS materials (
            id      INTEGER PRIMARY KEY,
            name    TEXT NOT NULL,
            density REAL NOT NULL
        );
        """;

    // Двигатели — по открытым справочным данным (вакуумные тяга и Isp); длины и O/F округлены.
    // Для Merlin 1D Vacuum оставлено O/F = 2,6, как в примере из задания.
    private const string SeedSql = """
        INSERT INTO propellants (id, name, fuel_density, oxidizer_density) VALUES
            (1, 'Керосин RP-1 + жидкий кислород',      810, 1141),
            (2, 'Жидкий водород + жидкий кислород',     71, 1141);

        INSERT INTO engines (id, name, propellant_id, thrust_n, isp_s, mixture_ratio, mass_kg, length_m) VALUES
            (1, 'Merlin 1D Vacuum', 1,  981000, 348.0, 2.60,  470, 3.5),
            (2, 'RD-180',           1, 4150000, 338.0, 2.72, 5480, 3.56),
            (3, 'F-1',              1, 7770000, 304.0, 2.27, 8400, 5.6),
            (4, 'RL10B-2',          2,  110100, 465.5, 5.50,  301, 4.15),
            (5, 'J-2',              2, 1033100, 421.0, 5.50, 1788, 3.4),
            (6, 'RS-25',            2, 2279000, 452.3, 6.00, 3177, 4.3);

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
        MigrateOldSchemaIfNeeded(connection);

        if (IsEmpty(connection, "propellants"))
            Execute(connection, SeedSql);
    }

    /// <summary>
    /// Старая версия базы хранила O/F (default_ratio) у топливной пары, а не у двигателя.
    /// Если таблица engines ещё без mixture_ratio, переносим O/F в двигатели и пересобираем таблицы.
    /// </summary>
    private static void MigrateOldSchemaIfNeeded(SqliteConnection connection)
    {
        if (ColumnExists(connection, "engines", "mixture_ratio"))
            return;

        // O/F берём из топливной пары двигателя; если в старой таблице его нет — 1.0 как запасное значение.
        string ratioSelect = ColumnExists(connection, "propellants", "default_ratio")
            ? "COALESCE((SELECT default_ratio FROM propellants WHERE id = e.propellant_id), 1.0)"
            : "1.0";

        Execute(connection, "PRAGMA foreign_keys = OFF;");
        try
        {
            Execute(connection, $"""
                BEGIN TRANSACTION;

                CREATE TABLE propellants_new (
                    id               INTEGER PRIMARY KEY,
                    name             TEXT NOT NULL,
                    fuel_density     REAL NOT NULL,
                    oxidizer_density REAL NOT NULL
                );

                INSERT INTO propellants_new (id, name, fuel_density, oxidizer_density)
                SELECT id, name, fuel_density, oxidizer_density FROM propellants;

                CREATE TABLE engines_new (
                    id            INTEGER PRIMARY KEY,
                    name          TEXT NOT NULL,
                    propellant_id INTEGER NOT NULL REFERENCES propellants(id),
                    thrust_n      REAL NOT NULL,
                    isp_s         REAL NOT NULL,
                    mixture_ratio REAL NOT NULL,
                    mass_kg       REAL NOT NULL,
                    length_m      REAL NOT NULL
                );

                INSERT INTO engines_new (id, name, propellant_id, thrust_n, isp_s, mixture_ratio, mass_kg, length_m)
                SELECT e.id, e.name, e.propellant_id, e.thrust_n, e.isp_s, {ratioSelect}, e.mass_kg, e.length_m
                FROM engines e;

                DROP TABLE engines;
                DROP TABLE propellants;
                ALTER TABLE propellants_new RENAME TO propellants;
                ALTER TABLE engines_new RENAME TO engines;

                COMMIT;
                """);
        }
        finally
        {
            Execute(connection, "PRAGMA foreign_keys = ON;");
        }
    }

    private static bool ColumnExists(SqliteConnection connection, string table, string column)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA table_info({table})";
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            if (reader.GetString(1) == column)
                return true;
        }

        return false;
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
