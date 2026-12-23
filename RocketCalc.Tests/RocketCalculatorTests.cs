using RocketCalc.Core;
using RocketCalc.Core.Models;

namespace RocketCalc.Tests;

/// <summary>
/// Тесты расчётного ядра. Контрольные значения взяты из примера в задании
/// (керосин + кислород, один двигатель 981 кН, нагрузка 5000 кг).
/// </summary>
public class RocketCalculatorTests
{
    private readonly RocketCalculator _calculator = new();

    // Исходные данные из примера в задании
    private static RocketInput CreateExampleInput()
    {
        var propellant = new Propellant(1, "RP-1 + жидкий кислород", 810, 1141);
        var engine = new Engine(1, "Merlin 1D Vacuum", 1, 981_000, 348, 2.6, 470, 3.5);
        var material = new TankMaterial(1, "Алюминиевый сплав", 2700);

        return new RocketInput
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
    }

    [Fact]
    public void Calculate_ExampleFromTask_GivesMassesFromTask()
    {
        var result = _calculator.Calculate(CreateExampleInput());

        Assert.Equal(1024.7, result.PropellantDensity, 1);
        Assert.Equal(84.82, result.TankVolume, 2);
        Assert.Equal(84309, result.PropellantMass, 0);
        Assert.Equal(1985, result.TankMass, 0);
        Assert.Equal(7455, result.DryMass, 0);
        Assert.Equal(91764, result.StartMass, 0);
    }

    [Fact]
    public void Calculate_ExampleFromTask_GivesFlightValuesFromTask()
    {
        var result = _calculator.Calculate(CreateExampleInput());

        Assert.Equal(8567, result.DeltaV, 0);
        Assert.Equal(981_000, result.Thrust, 0);
        Assert.Equal(287.5, result.MassFlow, 1);
        Assert.Equal(293, result.BurnTime, 0);
        Assert.Equal(1.09, result.TwrStart!.Value, 2);
        Assert.Equal(13.41, result.TwrEnd!.Value, 2);
    }

    [Fact]
    public void Calculate_ExampleFromTask_GivesDimensionsFromTask()
    {
        var result = _calculator.Calculate(CreateExampleInput());

        Assert.Equal(3.0, result.Diameter, 2);
        Assert.Equal(16.5, result.Length, 2);
    }

    [Fact]
    public void Engine_MassFlow_IsCalculatedFromThrustAndIsp()
    {
        var engine = CreateExampleInput().Engine;

        Assert.Equal(287.5, engine.MassFlow, 1);
    }

    [Fact]
    public void Calculate_TwoEngines_DoublesTotalMassFlow()
    {
        var input = CreateExampleInput() with { EngineCount = 2 };

        var result = _calculator.Calculate(input);

        Assert.Equal(574.9, result.MassFlow, 1);
        Assert.Equal(981_000 * 2, result.Thrust, 0);
    }

    [Fact]
    public void Calculate_Timeline_StartsWithStartMassAndEndsWithDryMass()
    {
        var result = _calculator.Calculate(CreateExampleInput());

        var first = result.Timeline.First();
        var last = result.Timeline.Last();

        Assert.Equal(0, first.Time, 6);
        Assert.Equal(result.StartMass, first.Mass, 3);
        Assert.Equal(result.BurnTime, last.Time, 6);
        Assert.Equal(result.DryMass, last.Mass, 3);
        Assert.Equal(10.7, first.Acceleration, 1);     // значения с графика из задания
        Assert.Equal(131.6, last.Acceleration, 1);
    }

    [Fact]
    public void Calculate_ZeroGravity_GivesNoTwrAndNoWarning()
    {
        var input = CreateExampleInput() with { Gravity = 0 };

        var result = _calculator.Calculate(input);

        Assert.Null(result.TwrStart);
        Assert.Null(result.TwrEnd);
        Assert.Empty(result.Warnings);
        Assert.Equal(10.69, result.AccelerationStart, 2);   // вместо TWR — ускорение a = F / m
    }

    [Fact]
    public void Calculate_TwrAtStartBelowOne_AddsWarning()
    {
        // Очень тяжёлая нагрузка: тяги не хватает, чтобы оторваться от поверхности
        var input = CreateExampleInput() with { PayloadMass = 50_000 };

        var result = _calculator.Calculate(input);

        Assert.True(result.TwrStart < 1);
        Assert.Contains(result.Warnings, w => w.Contains("не сможет взлететь"));
    }

    [Fact]
    public void Validate_ExampleFromTask_HasNoErrors()
    {
        var errors = _calculator.Validate(CreateExampleInput());

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_EngineFromAnotherPropellant_ReturnsError()
    {
        var hydrogenEngine = new Engine(2, "RL10B-2", 2, 110_100, 465.5, 5.5, 301, 4.15);
        var input = CreateExampleInput() with { Engine = hydrogenEngine };

        var errors = _calculator.Validate(input);

        Assert.Single(errors);
        Assert.Contains("не подходит к топливу", errors[0]);
    }

    [Fact]
    public void Validate_WallThickerThanRadius_ReturnsError()
    {
        var input = CreateExampleInput() with { WallThickness = 1.5 };   // радиус бака тоже 1,5 м

        var errors = _calculator.Validate(input);

        Assert.Contains(errors, e => e.Contains("меньше радиуса"));
    }

    [Fact]
    public void Validate_NegativePayload_ReturnsError()
    {
        var input = CreateExampleInput() with { PayloadMass = -1 };

        var errors = _calculator.Validate(input);

        Assert.Contains(errors, e => e.Contains("нагрузки"));
    }

    [Fact]
    public void Calculate_InvalidInput_ThrowsException()
    {
        var input = CreateExampleInput() with { TankDiameter = 0 };

        Assert.Throws<ArgumentException>(() => _calculator.Calculate(input));
    }
}
