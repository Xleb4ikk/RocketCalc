using RocketCalc.Core.Models;

namespace RocketCalc.Core;

/// <summary>
/// Проверка данных справочника перед сохранением: что можно записать в базу, а что нет.
/// Все методы возвращают список ошибок (понятных человеку); пустой список — данные верны.
/// </summary>
public static class ReferenceValidator
{
    /// <summary>
    /// Проверяет двигатель, который добавляют или изменяют.
    /// </summary>
    /// <param name="engine">Проверяемый двигатель (у нового Id = 0).</param>
    /// <param name="allEngines">Все двигатели справочника — для проверки, что название не повторяется.</param>
    /// <param name="propellants">Все топливные пары — для проверки, что выбранная пара существует.</param>
    public static List<string> ValidateEngine(
        Engine engine, List<Engine> allEngines, List<Propellant> propellants)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(engine.Name))
            errors.Add("Укажите название двигателя.");
        else if (allEngines.Any(e => e.Id != engine.Id && IsSameName(e.Name, engine.Name)))
            errors.Add($"Двигатель «{engine.Name.Trim()}» уже есть в справочнике.");

        if (!propellants.Any(p => p.Id == engine.PropellantId))
            errors.Add("Выберите топливную пару из списка.");

        if (engine.Thrust <= 0)
            errors.Add("Тяга должна быть больше нуля.");

        if (engine.Isp <= 0)
            errors.Add("Удельный импульс должен быть больше нуля.");

        if (engine.MixtureRatio <= 0)
            errors.Add("Соотношение O/F должно быть больше нуля.");

        if (engine.Mass <= 0)
            errors.Add("Масса двигателя должна быть больше нуля.");

        if (engine.Length <= 0)
            errors.Add("Длина двигателя должна быть больше нуля.");

        return errors;
    }

    /// <summary>
    /// Проверяет топливную пару, которую добавляют или изменяют.
    /// </summary>
    /// <param name="propellant">Проверяемая пара (у новой Id = 0).</param>
    /// <param name="allPropellants">Все топливные пары — для проверки, что название не повторяется.</param>
    public static List<string> ValidatePropellant(Propellant propellant, List<Propellant> allPropellants)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(propellant.Name))
            errors.Add("Укажите название топливной пары.");
        else if (allPropellants.Any(p => p.Id != propellant.Id && IsSameName(p.Name, propellant.Name)))
            errors.Add($"Топливная пара «{propellant.Name.Trim()}» уже есть в справочнике.");

        if (propellant.FuelDensity <= 0)
            errors.Add("Плотность горючего должна быть больше нуля.");

        if (propellant.OxidizerDensity <= 0)
            errors.Add("Плотность окислителя должна быть больше нуля.");

        return errors;
    }

    /// <summary>
    /// Проверяет материал бака, который добавляют или изменяют.
    /// </summary>
    /// <param name="material">Проверяемый материал (у нового Id = 0).</param>
    /// <param name="allMaterials">Все материалы справочника — для проверки, что название не повторяется.</param>
    public static List<string> ValidateMaterial(TankMaterial material, List<TankMaterial> allMaterials)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(material.Name))
            errors.Add("Укажите название материала.");
        else if (allMaterials.Any(m => m.Id != material.Id && IsSameName(m.Name, material.Name)))
            errors.Add($"Материал «{material.Name.Trim()}» уже есть в справочнике.");

        if (material.Density <= 0)
            errors.Add("Плотность материала должна быть больше нуля.");

        return errors;
    }

    /// <summary>
    /// Можно ли удалить топливную пару. Пару, на которой работают двигатели, удалять нельзя:
    /// эти двигатели остались бы без топлива. Возвращает текст причины или null, если удалять можно.
    /// </summary>
    public static string? GetPropellantDeleteError(Propellant propellant, List<Engine> allEngines)
    {
        int engineCount = allEngines.Count(e => e.PropellantId == propellant.Id);
        if (engineCount == 0)
            return null;

        return $"Топливную пару «{propellant.Name}» нельзя удалить: на ней работают двигатели ({engineCount} шт.). " +
               "Сначала удалите эти двигатели или переведите их на другое топливо.";
    }

    /// <summary>Названия считаются одинаковыми без учёта регистра и пробелов по краям.</summary>
    private static bool IsSameName(string first, string second)
    {
        return string.Equals(first.Trim(), second.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
