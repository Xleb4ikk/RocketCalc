namespace RocketCalc.Core;

/// <summary>
/// Отдельные формулы из задания. Каждая формула — один маленький метод,
/// поэтому их легко проверять по отдельности.
/// Все величины в СИ: метры, килограммы, секунды, ньютоны.
/// </summary>
public static class RocketFormulas
{
    /// <summary>Стандартное ускорение свободного падения g₀, м/с² (для связи Isp и скорости истечения).</summary>
    public const double StandardGravity = 9.80665;

    /// <summary>Плотность смеси: ρ = (1 + r) / (1/ρг + r/ρок), где r — это O/F.</summary>
    public static double MixtureDensity(double fuelDensity, double oxidizerDensity, double ratio)
    {
        return (1 + ratio) / (1 / fuelDensity + ratio / oxidizerDensity);
    }

    /// <summary>
    /// Объём бака: цилиндр длиной L и два полусферических днища (вместе они дают шар радиуса R).
    /// </summary>
    public static double TankVolume(double diameter, double cylinderLength)
    {
        double radius = diameter / 2;
        double cylinder = Math.PI * radius * radius * cylinderLength;
        double ball = 4.0 / 3.0 * Math.PI * Math.Pow(radius, 3);
        return cylinder + ball;
    }

    /// <summary>Площадь поверхности бака: боковая стенка цилиндра + сфера из двух днищ.</summary>
    public static double TankSurface(double diameter, double cylinderLength)
    {
        double radius = diameter / 2;
        double side = 2 * Math.PI * radius * cylinderLength;
        double ball = 4 * Math.PI * radius * radius;
        return side + ball;
    }

    /// <summary>Масса топлива: m = V · ρ · k, где k — коэффициент заполнения.</summary>
    public static double PropellantMass(double volume, double density, double fillFactor)
    {
        return volume * density * fillFactor;
    }

    /// <summary>Масса бака: m = S · δ · ρмат.</summary>
    public static double TankMass(double surface, double thickness, double materialDensity)
    {
        return surface * thickness * materialDensity;
    }

    /// <summary>Формула Циолковского: Δv = Isp · g₀ · ln(m₀ / mк).</summary>
    public static double DeltaV(double isp, double startMass, double endMass)
    {
        return isp * StandardGravity * Math.Log(startMass / endMass);
    }

    /// <summary>Массовый расход топлива: ṁ = F / (Isp · g₀).</summary>
    public static double MassFlow(double thrust, double isp)
    {
        return thrust / (isp * StandardGravity);
    }

    /// <summary>Ускорение от тяги: a = F / m.</summary>
    public static double Acceleration(double thrust, double mass)
    {
        return thrust / mass;
    }

    /// <summary>Тяговооружённость: TWR = F / (m · g).</summary>
    public static double Twr(double thrust, double mass, double gravity)
    {
        return thrust / (mass * gravity);
    }
}
