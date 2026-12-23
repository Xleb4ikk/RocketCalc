namespace RocketCalc.Core.Models;

/// <summary>
/// Условия поиска двигателей в справочнике.
/// Условие, которое не задано (null), не проверяется. Все условия действуют вместе («и»).
/// Границы диапазонов входят в результат: «тяга от 100 до 500» пропускает и 100, и 500.
/// Величины в СИ, как и в <see cref="Engine"/>: тяга в ньютонах, масса в килограммах, длина в метрах.
/// </summary>
public record EngineFilter
{
    /// <summary>Часть названия двигателя; регистр не важен.</summary>
    public string? NameContains { get; init; }

    /// <summary>Номер топливной пары; null — любая.</summary>
    public int? PropellantId { get; init; }

    public double? MinThrust { get; init; }
    public double? MaxThrust { get; init; }

    public double? MinIsp { get; init; }
    public double? MaxIsp { get; init; }

    public double? MinMixtureRatio { get; init; }
    public double? MaxMixtureRatio { get; init; }

    public double? MinMassFlow { get; init; }
    public double? MaxMassFlow { get; init; }

    public double? MinMass { get; init; }
    public double? MaxMass { get; init; }

    public double? MinLength { get; init; }
    public double? MaxLength { get; init; }

    /// <summary>Подходит ли двигатель под все заданные условия.</summary>
    public bool Matches(Engine engine)
    {
        return MatchesName(engine)
            && (PropellantId == null || engine.PropellantId == PropellantId)
            && IsInRange(engine.Thrust, MinThrust, MaxThrust)
            && IsInRange(engine.Isp, MinIsp, MaxIsp)
            && IsInRange(engine.MixtureRatio, MinMixtureRatio, MaxMixtureRatio)
            && IsInRange(engine.MassFlow, MinMassFlow, MaxMassFlow)
            && IsInRange(engine.Mass, MinMass, MaxMass)
            && IsInRange(engine.Length, MinLength, MaxLength);
    }

    /// <summary>Оставляет из списка только подходящие двигатели. Порядок сохраняется.</summary>
    public List<Engine> Apply(IEnumerable<Engine> engines)
    {
        return engines.Where(Matches).ToList();
    }

    private bool MatchesName(Engine engine)
    {
        string text = NameContains?.Trim() ?? "";
        return text == "" || engine.Name.Contains(text, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Значение лежит между min и max. Если граница не задана (null), она не проверяется.</summary>
    private static bool IsInRange(double value, double? min, double? max)
    {
        if (min != null && value < min)
            return false;

        if (max != null && value > max)
            return false;

        return true;
    }
}
