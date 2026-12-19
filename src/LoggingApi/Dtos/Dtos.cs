using System.ComponentModel.DataAnnotations;

namespace LoggingApi.Dtos;

public class ProductRequest
{
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Range(0.01, 1_000_000)]
    public decimal Price { get; set; }

    [Range(0, 100_000)]
    public int Quantity { get; set; }
}

public record ProductResponse(int Id, string Name, decimal Price, int Quantity, DateTime CreatedAt);

public class LoginRequest
{
    [Required]
    public string UserName { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public record LoginResponse(string Token, string UserName, DateTime ExpiresAt);

public record ActionLogResponse(int Id, string UserId, string Action, string EntityName, string? Description, DateTime Timestamp);
