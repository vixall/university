using BusinessObjects;

namespace DataLayer;

public static class SeedData
{
    public static void Ensure(IDao<Department> departments, IDao<Staff> staff)
    {
        if (departments.GetAll().Count > 0) return;

        var data = new[]
        {
            (Dep: "Кардиологическое", DocLast: "Иванов", DocFirst: "Сергей", NurseLast: "Петрова", NurseFirst: "Ольга"),
            (Dep: "Хирургическое", DocLast: "Кузнецов", DocFirst: "Дмитрий", NurseLast: "Волкова", NurseFirst: "Татьяна"),
            (Dep: "Неврологическое", DocLast: "Морозов", DocFirst: "Олег", NurseLast: "Новикова", NurseFirst: "Светлана")
        };

        foreach (var d in data)
        {
            var dep = new Department { Name = d.Dep };
            departments.Save(dep);
            staff.Save(new Staff { LastName = d.DocLast, FirstName = d.DocFirst, Role = Role.Doctor, DepartmentId = dep.Id });
            staff.Save(new Staff { LastName = d.NurseLast, FirstName = d.NurseFirst, Role = Role.Nurse, DepartmentId = dep.Id });
        }
        staff.Save(new Staff { LastName = "Соколов", FirstName = "Андрей", Role = Role.Doctor, IsDuty = true });
    }
}
