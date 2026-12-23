using Microsoft.Data.Sqlite;
using RocketCalc.Core;
using RocketCalc.Core.Models;
using RocketCalc.Data;

namespace RocketCalc.Tests;

/// <summary>
/// Проверка справочной базы. Для каждого теста создаётся свой временный файл базы,
/// после теста он удаляется.
/// </summary>
public class DatabaseTests : IDisposable
{
    private readonly string _dbPath;
    private readonly SqliteReferenceRepository _repository;

    public DatabaseTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"rocketcalc_test_{Guid.NewGuid():N}.db");
        DatabaseInitializer.EnsureCreated(_dbPath);
        _repository = new SqliteReferenceRepository(_dbPath);
    }

    public void Dispose()
    {
        File.Delete(_dbPath);
    }

    [Fact]
    public void EnsureCreated_FillsAllReferenceTables()
    {
        Assert.True(_repository.GetPropellants().Count > 0);
        Assert.True(_repository.GetEngines().Count > 0);
        Assert.True(_repository.GetMaterials().Count > 0);
    }

    [Fact]
    public void EnsureCreated_CalledTwice_DoesNotDuplicateData()
    {
        int enginesBefore = _repository.GetEngines().Count;

        DatabaseInitializer.EnsureCreated(_dbPath);

        Assert.Equal(enginesBefore, _repository.GetEngines().Count);
    }

    [Fact]
    public void EngineFromDatabase_HasItsOwnMixtureRatioAndMassFlow()
    {
        var merlin = _repository.GetEngines().First(e => e.Name.StartsWith("Merlin"));
        var rd180 = _repository.GetEngines().First(e => e.Name.StartsWith("RD-180"));

        Assert.Equal(2.6, merlin.MixtureRatio, 2);
        Assert.Equal(2.72, rd180.MixtureRatio, 2);
        Assert.Equal(287.5, merlin.MassFlow, 1);
    }

    [Fact]
    public void EveryEngine_BelongsToExistingPropellant()
    {
        var propellants = _repository.GetPropellants();

        foreach (var engine in _repository.GetEngines())
        {
            Assert.Contains(propellants, p => p.Id == engine.PropellantId);
        }
    }

    // ---------- Изменение справочника ----------

    [Fact]
    public void AddEngine_SavesItAndGivesNewId()
    {
        var propellant = _repository.GetPropellants().First();
        var newEngine = new Engine(0, "Тестовый двигатель", propellant.Id, 500_000, 320.5, 2.5, 700, 2.5);

        int newId = _repository.AddEngine(newEngine);

        var saved = _repository.GetEngines().Single(e => e.Id == newId);
        Assert.Equal(newEngine with { Id = newId }, saved);
    }

    [Fact]
    public void UpdateEngine_ChangesOnlyThatEngine()
    {
        var engines = _repository.GetEngines();
        var first = engines[0];

        _repository.UpdateEngine(first with { Name = "Новое название", Thrust = 123_000, MixtureRatio = 3.1 });

        var after = _repository.GetEngines();
        Assert.Equal(engines.Count, after.Count);
        Assert.Equal("Новое название", after.Single(e => e.Id == first.Id).Name);
        Assert.Equal(123_000, after.Single(e => e.Id == first.Id).Thrust);
        Assert.Equal(3.1, after.Single(e => e.Id == first.Id).MixtureRatio);
        Assert.Equal(engines[1], after.Single(e => e.Id == engines[1].Id));
    }

    [Fact]
    public void DeleteEngine_RemovesIt()
    {
        var engine = _repository.GetEngines().First();

        _repository.DeleteEngine(engine.Id);

        Assert.DoesNotContain(_repository.GetEngines(), e => e.Id == engine.Id);
    }

    [Fact]
    public void AddPropellant_SavesItAndItCanBeUsedByNewEngine()
    {
        int propellantId = _repository.AddPropellant(new Propellant(0, "Метан + жидкий кислород", 422, 1141));

        int engineId = _repository.AddEngine(
            new Engine(0, "Тестовый метановый", propellantId, 2_000_000, 350, 3.6, 1600, 3.1));

        Assert.Contains(_repository.GetPropellants(), p => p.Id == propellantId && p.FuelDensity == 422);
        Assert.Contains(_repository.GetEngines(),
            e => e.Id == engineId && e.PropellantId == propellantId && e.MixtureRatio == 3.6);
    }

    [Fact]
    public void UpdatePropellant_ChangesItsValues()
    {
        var propellant = _repository.GetPropellants().First();

        _repository.UpdatePropellant(propellant with { FuelDensity = 900 });

        Assert.Equal(900, _repository.GetPropellants().Single(p => p.Id == propellant.Id).FuelDensity);
    }

    [Fact]
    public void DeletePropellant_WithoutEngines_RemovesIt()
    {
        int propellantId = _repository.AddPropellant(new Propellant(0, "Метан + жидкий кислород", 422, 1141));

        _repository.DeletePropellant(propellantId);

        Assert.DoesNotContain(_repository.GetPropellants(), p => p.Id == propellantId);
    }

    [Fact]
    public void DeletePropellant_UsedByEngine_IsRejectedByDatabase()
    {
        // Первую проверку делает ReferenceValidator, база — вторая линия защиты
        var usedPropellant = _repository.GetPropellants().First();

        Assert.ThrowsAny<Exception>(() => _repository.DeletePropellant(usedPropellant.Id));

        Assert.Contains(_repository.GetPropellants(), p => p.Id == usedPropellant.Id);
    }

    [Fact]
    public void AddMaterial_SavesItAndGivesNewId()
    {
        var newMaterial = new TankMaterial(0, "Титановый сплав", 4430);

        int newId = _repository.AddMaterial(newMaterial);

        var saved = _repository.GetMaterials().Single(m => m.Id == newId);
        Assert.Equal(newMaterial with { Id = newId }, saved);
    }

    [Fact]
    public void UpdateMaterial_ChangesItsValues()
    {
        var material = _repository.GetMaterials().First();

        _repository.UpdateMaterial(material with { Name = "Новое название", Density = 3000 });

        var after = _repository.GetMaterials().Single(m => m.Id == material.Id);
        Assert.Equal("Новое название", after.Name);
        Assert.Equal(3000, after.Density);
    }

    [Fact]
    public void DeleteMaterial_RemovesIt()
    {
        var material = _repository.GetMaterials().First();

        _repository.DeleteMaterial(material.Id);

        Assert.DoesNotContain(_repository.GetMaterials(), m => m.Id == material.Id);
    }

    [Fact]
    public void ChangesArePersisted_WhenRepositoryIsCreatedAgain()
    {
        _repository.AddEngine(new Engine(0, "Тестовый двигатель", 1, 500_000, 320, 3.0, 700, 2.5));

        var anotherRepository = new SqliteReferenceRepository(_dbPath);

        Assert.Contains(anotherRepository.GetEngines(), e => e.Name == "Тестовый двигатель");
    }

    [Fact]
    public void EnsureCreated_UpgradesOldDatabase_MovingRatioFromPropellantToEngine()
    {
        string oldDbPath = Path.Combine(Path.GetTempPath(), $"rocketcalc_old_{Guid.NewGuid():N}.db");
        try
        {
            using (var connection = new SqliteConnection($"Data Source={oldDbPath};Pooling=False"))
            {
                connection.Open();
                using var command = connection.CreateCommand();
                command.CommandText = """
                    CREATE TABLE propellants (
                        id               INTEGER PRIMARY KEY,
                        name             TEXT NOT NULL,
                        fuel_density     REAL NOT NULL,
                        oxidizer_density REAL NOT NULL,
                        default_ratio    REAL NOT NULL
                    );
                    CREATE TABLE engines (
                        id            INTEGER PRIMARY KEY,
                        name          TEXT NOT NULL,
                        propellant_id INTEGER NOT NULL REFERENCES propellants(id),
                        thrust_n      REAL NOT NULL,
                        isp_s         REAL NOT NULL,
                        mass_kg       REAL NOT NULL,
                        length_m      REAL NOT NULL
                    );
                    INSERT INTO propellants (id, name, fuel_density, oxidizer_density, default_ratio)
                        VALUES (1, 'Старая пара', 810, 1141, 2.7);
                    INSERT INTO engines (id, name, propellant_id, thrust_n, isp_s, mass_kg, length_m)
                        VALUES (1, 'Старый двигатель', 1, 100000, 300, 500, 3.0);
                    """;
                command.ExecuteNonQuery();
            }

            DatabaseInitializer.EnsureCreated(oldDbPath);
            var repository = new SqliteReferenceRepository(oldDbPath);

            var migrated = Assert.Single(repository.GetEngines());
            Assert.Equal("Старый двигатель", migrated.Name);
            Assert.Equal(2.7, migrated.MixtureRatio, 3);

            int newPropellantId = repository.AddPropellant(new Propellant(0, "Новая пара", 800, 1100));
            Assert.Contains(repository.GetPropellants(), p => p.Id == newPropellantId);
        }
        finally
        {
            File.Delete(oldDbPath);
        }
    }

    [Fact]
    public void DataFromDatabase_GivesDeltaVFromTask()
    {
        var propellant = _repository.GetPropellants().First(p => p.Name.StartsWith("Керосин"));
        var engine = _repository.GetEngines().First(e => e.Name.StartsWith("Merlin"));
        var material = _repository.GetMaterials().First(m => m.Name.StartsWith("Алюминиевый"));

        var input = new RocketInput
        {
            Propellant = propellant,
            TankDiameter = 3.0,
            TankLength = 10,
            WallThickness = 0.006,
            Material = material,
            FillFactor = 0.97,
            Engine = engine,
            EngineCount = 1,
            PayloadMass = 5000,
            Gravity = 9.81
        };

        var result = new RocketCalculator().Calculate(input);

        Assert.Equal(8567, result.DeltaV, 0);
    }
}
