using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace RocketCalc.App;

/// <summary>
/// Небольшие помощники, чтобы не повторять код создания одинаковых элементов.
/// </summary>
internal static class UiHelper
{
    /// <summary>Таблица из двух колонок «подпись — элемент». Высота подгоняется под содержимое.</summary>
    public static TableLayoutPanel CreateFieldsTable()
    {
        var table = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2 };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        return table;
    }

    /// <summary>Рамка с заголовком. Внутри таблица из двух колонок: подпись и элемент.</summary>
    public static GroupBox CreateGroup(string title, out TableLayoutPanel table)
    {
        // Таблица прижата к верху рамки, её высота определяется содержимым
        table = CreateFieldsTable();

        var group = new GroupBox { Text = title, Dock = DockStyle.Fill };
        group.Controls.Add(table);
        return group;
    }

    /// <summary>Добавляет в таблицу строку «подпись — элемент».</summary>
    public static void AddRow(TableLayoutPanel table, string caption, Control control)
    {
        var label = new Label { Text = caption, AutoSize = true, Anchor = AnchorStyles.Left };

        // Надписи прижимаем к левому краю, остальные элементы растягиваем по ширине колонки
        control.Anchor = control is Label
            ? AnchorStyles.Left
            : AnchorStyles.Left | AnchorStyles.Right;

        int row = table.RowStyles.Count;
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.Controls.Add(label, 0, row);
        table.Controls.Add(control, 1, row);
    }

    /// <summary>Таблица только для чтения с заданными заголовками колонок.</summary>
    public static DataGridView CreateGrid(params string[] columnTitles)
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,   // выделяется вся строка
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };

        foreach (string title in columnTitles)
        {
            grid.Columns.Add(title, title);
        }

        return grid;
    }

    /// <summary>
    /// Снова сортирует таблицу по колонке, по которой она была отсортирована до обновления строк.
    /// (Пока строки добавлялись заново, порядок сбился, хотя стрелка в заголовке осталась.)
    /// </summary>
    public static void RestoreSorting(DataGridView grid, DataGridViewColumn? column, SortOrder order)
    {
        if (column == null || order == SortOrder.None)
            return;

        grid.Sort(column, order == SortOrder.Descending ? ListSortDirection.Descending : ListSortDirection.Ascending);
    }

    /// <summary>Выбирает строку, в Tag которой лежит нужный объект (isWanted возвращает для него true).</summary>
    public static void SelectRowByTag(DataGridView grid, Func<object?, bool> isWanted)
    {
        foreach (DataGridViewRow row in grid.Rows)
        {
            if (isWanted(row.Tag))
            {
                grid.CurrentCell = row.Cells[0];
                return;
            }
        }
    }

    /// <summary>Ряд кнопок «Добавить», «Изменить», «Удалить» для редактирования справочника.</summary>
    public static FlowLayoutPanel CreateEditButtons(EventHandler onAdd, EventHandler onEdit, EventHandler onDelete)
    {
        var panel = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        panel.Controls.Add(CreateButton("Добавить...", onAdd));
        panel.Controls.Add(CreateButton("Изменить...", onEdit));
        panel.Controls.Add(CreateButton("Удалить", onDelete));
        return panel;
    }

    public static Button CreateButton(string text, EventHandler onClick)
    {
        var button = new Button { Text = text, AutoSize = true };
        button.Click += onClick;
        return button;
    }

    /// <summary>Вкладка с одним элементом на всю площадь.</summary>
    public static TabPage CreatePage(string title, Control content)
    {
        content.Dock = DockStyle.Fill;

        var page = new TabPage(title);
        page.Controls.Add(content);
        return page;
    }
}
