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
    public void EveryEngine_BelongsToExistingPropellant()
    {
        var propellants = _repository.GetPropellants();

        foreach (var engine in _repository.GetEngines())
        {
            Assert.Contains(propellants, p => p.Id == engine.PropellantId);
        }
    }

    [Fact]
    public void DataFromDatabase_GivesDeltaVFromTask()
    {
        // Те же данные, что в примере из задания, но взятые из базы, а не вписанные в код
        var propellant = _repository.GetPropellants().First(p => p.Name.StartsWith("Керосин"));
        var engine = _repository.GetEngines().First(e => e.Name.StartsWith("Merlin"));
        var material = _repository.GetMaterials().First(m => m.Name.StartsWith("Алюминиевый"));

        var input = new RocketInput
        {
            Propellant = propellant,
            MixtureRatio = propellant.DefaultRatio,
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
