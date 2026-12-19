using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoggingApi.Models;

// მომხმარებლის მნიშვნელოვანი მოქმედებების ჟურნალი
[Table("ActionLog")]
public class ActionLog
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string UserId { get; set; } = string.Empty;

    // Create, Update, Delete, Login, LoginFailed
    [Required, MaxLength(50)]
    public string Action { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string EntityName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public DateTime Timestamp { get; set; }
}

// სატესტო ობიექტი CRUD-ისთვის
[Table("Products")]
public class Product
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Price { get; set; }

    public int Quantity { get; set; }

    public DateTime CreatedAt { get; set; }
}

public static class ActionTypes
{
    public const string Create = "Create";
    public const string Update = "Update";
    public const string Delete = "Delete";
    public const string Login = "Login";
    public const string LoginFailed = "LoginFailed";
}
