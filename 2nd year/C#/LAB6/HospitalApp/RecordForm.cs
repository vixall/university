using BusinessObjects;
using ServiceLayer;

namespace HospitalApp;

 
public class RecordForm : Form
{
    private readonly HospitalService _service;
    private readonly Guid _recordId;
    private readonly Label _info = new() { AutoSize = true, Dock = DockStyle.Fill, Padding = new Padding(8), MaximumSize = new Size(1060, 0) };
    private readonly DataGridView _grid = Ui.Grid();
    private readonly ListBox _journal = new() { Dock = DockStyle.Fill, HorizontalScrollbar = true };
    private readonly ComboBox _performer = Ui.Combo();
    private readonly FlowLayoutPanel _toolbar = new() { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(6) };

    public RecordForm(HospitalService service, Guid recordId)
    {
        _service = service;
        _recordId = recordId;
        Width = 1100;
        Height = 760;
        StartPosition = FormStartPosition.CenterParent;

        Ui.Columns(_grid, "Тип", "Назначение", "Статус", "Исполнитель", "Выполнено");
        _performer.Width = 340;
        _performer.DropDownWidth = 420;
        _toolbar.Controls.Add(Ui.Button("Добавить назначение", (_, _) => AddPrescription()));
        _toolbar.Controls.Add(new Label { Text = "Исполнитель:", AutoSize = true, Margin = new Padding(12, 8, 0, 0) });
        _toolbar.Controls.Add(_performer);
        _toolbar.Controls.Add(Ui.Button("Выполнить", (_, _) => Complete()));
        _toolbar.Controls.Add(Ui.Button("Выписать пациента", (_, _) => Discharge()));
        _toolbar.Controls.Add(Ui.Button("Эпикриз", (_, _) => ShowSummary(null)));

        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        table.Controls.Add(_info, 0, 0);
        table.Controls.Add(_toolbar, 0, 1);
        table.Controls.Add(_grid, 0, 2);
        table.Controls.Add(_journal, 0, 3);
        Controls.Add(table);

        var record = _service.GetRecord(recordId);
        foreach (var s in _service.GetDepartmentStaff(record.DepartmentId))
            _performer.Items.Add(new ComboItem<Guid>($"{s.FullName} ({s.Title})", s.Id));
        if (_performer.Items.Count > 0) _performer.SelectedIndex = 0;
        Resize += (_, _) => _info.MaximumSize = new Size(ClientSize.Width - 20, 0);
        Load += (_, _) => RefreshRecord();
    }

    private void RefreshRecord()
    {
        var r = _service.GetRecord(_recordId);
        var p = _service.GetPatient(r.PatientId);
        Text = $"ЭМК — {p.FullName}";
        _info.Text =
            $"Пациент: {p.FullName}, {p.BirthDate:dd.MM.yyyy}, {p.Address}\n" +
            $"Отделение: {_service.DepartmentName(r.DepartmentId)}    Лечащий врач: {_service.StaffName(r.DoctorId)}    " +
            $"Дежурный врач: {_service.StaffName(r.DutyDoctorId)}\n" +
            $"Поступил: {r.AdmissionDate:dd.MM.yyyy HH:mm}    Статус: {(r.IsDischarged ? "выписан" : "на лечении")}\n" +
            $"Диагноз при поступлении: {r.Diagnosis}\nПервичный осмотр: {r.Exam}";

        _grid.Rows.Clear();
        foreach (var x in r.Treatment)
            Ui.Row(_grid, x, x.KindTitle, x.Description, x.Done ? "Выполнено" : "Назначено",
                x.Done ? x.PerformedBy : "—", x.PerformedAt?.ToString("dd.MM.yyyy HH:mm") ?? "—");

        _journal.Items.Clear();
        foreach (var line in r.Journal) _journal.Items.Add(line);
        _toolbar.Enabled = true;
        foreach (Control c in _toolbar.Controls) c.Enabled = !r.IsDischarged || c is Button { Text: "Эпикриз" };
    }

    private void AddPrescription()
    {
        using var form = new PrescriptionForm(_service, _recordId);
        if (form.ShowDialog(this) == DialogResult.OK) RefreshRecord();
    }

    private void Complete()
    {
        try
        {
            if (_grid.CurrentRow?.Tag is not Prescription p) throw new ValidationException("Выберите назначение в списке.");
            _service.Complete(_recordId, p.Id, Ui.Selected<Guid>(_performer, "исполнитель"));
            RefreshRecord();
        }
        catch (Exception ex)
        {
            Ui.Error(this, ex);
        }
    }

    private void Discharge()
    {
        if (MessageBox.Show(this, "Выписать пациента? ЭМК будет закрыта для изменений.", "Выписка",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try
        {
            var summary = _service.Discharge(_recordId);
            RefreshRecord();
            ShowSummary(summary);
        }
        catch (Exception ex)
        {
            Ui.Error(this, ex);
        }
    }

    private void ShowSummary(string text)
    {
        try
        {
            text ??= _service.GetSummary(_recordId);
            using var form = new Form { Text = "Выписной эпикриз", Width = 700, Height = 500, StartPosition = FormStartPosition.CenterParent };
            var box = new TextBox { Multiline = true, ReadOnly = true, Dock = DockStyle.Fill, Font = new Font("Consolas", 10), Text = text };
            var save = new Button { Text = "Сохранить в файл…", Dock = DockStyle.Bottom, Height = 32 };
            save.Click += (_, _) =>
            {
                using var dialog = new SaveFileDialog { Filter = "Текстовый файл (*.txt)|*.txt", FileName = "epikriz.txt" };
                if (dialog.ShowDialog(form) == DialogResult.OK) File.WriteAllText(dialog.FileName, text);
            };
            form.Controls.Add(box);
            form.Controls.Add(save);
            box.Select(0, 0);
            form.ShowDialog(this);
        }
        catch (Exception ex)
        {
            Ui.Error(this, ex);
        }
    }
}