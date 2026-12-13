namespace RocketCalc.Core.Models;

/// <summary>
/// Топливная пара: горючее + окислитель (например, керосин RP-1 + жидкий кислород).
/// </summary>
/// <param name="Id">Номер в базе данных.</param>
/// <param name="Name">Название пары.</param>
/// <param name="FuelDensity">Плотность горючего, кг/м³.</param>
/// <param name="OxidizerDensity">Плотность окислителя, кг/м³.</param>
/// <param name="DefaultRatio">Рекомендуемое соотношение окислителя к горючему (O/F).</param>
public record Propellant(
    int Id,
    string Name,
    double FuelDensity,
    double OxidizerDensity,
    double DefaultRatio);
