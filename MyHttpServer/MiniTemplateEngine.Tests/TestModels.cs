namespace MiniTemplateEngine.Tests;

public class Person
{
    public string Name { get; set; } = "";
    public string? Nick { get; set; }
    public int Age { get; set; }
    public bool IsAdmin { get; set; }
    public double Balance { get; set; }
}

public class SecretHolder
{
    private string Secret { get; set; } = "hidden";
    private readonly string _field = "fieldValue";
    public string FieldValue => _field;
}

public class TestBook
{
    public string Name { get; set; } = "";
    public int Year { get; set; }
}

public class Library
{
    public string Title { get; set; } = "";
    public List<TestBook>? Books { get; set; } = new();
}

public class Shelf
{
    public string Name { get; set; } = "";
    public List<TestBook> Books { get; set; } = new();
}

public class Store
{
    public List<Shelf> Shelves { get; set; } = new();
}
