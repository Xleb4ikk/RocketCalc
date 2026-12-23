using RocketCalc.Core;
using RocketCalc.Core.Models;

namespace RocketCalc.Tests;

/// <summary>
/// Проверка правил, по которым можно добавлять данные в справочник.
/// </summary>
public class ReferenceValidatorTests
{
    private readonly List<Propellant> _propellants = new()
    {
        new Propellant(1, "Керосин RP-1 + жидкий кислород", 810, 1141),
        new Propellant(2, "Жидкий водород + жидкий кислород", 71, 1141),
    };

    private readonly List<Engine> _engines = new()
    {
        new Engine(1, "Merlin 1D Vacuum", 1, 981_000, 348, 2.6, 470, 3.5),
        new Engine(2, "RL10B-2", 2, 110_100, 465.5, 5.5, 301, 4.15),
    };

    private readonly List<TankMaterial> _materials = new()
    {
        new TankMaterial(1, "Алюминиевый сплав", 2700),
        new TankMaterial(2, "Углепластик", 1600),
    };

    // ---------- Двигатели ----------

    [Fact]
    public void Engine_WithCorrectData_HasNoErrors()
    {
        var engine = new Engine(0, "Raptor", 1, 2_000_000, 350, 2.6, 1600, 3.1);

        Assert.Empty(ReferenceValidator.ValidateEngine(engine, _engines, _propellants));
    }

    [Fact]
    public void Engine_WithEmptyName_IsRejected()
    {
        var engine = new Engine(0, "   ", 1, 2_000_000, 350, 2.6, 1600, 3.1);

        Assert.Single(ReferenceValidator.ValidateEngine(engine, _engines, _propellants));
    }

    [Fact]
    public void Engine_WithExistingName_IsRejectedEvenIfCaseDiffers()
    {
        var engine = new Engine(0, " merlin 1d vacuum ", 1, 2_000_000, 350, 2.6, 1600, 3.1);

        Assert.Single(ReferenceValidator.ValidateEngine(engine, _engines, _propellants));
    }

    [Fact]
    public void Engine_EditedWithoutChangingName_IsNotConsideredDuplicate()
    {
        // Двигатель с Id = 1 уже называется Merlin: при изменении других полей это не ошибка
        var edited = new Engine(1, "Merlin 1D Vacuum", 1, 990_000, 348, 2.6, 470, 3.5);

        Assert.Empty(ReferenceValidator.ValidateEngine(edited, _engines, _propellants));
    }

    [Fact]
    public void Engine_WithUnknownPropellant_IsRejected()
    {
        var engine = new Engine(0, "Raptor", 99, 2_000_000, 350, 2.6, 1600, 3.1);

        Assert.Single(ReferenceValidator.ValidateEngine(engine, _engines, _propellants));
    }

    [Theory]
    [InlineData(0, 350, 2.6, 1600, 3.1)]
    [InlineData(2_000_000, -1, 2.6, 1600, 3.1)]
    [InlineData(2_000_000, 350, 0, 1600, 3.1)]
    [InlineData(2_000_000, 350, 2.6, 0, 3.1)]
    [InlineData(2_000_000, 350, 2.6, 1600, 0)]
    public void Engine_WithNotPositiveNumber_IsRejected(
        double thrust, double isp, double ratio, double mass, double length)
    {
        var engine = new Engine(0, "Raptor", 1, thrust, isp, ratio, mass, length);

        Assert.Single(ReferenceValidator.ValidateEngine(engine, _engines, _propellants));
    }

    // ---------- Топливные пары ----------

    [Fact]
    public void Propellant_WithCorrectData_HasNoErrors()
    {
        var propellant = new Propellant(0, "Метан + жидкий кислород", 422, 1141);

        Assert.Empty(ReferenceValidator.ValidatePropellant(propellant, _propellants));
    }

    [Fact]
    public void Propellant_WithExistingName_IsRejected()
    {
        var propellant = new Propellant(0, "керосин rp-1 + жидкий кислород", 810, 1141);

        Assert.Single(ReferenceValidator.ValidatePropellant(propellant, _propellants));
    }

    [Fact]
    public void Propellant_WithNotPositiveNumbers_GetsErrorForEach()
    {
        var propellant = new Propellant(0, "Метан + жидкий кислород", 0, -5);

        Assert.Equal(2, ReferenceValidator.ValidatePropellant(propellant, _propellants).Count);
    }

    // ---------- Удаление топливной пары ----------

    [Fact]
    public void Propellant_UsedByEngine_CannotBeDeleted()
    {
        string? error = ReferenceValidator.GetPropellantDeleteError(_propellants[0], _engines);

        Assert.NotNull(error);
    }

    [Fact]
    public void Propellant_WithoutEngines_CanBeDeleted()
    {
        var unused = new Propellant(3, "Метан + жидкий кислород", 422, 1141);

        Assert.Null(ReferenceValidator.GetPropellantDeleteError(unused, _engines));
    }

    // ---------- Материалы бака ----------

    [Fact]
    public void Material_WithCorrectData_HasNoErrors()
    {
        var material = new TankMaterial(0, "Титановый сплав", 4430);

        Assert.Empty(ReferenceValidator.ValidateMaterial(material, _materials));
    }

    [Fact]
    public void Material_WithEmptyName_IsRejected()
    {
        var material = new TankMaterial(0, "   ", 4430);

        Assert.Single(ReferenceValidator.ValidateMaterial(material, _materials));
    }

    [Fact]
    public void Material_WithExistingName_IsRejectedEvenIfCaseDiffers()
    {
        var material = new TankMaterial(0, " углепластик ", 1600);

        Assert.Single(ReferenceValidator.ValidateMaterial(material, _materials));
    }

    [Fact]
    public void Material_EditedWithoutChangingName_IsNotConsideredDuplicate()
    {
        var edited = new TankMaterial(1, "Алюминиевый сплав", 2750);

        Assert.Empty(ReferenceValidator.ValidateMaterial(edited, _materials));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Material_WithNotPositiveDensity_IsRejected(double density)
    {
        var material = new TankMaterial(0, "Титановый сплав", density);

        Assert.Single(ReferenceValidator.ValidateMaterial(material, _materials));
    }
}
