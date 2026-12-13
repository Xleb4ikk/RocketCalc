namespace RocketCalc.Core.Models;

/// <summary>
/// Ракетный двигатель из справочника. Все величины в СИ.
/// </summary>
/// <param name="Id">Номер в базе данных.</param>
/// <param name="Name">Название двигателя.</param>
/// <param name="PropellantId">Номер топливной пары, на которой работает двигатель.</param>
/// <param name="Thrust">Тяга в вакууме, Н.</param>
/// <param name="Isp">Удельный импульс в вакууме, с.</param>
/// <param name="Mass">Масса двигателя, кг.</param>
/// <param name="Length">Длина двигателя, м.</param>
public record Engine(
    int Id,
    string Name,
    int PropellantId,
    double Thrust,
    double Isp,
    double Mass,
    double Length)
{
    /// <summary>Двигатель подходит к топливу, если рассчитан на эту топливную пару.</summary>
    public bool FitsPropellant(Propellant propellant)
    {
        return PropellantId == propellant.Id;
    }

    /// <summary>Текст ошибки для случая, когда двигатель не подходит к топливу.</summary>
    public string GetMismatchMessage(Propellant propellant)
    {
        return $"Двигатель «{Name}» не подходит к топливу «{propellant.Name}». " +
               "Выберите другой двигатель или другое топливо.";
    }
}
