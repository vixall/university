using System.Xml.Serialization;

namespace BusinessObjects;

public enum Role { Doctor, Nurse }

public enum PrescriptionKind { Injection, Tablet, Diagnostic, Preventive }

public class Patient : BusinessObject
{
    public string LastName { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string MiddleName { get; set; } = "";
    public DateTime BirthDate { get; set; } = new DateTime(1990, 1, 1);
    public string Address { get; set; } = "";

    [XmlIgnore] public string FullName => $"{LastName} {FirstName} {MiddleName}".Trim();

    protected override void Collect(ICollection<BusinessRule> rules)
    {
        Require(rules, !string.IsNullOrWhiteSpace(LastName), nameof(LastName), "Укажите фамилию.");
        Require(rules, !string.IsNullOrWhiteSpace(FirstName), nameof(FirstName), "Укажите имя.");
        Require(rules, !string.IsNullOrWhiteSpace(MiddleName), nameof(MiddleName), "Укажите отчество.");
        Require(rules, BirthDate <= DateTime.Today, nameof(BirthDate), "Дата рождения не может быть в будущем.");
        Require(rules, !string.IsNullOrWhiteSpace(Address), nameof(Address), "Укажите адрес.");
    }
}

public class Department : BusinessObject
{
    public string Name { get; set; } = "";

    protected override void Collect(ICollection<BusinessRule> rules) =>
        Require(rules, !string.IsNullOrWhiteSpace(Name), nameof(Name), "Укажите название отделения.");
}

public class Staff : BusinessObject
{
    public string LastName { get; set; } = "";
    public string FirstName { get; set; } = "";
    public Role Role { get; set; }

    public bool IsDuty { get; set; }
    public Guid? DepartmentId { get; set; }

    [XmlIgnore] public string FullName => $"{LastName} {FirstName}".Trim();
    [XmlIgnore] public string Title => Role == Role.Nurse ? "медсестра" : IsDuty ? "дежурный врач" : "врач";

    protected override void Collect(ICollection<BusinessRule> rules)
    {
        Require(rules, !string.IsNullOrWhiteSpace(LastName), nameof(LastName), "Укажите фамилию сотрудника.");
        Require(rules, !string.IsNullOrWhiteSpace(FirstName), nameof(FirstName), "Укажите имя сотрудника.");
        Require(rules, !IsDuty || Role == Role.Doctor, nameof(IsDuty), "Дежурным может быть только врач.");
    }
}

public class Prescription : BusinessObject
{
    public PrescriptionKind Kind { get; set; }
    public string Name { get; set; } = "";
    public int Quantity { get; set; }
    public string Dosage { get; set; } = "";
    public int Days { get; set; }

    public bool Done { get; set; }
    public DateTime? PerformedAt { get; set; }
    public string PerformedBy { get; set; } = "";

    [XmlIgnore] public bool RequiresNurse => Kind is PrescriptionKind.Injection or PrescriptionKind.Tablet;

    [XmlIgnore]
    public string KindTitle => Kind switch
    {
        PrescriptionKind.Injection => "Медикаментозное (инъекция)",
        PrescriptionKind.Tablet => "Медикаментозное (таблетки)",
        PrescriptionKind.Diagnostic => "Диагностическое",
        _ => "Профилактическое"
    };

    [XmlIgnore]
    public string Description => Kind switch
    {
        PrescriptionKind.Injection => $"{Name}, {Quantity} шт.",
        PrescriptionKind.Tablet => $"{Name}, {Dosage}, {Days} дн.",
        _ => Name
    };

    protected override void Collect(ICollection<BusinessRule> rules)
    {
        Require(rules, !string.IsNullOrWhiteSpace(Name), nameof(Name), "Укажите препарат / название назначения.");
        if (Kind == PrescriptionKind.Injection)
            Require(rules, Quantity > 0, nameof(Quantity), "Для инъекций количество должно быть больше нуля.");
        if (Kind == PrescriptionKind.Tablet)
        {
            Require(rules, !string.IsNullOrWhiteSpace(Dosage), nameof(Dosage), "Для таблеток укажите дозировку.");
            Require(rules, Days > 0, nameof(Days), "Для таблеток количество дней должно быть больше нуля.");
        }
    }

    public void MarkDone(Staff performer)
    {
        if (Done) throw new ValidationException("Назначение уже выполнено.");
        if (RequiresNurse && performer.Role != Role.Nurse)
            throw new ValidationException("Медикаментозные назначения выполняет только медсестра.");
        if (!RequiresNurse && performer.Role != Role.Doctor)
            throw new ValidationException("Диагностические и профилактические назначения выполняет только врач.");

        Done = true;
        PerformedAt = DateTime.Now;
        PerformedBy = performer.FullName;
    }
}