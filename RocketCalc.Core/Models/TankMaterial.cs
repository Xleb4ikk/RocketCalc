namespace RocketCalc.Core.Models;

/// <summary>
/// Материал бака.
/// </summary>
/// <param name="Id">Номер в базе данных.</param>
/// <param name="Name">Название материала.</param>
/// <param name="Density">Плотность, кг/м³.</param>
public record TankMaterial(int Id, string Name, double Density);
