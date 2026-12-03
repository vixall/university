using BusinessObjects;
using DataLayer;
using Xunit;

namespace lab6.Tests;

public class BusinessTests
{
    private static Patient ValidPatient() => new()
    {
        LastName = "Петров",
        FirstName = "Иван",
        MiddleName = "Сергеевич",
        BirthDate = new DateTime(1990, 5, 20),
        Address = "ул. Ленина, 1"
    };

    private static Staff Nurse() => new() { LastName = "Петрова", FirstName = "Ольга", Role = Role.Nurse };

    private static Staff Doctor() => new() { LastName = "Иванов", FirstName = "Сергей", Role = Role.Doctor };

    private static Prescription Injection() =>
        new() { Kind = PrescriptionKind.Injection, Name = "Анальгин", Quantity = 3 };

    private static MedicalRecord OpenRecord() => new()
    {
        PatientId = Guid.NewGuid(),
        DutyDoctorId = Guid.NewGuid(),
        DepartmentId = Guid.NewGuid(),
        DoctorId = Guid.NewGuid(),
        Exam = "Жалобы на давление",
        Diagnosis = "Гипертония"
    };

    

    [Fact]
    public void ValidPatient_IsValid()
    {
        Assert.True(ValidPatient().IsValid);
    }

    [Fact]
    public void Patient_WithoutMiddleName_IsInvalid()
    {
        var patient = ValidPatient();
        patient.MiddleName = "";

        Assert.False(patient.IsValid);
        Assert.Contains(patient.BrokenRules, r => r.Property == nameof(Patient.MiddleName));
    }

    [Fact]
    public void Injection_WithZeroQuantity_IsInvalid()
    {
        var prescription = Injection();
        prescription.Quantity = 0;

        Assert.False(prescription.IsValid);
    }

    

    [Fact]
    public void Nurse_CanCompleteInjection()
    {
        var prescription = Injection();

        prescription.MarkDone(Nurse());

        Assert.True(prescription.Done);
        Assert.Equal("Петрова Ольга", prescription.PerformedBy);
    }

    [Fact]
    public void Doctor_CannotCompleteInjection()
    {
        var ex = Assert.Throws<ValidationException>(() => Injection().MarkDone(Doctor()));

        Assert.Contains("медсестра", ex.Message);
    }

    [Fact]
    public void Nurse_CannotCompleteDiagnosticPrescription()
    {
        var diagnostic = new Prescription { Kind = PrescriptionKind.Diagnostic, Name = "УЗИ" };

        Assert.Throws<ValidationException>(() => diagnostic.MarkDone(Nurse()));
    }

    

    [Fact]
    public void CompletingPrescription_WritesEntryToJournal()
    {
        var record = OpenRecord();
        var prescription = Injection();
        record.AddPrescription(prescription);

        record.Complete(prescription.Id, Nurse());

        Assert.Contains(record.Journal, line => line.Contains("Выполнено"));
    }

    [Fact]
    public void DischargedRecord_RejectsNewPrescriptions()
    {
        var record = OpenRecord();
        record.Discharge();

        Assert.Throws<ValidationException>(() => record.AddPrescription(Injection()));
    }

    [Fact]
    public void DischargeSummary_ListsOnlyCompletedPrescriptions()
    {
        var record = OpenRecord();
        var done = Injection();
        var notDone = new Prescription { Kind = PrescriptionKind.Diagnostic, Name = "Рентген" };
        record.AddPrescription(done);
        record.AddPrescription(notDone);
        record.Complete(done.Id, Nurse());
        record.Discharge();

        var text = DischargeSummary.Build(ValidPatient(), record, "Кардиологическое", "Иванов Сергей");

        Assert.Contains("Анальгин", text);
        Assert.DoesNotContain("Рентген", text);
    }

   

    [Fact]
    public void XmlDao_SavedPatient_CanBeReadBack()
    {
        var folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        try
        {
            var patient = ValidPatient();
            new XmlDao<Patient>(folder, "patients.xml").Save(patient);

            var loaded = new XmlDao<Patient>(folder, "patients.xml").GetById(patient.Id);

            Assert.NotNull(loaded);
            Assert.Equal("Петров Иван Сергеевич", loaded.FullName);
        }
        finally
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }
}