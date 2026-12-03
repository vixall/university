using BusinessObjects;
using ServiceLayer;

namespace HospitalApp;

public class PrescriptionForm : Form
{
    private readonly HospitalService _service;
    private readonly Guid _recordId;
    private readonly ComboBox _kind = Ui.Combo();
    private readonly TextBox _name = new(), _dosage = new();
    private readonly NumericUpDown _quantity = new() { Minimum = 0, Maximum = 1000, Value = 1 };
    private readonly NumericUpDown _days = new() { Minimum = 0, Maximum = 365, Value = 7 };

    public PrescriptionForm(HospitalService service, Guid recordId)
    {
        _service = service;
        _recordId = recordId;
        Text = "Новое назначение";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        var y = 12;
        Ui.Field(this, "Вид назначения", _kind, ref y);
        Ui.Field(this, "Препарат / название", _name, ref y);
        Ui.Field(this, "Количество (инъекции)", _quantity, ref y);
        Ui.Field(this, "Дозировка (таблетки)", _dosage, ref y);
        Ui.Field(this, "Дней приёма (таблетки)", _days, ref y);

        var ok = new Button { Text = "Назначить", Left = 450, Top = y + 4, Width = 110, Height = 34 };
        var cancel = new Button { Text = "Отмена", Left = 570, Top = y + 4, Width = 100, Height = 34, DialogResult = DialogResult.Cancel };
        ok.Click += OnOk;
        Controls.Add(ok);
        Controls.Add(cancel);
        CancelButton = cancel;
        ClientSize = new Size(690, y + 56);

        _kind.Items.Add(new ComboItem<PrescriptionKind>("Инъекция", PrescriptionKind.Injection));
        _kind.Items.Add(new ComboItem<PrescriptionKind>("Таблетки", PrescriptionKind.Tablet));
        _kind.Items.Add(new ComboItem<PrescriptionKind>("Диагностическое (анализ, УЗИ, КТ, ФГС…)", PrescriptionKind.Diagnostic));
        _kind.Items.Add(new ComboItem<PrescriptionKind>("Профилактическое (массаж, ЛФК…)", PrescriptionKind.Preventive));
        _kind.SelectedIndexChanged += (_, _) =>
        {
            var kind = Ui.Selected<PrescriptionKind>(_kind, "вид назначения");
            _quantity.Enabled = kind == PrescriptionKind.Injection;
            _dosage.Enabled = _days.Enabled = kind == PrescriptionKind.Tablet;
        };
        _kind.SelectedIndex = 0;
    }

    private void OnOk(object sender, EventArgs e)
    {
        try
        {
            var kind = Ui.Selected<PrescriptionKind>(_kind, "вид назначения");
            var prescription = new Prescription
            {
                Kind = kind,
                Name = _name.Text.Trim(),
                Quantity = kind == PrescriptionKind.Injection ? (int)_quantity.Value : 0,
                Dosage = kind == PrescriptionKind.Tablet ? _dosage.Text.Trim() : "",
                Days = kind == PrescriptionKind.Tablet ? (int)_days.Value : 0
            };
            _service.AddPrescription(_recordId, prescription);
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            Ui.Error(this, ex);
        }
    }
}