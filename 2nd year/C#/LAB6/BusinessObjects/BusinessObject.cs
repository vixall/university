using System.Xml.Serialization;

namespace BusinessObjects;


public class BusinessRule
{
    public string Property { get; } // место где ошибка пример:(nameof(LastName))
    public string Error { get; }    // текст ошибки пример: "Фамилия пациента некорректна"
    public BusinessRule(string property, string error) { Property = property; Error = error; }
}


public class ValidationException : Exception
{
    // Список ошибок — живёт ровно столько, сколько живёт исключение.
    public IReadOnlyList<BusinessRule> Errors { get; }

    // Конструктор для структурированных ошибок валидации (основной).
    public ValidationException(IReadOnlyList<BusinessRule> errors) : base(Format(errors))
        => Errors = errors ?? Array.Empty<BusinessRule>();

    // Конструктор для одиночных бизнес-ошибок ("Назначение уже выполнено." и т.п.).
    public ValidationException(string message) : base(message)
        => Errors = new[] { new BusinessRule(string.Empty, message) };

    // 1 ошибка — просто текст, несколько — нумерованный список.
    private static string Format(IReadOnlyList<BusinessRule> errors)
    {
        if (errors == null || errors.Count == 0) return "Ошибка валидации.";
        if (errors.Count == 1) return errors[0].Error;
        return string.Join(Environment.NewLine,
            errors.Select((e, i) => $"{i + 1}. {e.Error}"));
    }
}


public abstract class BusinessObject
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // Валидация — чистая функция: каждый вызов создаёт НОВЫЙ список правил,
    // ничего не сохраняется на объекте.
    public IReadOnlyList<BusinessRule> ValidateRules()
    {
        var rules = new List<BusinessRule>();
        Collect(rules);
        return rules;
    }

    // Без побочных эффектов. Каждое чтение — свежий результат.
    [XmlIgnore]
    public bool IsValid => ValidateRules().Count == 0;

    protected abstract void Collect(ICollection<BusinessRule> rules);

    protected void Require(ICollection<BusinessRule> rules, bool condition, string property, string error)
    {
        if (!condition) rules.Add(new BusinessRule(property, error));
    }

    public void EnsureValid()
    {
        var rules = ValidateRules();
        if (rules.Count > 0) throw new ValidationException(rules);
    }
}