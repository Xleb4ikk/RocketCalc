using RocketCalc.Core.Models;

namespace RocketCalc.Core;

/// <summary>
/// Доступ к справочным данным. Ядро и интерфейс работают с ними через этот интерфейс,
/// а откуда данные берутся (SQLite, файл, список в памяти) — им знать не нужно.
/// </summary>
public interface IReferenceRepository
{
    // ---------- Чтение ----------

    List<Propellant> GetPropellants();
    List<Engine> GetEngines();
    List<TankMaterial> GetMaterials();

    // ---------- Изменение двигателей, топливных пар и материалов ----------
    // Проверять данные (ReferenceValidator) нужно до вызова этих методов.
    // У нового объекта Id не задан (передают 0): номер ему присваивает хранилище.

    /// <summary>Добавляет двигатель. Возвращает присвоенный ему номер.</summary>
    int AddEngine(Engine engine);

    /// <summary>Заменяет данные двигателя с тем же Id.</summary>
    void UpdateEngine(Engine engine);

    void DeleteEngine(int engineId);

    /// <summary>Добавляет топливную пару. Возвращает присвоенный ей номер.</summary>
    int AddPropellant(Propellant propellant);

    /// <summary>Заменяет данные топливной пары с тем же Id.</summary>
    void UpdatePropellant(Propellant propellant);

    void DeletePropellant(int propellantId);

    /// <summary>Добавляет материал бака. Возвращает присвоенный ему номер.</summary>
    int AddMaterial(TankMaterial material);

    /// <summary>Заменяет данные материала с тем же Id.</summary>
    void UpdateMaterial(TankMaterial material);

    void DeleteMaterial(int materialId);
}
