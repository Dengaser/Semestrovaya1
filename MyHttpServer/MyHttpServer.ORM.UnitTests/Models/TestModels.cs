using System.ComponentModel.DataAnnotations.Schema;

namespace MyHttpServer.ORM.UnitTests.Models;

// Две независимые модели: ORM не должна знать о них заранее

public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public int Age { get; set; }
}

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public int Stock { get; set; }
}

public enum Role { Guest = 0, Admin = 1 }

/// <summary>Модель с «особыми» свойствами для проверки сопоставления.</summary>
public class SpecialModel
{
    public int Id { get; set; }

    [Column("full_name")]
    public string FullName { get; set; } = "";

    public DateTime? CreatedAt { get; set; }
    public Role Role { get; set; }
    public bool IsActive { get; set; }

    [NotMapped]
    public string Secret { get; set; } = "";

    public string ReadOnly => "ro";              // нет set
    public List<string> Tags { get; set; } = new(); // неподдерживаемый тип
}

/// <summary>Только Id — записывать нечего.</summary>
public class OnlyId
{
    public int Id { get; set; }
}
