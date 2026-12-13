using RocketCalc.Core.Models;

namespace RocketCalc.Core;

/// <summary>
/// Расчётное ядро. Интерфейс не знает ни про окна, ни про базу данных.
/// </summary>
public interface IRocketCalculator
{
    /// <summary>Проверяет исходные данные. Возвращает список ошибок; пустой список — данные верны.</summary>
    List<string> Validate(RocketInput input);

    /// <summary>
    /// Считает характеристики ракеты.
    /// Если данные не прошли проверку, бросает ArgumentException.
    /// </summary>
    RocketResult Calculate(RocketInput input);
}
