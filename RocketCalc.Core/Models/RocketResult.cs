namespace RocketCalc.Core.Models;

/// <summary>
/// Одна точка графиков: состояние ракеты в момент времени t.
/// </summary>
/// <param name="Time">Время от старта, с.</param>
/// <param name="Mass">Масса ракеты, кг.</param>
/// <param name="Acceleration">Ускорение a = F / m, м/с².</param>
/// <param name="Twr">Тяговооружённость; null, если g = 0.</param>
public record TimePoint(double Time, double Mass, double Acceleration, double? Twr);

/// <summary>
/// Результаты расчёта. Все величины в СИ.
/// </summary>
public class RocketResult
{
    // Топливо и бак
    public double PropellantDensity { get; set; }   // плотность смеси, кг/м³
    public double TankVolume { get; set; }          // объём бака, м³

    // Массы, кг
    public double PropellantMass { get; set; }
    public double TankMass { get; set; }
    public double EnginesMass { get; set; }
    public double PayloadMass { get; set; }
    public double DryMass { get; set; }
    public double StartMass { get; set; }

    // Габариты, м
    public double Diameter { get; set; }
    public double Length { get; set; }

    // Движение
    public double DeltaV { get; set; }              // м/с
    public double Thrust { get; set; }              // суммарная тяга, Н
    public double MassFlow { get; set; }            // расход топлива, кг/с
    public double BurnTime { get; set; }            // время работы двигателя, с
    public double AccelerationStart { get; set; }   // м/с²
    public double AccelerationEnd { get; set; }     // м/с²
    public double? TwrStart { get; set; }           // null, если g = 0
    public double? TwrEnd { get; set; }             // null, если g = 0

    /// <summary>Предупреждения (расчёт выполнен, но есть замечание).</summary>
    public List<string> Warnings { get; set; } = new();

    /// <summary>Точки для графиков массы, ускорения и TWR.</summary>
    public List<TimePoint> Timeline { get; set; } = new();
}
