namespace HospitalApp;


public record ComboItem<T>(string Text, T Value)
{
    public override string ToString() => Text;
}


internal static class Ui
{
    public static DataGridView Grid() => new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        RowHeadersVisible = false,
        MultiSelect = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells,
        DefaultCellStyle = { WrapMode = DataGridViewTriState.True }
    };

    public static void Columns(DataGridView grid, params string[] headers)
    {
        foreach (var h in headers) grid.Columns.Add(h, h);
    }

    public static void Row(DataGridView grid, object tag, params object[] values) =>
        grid.Rows[grid.Rows.Add(values)].Tag = tag;

    public static ComboBox Combo() => new() { DropDownStyle = ComboBoxStyle.DropDownList };

    public static Button Button(string text, EventHandler click)
    {
        var b = new Button { Text = text, AutoSize = true };
        b.Click += click;
        return b;
    }


    public static T Field<T>(Control parent, string label, T control, ref int y, int height = 26) where T : Control
    {
        parent.Controls.Add(new Label { Text = label, Left = 12, Top = y + 4, Width = 250 });
        control.SetBounds(270, y, 400, height);
        parent.Controls.Add(control);
        y += height + 10;
        return control;
    }


    public static T Selected<T>(ComboBox combo, string field) =>
        combo.SelectedItem is ComboItem<T> item
            ? item.Value
            : throw new BusinessObjects.ValidationException($"Выберите значение: {field}.");

    // Динамический вывод ошибок:
    //  1 ошибка   — просто текст (как раньше);
    //  несколько — нумерованный список в отдельном окне.
    // Список ошибок — это локальная копия внутри исключения,
    // после закрытия окна он умирает вместе с ex.
    public static void Error(IWin32Window owner, Exception ex)
    {
        if (ex is BusinessObjects.ValidationException ve && ve.Errors.Count > 1)
        {
            var text = "Пожалуйста, исправьте следующие ошибки:"
                     + Environment.NewLine + Environment.NewLine
                     + string.Join(Environment.NewLine,
                         ve.Errors.Select((e, i) => $"{i + 1}. {e.Error}"));
            MessageBox.Show(owner, text, "Обнаружены ошибки", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        MessageBox.Show(owner, ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}