using RocketCalc.Core.Models;

namespace RocketCalc.Core;

/// <summary>
/// Доступ к справочным данным. Ядро и интерфейс работают с ними через этот интерфейс,
/// а откуда данные берутся (SQLite, файл, список в памяти) — им знать не нужно.
/// </summary>
public interface IReferenceRepository
{
    List<Propellant> GetPropellants();
    List<Engine> GetEngines();
    List<TankMaterial> GetMaterials();
}
