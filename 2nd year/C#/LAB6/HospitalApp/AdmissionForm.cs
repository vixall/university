using BusinessObjects;
using ServiceLayer;

namespace HospitalApp;

 
public class AdmissionForm : Form
{
    private readonly HospitalService _service;
    private readonly TextBox _lastName = new(), _firstName = new(), _middleName = new(), _address = new(), _diagnosis = new();
    private readonly TextBox _exam = new() { Multiline = true };
    private readonly ComboBox _day = Ui.Combo(), _month = Ui.Combo(), _year = Ui.Combo();
    private readonly ComboBox _duty = Ui.Combo(), _department = Ui.Combo(), _doctor = Ui.Combo();

    public AdmissionForm(HospitalService service)
    {
        _service = service;
        Text = "Госпитализация пациента";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        var y = 12;
        Ui.Field(this, "Фамилия", _lastName, ref y);
        Ui.Field(this, "Имя", _firstName, ref y);
        Ui.Field(this, "Отчество", _middleName, ref y);
        Ui.Field(this, "Дата рождения", BuildBirthPanel(), ref y);
        Ui.Field(this, "Адрес", _address, ref y);
        Ui.Field(this, "Дежурный врач", _duty, ref y);
        Ui.Field(this, "Результаты осмотра", _exam, ref y, 90);
        Ui.Field(this, "Диагноз при поступлении", _diagnosis, ref y);
        Ui.Field(this, "Направить в отделение", _department, ref y);
        Ui.Field(this, "Лечащий врач", _doctor, ref y);

        var ok = new Button { Text = "Госпитализировать", Left = 410, Top = y + 4, Width = 180, Height = 34 };
        var cancel = new Button { Text = "Отмена", Left = 600, Top = y + 4, Width = 80, Height = 34, DialogResult = DialogResult.Cancel };
        ok.Click += OnOk;
        Controls.Add(ok);
        Controls.Add(cancel);
        CancelButton = cancel;
        ClientSize = new Size(690, y + 56);

        foreach (var d in _service.GetDutyDoctors()) _duty.Items.Add(new ComboItem<Guid>(d.FullName, d.Id));
        foreach (var d in _service.GetDepartments()) _department.Items.Add(new ComboItem<Guid>(d.Name, d.Id));
        _department.SelectedIndexChanged += (_, _) => LoadDoctors();
        if (_duty.Items.Count > 0) _duty.SelectedIndex = 0;
        if (_department.Items.Count > 0) _department.SelectedIndex = 0;
    }

     
    private Control BuildBirthPanel()
    {
        for (var d = 1; d <= 31; d++) _day.Items.Add(d);
        var months = new[] { "января", "февраля", "марта", "апреля", "мая", "июня", "июля", "августа", "сентября", "октября", "ноября", "декабря" };
        for (var m = 0; m < 12; m++) _month.Items.Add(new ComboItem<int>(months[m], m + 1));
        for (var year = DateTime.Today.Year; year >= 1900; year--) _year.Items.Add(year);
        _day.SelectedIndex = 0;
        _month.SelectedIndex = 0;
        _year.SelectedIndex = DateTime.Today.Year -1990;

        _day.SetBounds(0, 0, 70, 24);
        _month.SetBounds(80, 0, 170, 24);
        _year.SetBounds(260, 0, 100, 24);
        foreach (var combo in new[] { _day, _month, _year }) combo.DropDownHeight = 200;
        var panel = new Panel();
        panel.Controls.AddRange(new Control[] { _day, _month, _year });
        return panel;
    }

    private DateTime GetBirthDate()
    {
        var day = (int)_day.SelectedItem;
        var month = Ui.Selected<int>(_month, "месяц рождения");
        var year = (int)_year.SelectedItem;
        if (day > DateTime.DaysInMonth(year, month))
            throw new ValidationException("Такой даты рождения не существует. Проверьте день и месяц.");
        return new DateTime(year, month, day);
    }

    private void LoadDoctors()
    {
        _doctor.Items.Clear();
        if (_department.SelectedItem is not ComboItem<Guid> dep) return;
        foreach (var d in _service.GetDoctors(dep.Value)) _doctor.Items.Add(new ComboItem<Guid>(d.FullName, d.Id));
        if (_doctor.Items.Count > 0) _doctor.SelectedIndex = 0;
    }

    private void OnOk(object sender, EventArgs e)
    {
        try
        {
            var patient = new Patient
            {
                LastName = _lastName.Text.Trim(),
                FirstName = _firstName.Text.Trim(),
                MiddleName = _middleName.Text.Trim(),
                BirthDate = GetBirthDate(),
                Address = _address.Text.Trim()
            };
            _service.Admit(patient, Ui.Selected<Guid>(_duty, "дежурный врач"), _exam.Text.Trim(),
                _diagnosis.Text.Trim(), Ui.Selected<Guid>(_department, "отделение"), Ui.Selected<Guid>(_doctor, "лечащий врач"));
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            Ui.Error(this, ex);
        }
    }
}