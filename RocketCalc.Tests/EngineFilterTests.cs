using RocketCalc.Core.Models;

namespace RocketCalc.Tests;

/// <summary>
/// Проверка поиска двигателей по фильтру. База данных не нужна: список двигателей собираем вручную.
/// </summary>
public class EngineFilterTests
{
    private const int Kerosene = 1;
    private const int Hydrogen = 2;

    // Id, название, топливная пара, тяга (Н), Isp (с), O/F, масса (кг), длина (м)
    private readonly List<Engine> _engines = new()
    {
        new Engine(1, "Merlin 1D Vacuum", Kerosene, 981_000, 348, 2.6, 470, 3.5),
        new Engine(2, "RD-180", Kerosene, 4_150_000, 338, 2.72, 5480, 3.56),
        new Engine(3, "RL10B-2", Hydrogen, 110_100, 465.5, 5.5, 301, 4.15),
        new Engine(4, "RS-25", Hydrogen, 2_279_000, 452.3, 6.0, 3177, 4.3),
    };

    private static List<string> Names(List<Engine> engines)
    {
        return engines.Select(e => e.Name).ToList();
    }

    [Fact]
    public void EmptyFilter_KeepsAllEngines()
    {
        var found = new EngineFilter().Apply(_engines);

        Assert.Equal(4, found.Count);
    }

    [Fact]
    public void ByPropellant_KeepsOnlyEnginesOfThatPropellant()
    {
        var found = new EngineFilter { PropellantId = Hydrogen }.Apply(_engines);

        Assert.Equal(new[] { "RL10B-2", "RS-25" }, Names(found));
    }

    [Fact]
    public void ByThrustRange_KeepsEnginesInsideRange()
    {
        var filter = new EngineFilter { MinThrust = 500_000, MaxThrust = 3_000_000 };

        Assert.Equal(new[] { "Merlin 1D Vacuum", "RS-25" }, Names(filter.Apply(_engines)));
    }

    [Fact]
    public void RangeBounds_AreIncluded()
    {
        // Тяга Merlin ровно 981000 Н: и как нижняя, и как верхняя граница он должен проходить
        Assert.Contains(_engines[0], new EngineFilter { MinThrust = 981_000 }.Apply(_engines));
        Assert.Contains(_engines[0], new EngineFilter { MaxThrust = 981_000 }.Apply(_engines));
    }

    [Fact]
    public void OnlyMinOrOnlyMax_WorksWithOpenRange()
    {
        Assert.Equal(new[] { "RL10B-2", "RS-25" }, Names(new EngineFilter { MinIsp = 400 }.Apply(_engines)));
        Assert.Equal(new[] { "Merlin 1D Vacuum", "RD-180" }, Names(new EngineFilter { MaxIsp = 350 }.Apply(_engines)));
    }

    [Fact]
    public void ByMixtureRatioRange_KeepsEnginesInsideRange()
    {
        var filter = new EngineFilter { MinMixtureRatio = 2.5, MaxMixtureRatio = 3.0 };

        Assert.Equal(new[] { "Merlin 1D Vacuum", "RD-180" }, Names(filter.Apply(_engines)));
    }

    [Fact]
    public void ByMassFlowRange_FiltersByDerivedMassFlow()
    {
        var filter = new EngineFilter { MinMassFlow = 100, MaxMassFlow = 600 };

        Assert.Equal(new[] { "Merlin 1D Vacuum", "RS-25" }, Names(filter.Apply(_engines)));
        Assert.Equal(new[] { "RL10B-2" }, Names(new EngineFilter { MaxMassFlow = 30 }.Apply(_engines)));
    }

    [Fact]
    public void ByMassAndLength_FilterIndependently()
    {
        Assert.Equal(new[] { "RL10B-2" }, Names(new EngineFilter { MaxMass = 400 }.Apply(_engines)));
        Assert.Equal(new[] { "RL10B-2", "RS-25" }, Names(new EngineFilter { MinLength = 4 }.Apply(_engines)));
    }

    [Fact]
    public void ByName_IgnoresCaseAndSpaces()
    {
        var found = new EngineFilter { NameContains = "  merlin " }.Apply(_engines);

        Assert.Equal(new[] { "Merlin 1D Vacuum" }, Names(found));
    }

    [Fact]
    public void SeveralConditions_MustAllBeMet()
    {
        var filter = new EngineFilter { PropellantId = Hydrogen, MinThrust = 1_000_000, MinIsp = 450 };

        Assert.Equal(new[] { "RS-25" }, Names(filter.Apply(_engines)));
    }

    [Fact]
    public void NothingMatches_ReturnsEmptyList()
    {
        var found = new EngineFilter { MinThrust = 100_000_000 }.Apply(_engines);

        Assert.Empty(found);
    }
}
