using System.Xml.Serialization;
using BusinessObjects;

namespace DataLayer;

public interface IDao<T> where T : BusinessObject
{
    List<T> GetAll();
    T GetById(Guid id);
    void Save(T item); 
}

public class XmlDao<T> : IDao<T> where T : BusinessObject
{
    private readonly string _path;
    private readonly XmlSerializer _xml = new(typeof(List<T>));
    private readonly List<T> _items = new();

    public XmlDao(string directory, string fileName)
    {
        Directory.CreateDirectory(directory);
        _path = Path.Combine(directory, fileName);
        if (!File.Exists(_path)) return;
        using var stream = File.OpenRead(_path);
        if (_xml.Deserialize(stream) is List<T> loaded) _items = loaded;
    }

    public List<T> GetAll() => _items.ToList();

    public T GetById(Guid id) => _items.FirstOrDefault(x => x.Id == id);

    public void Save(T item)
    {
        var index = _items.FindIndex(x => x.Id == item.Id);
        if (index >= 0) _items[index] = item; else _items.Add(item);
        using var stream = File.Create(_path);
        _xml.Serialize(stream, _items);
    }
}