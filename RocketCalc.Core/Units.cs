namespace RocketCalc.Core;

/// <summary>
/// Перевод единиц между тем, что видит пользователь, и тем, что хранится в программе (СИ).
/// В справочнике тяга показывается и вводится в килоньютонах, а хранится в ньютонах.
/// </summary>
public static class Units
{
    private const double NewtonsPerKilonewton = 1000;

    public static double KilonewtonsToNewtons(double kilonewtons)
    {
        return kilonewtons * NewtonsPerKilonewton;
    }

    public static double NewtonsToKilonewtons(double newtons)
    {
        return newtons / NewtonsPerKilonewton;
    }
}
