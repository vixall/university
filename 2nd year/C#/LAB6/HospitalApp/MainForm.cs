using BusinessObjects;
using ServiceLayer;

namespace HospitalApp;

 
public class MainForm : Form
{
    private readonly HospitalService _service;
    private readonly DataGridView _grid = Ui.Grid();

    public MainForm(HospitalService service)
    {
        _service = service;
        Text = "Больница";
        Width = 1150;
        Height = 560;
        StartPosition = FormStartPosition.CenterScreen;

        Ui.Columns(_grid, "Пациент", "Дата рождения", "Отделение", "Лечащий врач", "Поступил", "Статус");
        _grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) OpenRecord(); };

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(6) };
        toolbar.Controls.Add(Ui.Button("Госпитализировать пациента", (_, _) => Admit()));
        toolbar.Controls.Add(Ui.Button("Открыть ЭМК", (_, _) => OpenRecord()));

        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        table.Controls.Add(toolbar, 0, 0);
        table.Controls.Add(_grid, 0, 1);
        Controls.Add(table);

        Load += (_, _) => RefreshList();
    }

    private void RefreshList()
    {
        _grid.Rows.Clear();
        foreach (var r in _service.GetRecords())
        {
            var p = _service.GetPatient(r.PatientId);
            Ui.Row(_grid, r, p.FullName, p.BirthDate.ToString("dd.MM.yyyy"),
                _service.DepartmentName(r.DepartmentId), _service.StaffName(r.DoctorId),
                r.AdmissionDate.ToString("dd.MM.yyyy HH:mm"), r.IsDischarged ? "Выписан" : "На лечении");
        }
    }

    private void Admit()
    {
        using var form = new AdmissionForm(_service);
        if (form.ShowDialog(this) == DialogResult.OK) RefreshList();
    }

    private void OpenRecord()
    {
        if (_grid.CurrentRow?.Tag is not MedicalRecord record)
        {
            MessageBox.Show(this, "Выберите пациента в списке.");
            return;
        }
        using var form = new RecordForm(_service, record.Id);
        form.ShowDialog(this);
        RefreshList();
    }
}