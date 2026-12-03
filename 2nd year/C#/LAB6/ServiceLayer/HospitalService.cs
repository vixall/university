using BusinessObjects;
using DataLayer;

namespace ServiceLayer;

public class HospitalService
{
    private readonly IDao<Patient> _patients; // IDao - интерфейс data access obj, который нуден для манипуляции данными вне зависимости какой инструмент для манипуляции мы используем
    private readonly IDao<Staff> _staff;      // пример в HospitalServece
    private readonly IDao<Department> _departments;
    private readonly IDao<MedicalRecord> _records;

    public HospitalService(string dataDirectory)
    {
        _patients = new XmlDao<Patient>(dataDirectory, "patients.xml");
        _staff = new XmlDao<Staff>(dataDirectory, "staff.xml");
        _departments = new XmlDao<Department>(dataDirectory, "departments.xml");
        _records = new XmlDao<MedicalRecord>(dataDirectory, "records.xml");
        SeedData.Ensure(_departments, _staff);
    }

    
    public List<Department> GetDepartments() => _departments.GetAll();
    public List<Staff> GetDutyDoctors() => _staff.GetAll().Where(s => s.IsDuty && s.Role == Role.Doctor).ToList();
    public List<Staff> GetDoctors(Guid departmentId) =>
        _staff.GetAll().Where(s => s.Role == Role.Doctor && s.DepartmentId == departmentId).ToList();
    

    public List<Staff> GetDepartmentStaff(Guid departmentId) =>
        _staff.GetAll().Where(s => s.DepartmentId == departmentId).ToList();
    public Patient GetPatient(Guid id) => _patients.GetById(id);
    public string DepartmentName(Guid id) => _departments.GetById(id)?.Name ?? "—";
    public string StaffName(Guid id) => _staff.GetById(id)?.FullName ?? "—";

    
    public List<MedicalRecord> GetRecords() => _records.GetAll().OrderByDescending(r => r.AdmissionDate).ToList();

    public MedicalRecord GetRecord(Guid id) =>
        _records.GetById(id) ?? throw new ValidationException("ЭМК не найдена.");

    
    public MedicalRecord Admit(Patient patient, Guid dutyDoctorId, string exam, string diagnosis,
                               Guid departmentId, Guid doctorId)
    {
        var duty = _staff.GetById(dutyDoctorId);
        if (duty == null || !duty.IsDuty || duty.Role != Role.Doctor)
            throw new ValidationException("Первичный осмотр выполняет дежурный врач.");
        var doctor = _staff.GetById(doctorId);
        if (doctor == null || doctor.Role != Role.Doctor || doctor.DepartmentId != departmentId)
            throw new ValidationException("Лечащий врач должен работать в выбранном отделении.");

        patient.EnsureValid();
        var record = new MedicalRecord
        {
            PatientId = patient.Id,
            DutyDoctorId = duty.Id,
            DepartmentId = departmentId,
            DoctorId = doctor.Id,
            Exam = exam,
            Diagnosis = diagnosis
        };
        record.EnsureValid();
        record.Log($"Первичный осмотр ({duty.FullName}), создана ЭМК");
        record.Log($"Направлен в отделение «{DepartmentName(departmentId)}», лечащий врач: {doctor.FullName}");

        _patients.Save(patient);
        _records.Save(record);
        return record;
    }

    public void AddPrescription(Guid recordId, Prescription prescription)
    {
        var record = GetRecord(recordId);
        record.AddPrescription(prescription);
        _records.Save(record);
    }

    public void Complete(Guid recordId, Guid prescriptionId, Guid performerId)
    {
        var record = GetRecord(recordId);
        var performer = _staff.GetById(performerId) ?? throw new ValidationException("Выберите исполнителя.");
        record.Complete(prescriptionId, performer);
        _records.Save(record);
    }

    
    public string Discharge(Guid recordId)
    {
        var record = GetRecord(recordId);
        record.Discharge();
        _records.Save(record);
        return GetSummary(recordId);
    }

    public string GetSummary(Guid recordId)
    {
        var record = GetRecord(recordId);
        if (!record.IsDischarged) throw new ValidationException("Эпикриз формируется после выписки пациента.");
        return DischargeSummary.Build(GetPatient(record.PatientId), record,
            DepartmentName(record.DepartmentId), StaffName(record.DoctorId));
    }
}