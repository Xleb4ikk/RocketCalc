using System.Drawing;
using System.Windows.Forms;

namespace RocketCalc.App.Reference;

/// <summary>
/// Заготовка окна для ввода одной записи справочника: таблица полей, красная надпись с ошибками
/// и кнопки «Сохранить» и «Отмена». Конкретные окна (двигатель, топливная пара) наследуются от неё,
/// добавляют свои поля методом <see cref="AddField"/> и читают их в <see cref="ReadFields"/>.
/// </summary>
public abstract class EditDialogBase : Form
{
    private readonly TableLayoutPanel _fieldsTable = UiHelper.CreateFieldsTable();
    private readonly Label _errorLabel = new();

    protected EditDialogBase(string title)
    {
        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;

        // Окно подгоняется под содержимое, но не уже и не ниже этого размера
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        MinimumSize = new Size(480, 400);

        BuildLayout();
    }

    /// <summary>Добавляет в окно поле ввода с подписью.</summary>
    protected void AddField(string caption, Control control)
    {
        UiHelper.AddRow(_fieldsTable, caption, control);
    }

    /// <summary>
    /// Читает и проверяет поля. Возвращает список ошибок.
    /// Если ошибок нет, наследник должен сохранить введённую запись в своё свойство Result.
    /// </summary>
    protected abstract List<string> ReadFields();

    private void OnSaveClick(object? sender, EventArgs e)
    {
        List<string> errors = ReadFields();

        if (errors.Count == 0)
            DialogResult = DialogResult.OK;     // окно закрывается
        else
            _errorLabel.Text = string.Join(Environment.NewLine, errors);
    }

    private void BuildLayout()
    {
        var saveButton = UiHelper.CreateButton("Сохранить", OnSaveClick);
        var cancelButton = new Button { Text = "Отмена", AutoSize = true, DialogResult = DialogResult.Cancel };

        var buttonsPanel = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.Right };
        buttonsPanel.Controls.Add(saveButton);
        buttonsPanel.Controls.Add(cancelButton);

        // Enter — «Сохранить», Esc — «Отмена»
        AcceptButton = saveButton;
        CancelButton = cancelButton;

        _errorLabel.AutoSize = true;
        _errorLabel.ForeColor = Color.Red;
        _errorLabel.MinimumSize = new Size(0, 80);      // место под ошибки, чтобы окно не прыгало
        _errorLabel.Anchor = AnchorStyles.Left;

        // Сверху вниз: поля, ошибки, кнопки
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 1,
            Padding = new Padding(10)
        };
        root.Controls.Add(_fieldsTable);
        root.Controls.Add(_errorLabel);
        root.Controls.Add(buttonsPanel);

        Controls.Add(root);
    }
}
