using RocketCalc.Core.Models;

namespace RocketCalc.Core;

/// <summary>
/// Проектировочный расчёт одноступенчатой ракеты в вакууме.
/// Порядок расчёта повторяет раздел «Порядок расчёта» из задания.
/// </summary>
public class RocketCalculator : IRocketCalculator
{
    // Сколько интервалов по времени берём для графиков (точек будет на одну больше).
    private const int TimelineSteps = 100;

    public List<string> Validate(RocketInput input)
    {
        var errors = new List<string>();

        if (!input.Engine.FitsPropellant(input.Propellant))
            errors.Add(input.Engine.GetMismatchMessage(input.Propellant));

        if (input.Engine.MixtureRatio <= 0)
            errors.Add("Соотношение O/F двигателя должно быть больше нуля.");

        if (input.TankDiameter <= 0)
            errors.Add("Диаметр бака должен быть больше нуля.");

        if (input.TankLength <= 0)
            errors.Add("Длина бака должна быть больше нуля.");

        if (input.WallThickness <= 0)
            errors.Add("Толщина стенки должна быть больше нуля.");
        else if (input.WallThickness >= input.TankDiameter / 2)
            errors.Add("Толщина стенки должна быть меньше радиуса бака. Измените размеры бака.");

        if (input.FillFactor <= 0 || input.FillFactor > 1)
            errors.Add("Коэффициент заполнения должен быть больше 0 и не больше 1.");

        if (input.EngineCount < 1)
            errors.Add("Количество двигателей должно быть не меньше 1.");

        if (input.PayloadMass < 0)
            errors.Add("Масса полезной нагрузки не может быть отрицательной.");

        if (input.Gravity < 0)
            errors.Add("Ускорение свободного падения не может быть отрицательным.");

        return errors;
    }

    public RocketResult Calculate(RocketInput input)
    {
        var errors = Validate(input);
        if (errors.Count > 0)
            throw new ArgumentException("Исходные данные неверны: " + string.Join(" ", errors));

        // 1-3. Топливо: плотность смеси, объём бака, масса топлива
        double density = RocketFormulas.MixtureDensity(
            input.Propellant.FuelDensity, input.Propellant.OxidizerDensity, input.Engine.MixtureRatio);
        double volume = RocketFormulas.TankVolume(input.TankDiameter, input.TankLength);
        double propellantMass = RocketFormulas.PropellantMass(volume, density, input.FillFactor);

        // 3-4. Масса бака, сухая и стартовая масса
        double surface = RocketFormulas.TankSurface(input.TankDiameter, input.TankLength);
        double tankMass = RocketFormulas.TankMass(surface, input.WallThickness, input.Material.Density);
        double enginesMass = input.Engine.Mass * input.EngineCount;
        double dryMass = tankMass + enginesMass + input.PayloadMass;
        double startMass = dryMass + propellantMass;

        // 6-7. Δv, суммарная тяга, расход топлива, время работы
        double deltaV = RocketFormulas.DeltaV(input.Engine.Isp, startMass, dryMass);
        double thrust = input.Engine.Thrust * input.EngineCount;
        double massFlow = input.Engine.MassFlow * input.EngineCount;
        double burnTime = propellantMass / massFlow;

        var result = new RocketResult
        {
            PropellantDensity = density,
            TankVolume = volume,
            PropellantMass = propellantMass,
            TankMass = tankMass,
            EnginesMass = enginesMass,
            PayloadMass = input.PayloadMass,
            DryMass = dryMass,
            StartMass = startMass,
            DeltaV = deltaV,
            Thrust = thrust,
            MassFlow = massFlow,
            BurnTime = burnTime,

            // 9. Габариты: диаметр ракеты = диаметру бака,
            // длина = цилиндр + два днища (в сумме ещё один диаметр) + двигатель
            Diameter = input.TankDiameter,
            Length = input.TankLength + input.TankDiameter + input.Engine.Length,

            AccelerationStart = RocketFormulas.Acceleration(thrust, startMass),
            AccelerationEnd = RocketFormulas.Acceleration(thrust, dryMass),
        };

        // 8. TWR в начале и в конце. При g = 0 он не имеет смысла — остаётся только ускорение.
        bool hasGravity = input.Gravity > 0;
        if (hasGravity)
        {
            result.TwrStart = RocketFormulas.Twr(thrust, startMass, input.Gravity);
            result.TwrEnd = RocketFormulas.Twr(thrust, dryMass, input.Gravity);

            // Если g > 0, считаем, что запуск идёт с поверхности планеты
            if (result.TwrStart <= 1)
                result.Warnings.Add("Ракета не сможет взлететь: TWR в начале не больше 1.");
        }

        result.Timeline = BuildTimeline(thrust, startMass, massFlow, burnTime, input.Gravity);
        return result;
    }

    /// <summary>
    /// Точки для графиков. Масса падает линейно: m(t) = m₀ − ṁ·t,
    /// ускорение и TWR считаются по текущей массе.
    /// </summary>
    private static List<TimePoint> BuildTimeline(
        double thrust, double startMass, double massFlow, double burnTime, double gravity)
    {
        var points = new List<TimePoint>();

        for (int i = 0; i <= TimelineSteps; i++)
        {
            double time = burnTime * i / TimelineSteps;
            double mass = startMass - massFlow * time;
            double acceleration = RocketFormulas.Acceleration(thrust, mass);
            double? twr = gravity > 0 ? RocketFormulas.Twr(thrust, mass, gravity) : null;

            points.Add(new TimePoint(time, mass, acceleration, twr));
        }

        return points;
    }
}
