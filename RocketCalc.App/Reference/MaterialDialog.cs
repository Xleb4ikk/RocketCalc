using System.Windows.Forms;
using RocketCalc.Core;
using RocketCalc.Core.Models;

namespace RocketCalc.App.Reference;

/// <summary>
/// Окно добавления или изменения материала бака.
/// </summary>
public class MaterialDialog : EditDialogBase
{
    private readonly TextBox _nameBox = new();
    private readonly TextBox _densityBox = new();

    private readonly int _materialId;
    private readonly List<TankMaterial> _existingMaterials;

    /// <summary>Введённый материал. Заполняется, когда окно закрыто кнопкой «Сохранить».</summary>
    public TankMaterial? Result { get; private set; }

    /// <param name="existingMaterials">Материалы, которые уже есть в справочнике (чтобы названия не повторялись).</param>
    /// <param name="materialToEdit">Изменяемый материал; null — добавляется новый.</param>
    public MaterialDialog(List<TankMaterial> existingMaterials, TankMaterial? materialToEdit = null)
        : base(materialToEdit == null ? "Новый материал" : "Изменение материала")
    {
        _existingMaterials = existingMaterials;
        _materialId = materialToEdit?.Id ?? 0;      // 0 — у нового материала номера ещё нет

        AddField("Название материала", _nameBox);
        AddField("Плотность, кг/м³", _densityBox);

        if (materialToEdit != null)
            ShowMaterial(materialToEdit);
    }

    private void ShowMaterial(TankMaterial material)
    {
        _nameBox.Text = material.Name;
        _densityBox.Text = NumberFields.Format(material.Density);
    }

    protected override List<string> ReadFields()
    {
        var errors = new List<string>();

        double density = NumberFields.ReadNumber(_densityBox, "Плотность", errors);

        if (errors.Count > 0)
            return errors;

        var material = new TankMaterial(_materialId, _nameBox.Text.Trim(), density);

        // Остальные проверки (название, положительная плотность) делает ядро
        errors.AddRange(ReferenceValidator.ValidateMaterial(material, _existingMaterials));

        if (errors.Count == 0)
            Result = material;

        return errors;
    }
}
