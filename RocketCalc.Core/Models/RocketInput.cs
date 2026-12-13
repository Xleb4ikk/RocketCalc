namespace RocketCalc.Core.Models;

/// <summary>
/// Исходные данные для расчёта. Все величины в СИ (метры, килограммы, секунды).
/// </summary>
public record RocketInput
{
    /// <summary>Топливная пара.</summary>
    public required Propellant Propellant { get; init; }

    /// <summary>Соотношение окислителя к горючему (O/F).</summary>
    public required double MixtureRatio { get; init; }

    /// <summary>Диаметр бака, м.</summary>
    public required double TankDiameter { get; init; }

    /// <summary>Длина цилиндрической части бака, м (днища сюда не входят).</summary>
    public required double TankLength { get; init; }

    /// <summary>Толщина стенки бака, м.</summary>
    public required double WallThickness { get; init; }

    /// <summary>Материал бака.</summary>
    public required TankMaterial Material { get; init; }

    /// <summary>Коэффициент заполнения бака (0,95–0,98): доля объёма, занятая топливом.</summary>
    public required double FillFactor { get; init; }

    /// <summary>Двигатель.</summary>
    public required Engine Engine { get; init; }

    /// <summary>Количество двигателей.</summary>
    public required int EngineCount { get; init; }

    /// <summary>Масса полезной нагрузки, кг.</summary>
    public required double PayloadMass { get; init; }

    /// <summary>Ускорение свободного падения g, м/с². Нужно только для TWR, 0 — открытый космос.</summary>
    public required double Gravity { get; init; }
}
