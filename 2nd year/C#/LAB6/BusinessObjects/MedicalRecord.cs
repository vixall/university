using System.Text;
using System.Xml.Serialization;

namespace BusinessObjects;

public class MedicalRecord : BusinessObject
{
    public Guid PatientId { get; set; }
    public Guid DutyDoctorId { get; set; }
    public Guid DepartmentId { get; set; }
    public Guid DoctorId { get; set; }
    public DateTime AdmissionDate { get; set; } = DateTime.Now;
    public DateTime? DischargeDate { get; set; }
    public string Exam { get; set; } = "";
    public string Diagnosis { get; set; } = "";
    public List<Prescription> Treatment { get; set; } = new();
    public List<string> Journal { get; set; } = new();

    [XmlIgnore] public bool IsDischarged => DischargeDate != null;

    protected override void Collect(ICollection<BusinessRule> rules)
    {
        Require(rules, PatientId != Guid.Empty, nameof(PatientId), "ЭМК должна быть связана с пациентом.");
        Require(rules, !string.IsNullOrWhiteSpace(Exam), nameof(Exam), "Заполните результаты первичного осмотра.");
        Require(rules, !string.IsNullOrWhiteSpace(Diagnosis), nameof(Diagnosis), "Укажите диагноз при поступлении.");
        Require(rules, DepartmentId != Guid.Empty && DoctorId != Guid.Empty, nameof(DepartmentId),
                "Укажите отделение и лечащего врача.");

        // Вложенные ошибки сохраняют контекст: "Treatment[2].Dosage — ..."
        for (var i = 0; i < Treatment.Count; i++)
        {
            var prefix = $"{nameof(Treatment)}[{i + 1}]";
            foreach (var rule in Treatment[i].ValidateRules())
                rules.Add(new BusinessRule($"{prefix}.{rule.Property}", rule.Error));
        }
    }

    public void AddPrescription(Prescription p)
    {
        EnsureOpen();
        p.EnsureValid();
        Treatment.Add(p);
        Log($"Назначено: {p.KindTitle} — {p.Description}");
    }

    public void Complete(Guid prescriptionId, Staff performer)
    {
        EnsureOpen();
        var p = Treatment.FirstOrDefault(x => x.Id == prescriptionId)
                ?? throw new ValidationException("Назначение не найдено.");
        p.MarkDone(performer);
        Log($"Выполнено: {p.KindTitle} — {p.Description} ({performer.FullName})");
    }

    public void Discharge()
    {
        EnsureOpen();
        DischargeDate = DateTime.Now;
        Log("Пациент выписан");
    }

    public void Log(string text) => Journal.Add($"{DateTime.Now:dd.MM.yyyy HH:mm} — {text}");

    private void EnsureOpen()
    {
        if (IsDischarged) throw new ValidationException("Пациент выписан, ЭМК закрыта для изменений.");
    }
}


public static class DischargeSummary
{
    public static string Build(Patient patient, MedicalRecord record, string department, string doctor)
    {
        var sb = new StringBuilder();
        sb.AppendLine("ВЫПИСНОЙ ЭПИКРИЗ");
        sb.AppendLine(new string('=', 50));
        sb.AppendLine($"Пациент: {patient.FullName}");
        sb.AppendLine($"Дата рождения: {patient.BirthDate:dd.MM.yyyy}");
        sb.AppendLine($"Адрес: {patient.Address}");
        sb.AppendLine($"Период пребывания: {record.AdmissionDate:dd.MM.yyyy} — {record.DischargeDate:dd.MM.yyyy}");
        sb.AppendLine($"Отделение: {department}, лечащий врач: {doctor}");
        sb.AppendLine($"Диагноз при поступлении: {record.Diagnosis}");
        sb.AppendLine();
        sb.AppendLine("Выполненные назначения:");
        var done = record.Treatment.Where(p => p.Done).ToList();
        if (done.Count == 0) sb.AppendLine("  (нет)");
        for (var i = 0; i < done.Count; i++)
            sb.AppendLine($"  {i + 1}. {done[i].KindTitle}: {done[i].Description} — {done[i].PerformedBy}, {done[i].PerformedAt:dd.MM.yyyy HH:mm}");
        return sb.ToString();
    }
}