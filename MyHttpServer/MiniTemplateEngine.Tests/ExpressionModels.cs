namespace MiniTemplateEngine.Tests;

public class Owner
{
    public string Name { get; set; } = "Bob";
}

public class ExprModel
{
    public string Text { get; set; } = "abc";
    public string Empty { get; set; } = "";
    public string? Nothing { get; set; } = null;
    public int Number { get; set; } = 10;
    public int Zero { get; set; } = 0;
    public double Ratio { get; set; } = 2.5;
    public decimal Money { get; set; } = 3.5m;
    public bool Flag { get; set; } = true;
    public object Obj { get; set; } = new object();
    public List<int> Items { get; set; } = new() { 1 };
    public List<int> NoItems { get; set; } = new();
    public Owner Owner { get; set; } = new();
    public int PublicField = 7;
    private string Hidden { get; set; } = "h";

    public string ReadHidden() => Hidden; // чтобы компилятор не ругался на неиспользуемое свойство
}
