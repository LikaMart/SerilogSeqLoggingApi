using LoggingApi.Data;
using LoggingApi.Dtos;
using LoggingApi.Models;
using LoggingApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LoggingApi.Controllers;

/// <summary>
/// პროდუქტების CRUD. კითხვა ღიაა, შექმნა / შეცვლა / წაშლა მოითხოვს ავტორიზაციას
/// და ყოველი მათგანი იწერება ActionLog ცხრილში.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IActionLogService _actionLog;
    private readonly ILogger<ProductsController> _logger;

    public ProductsController(AppDbContext db, IActionLogService actionLog, ILogger<ProductsController> logger)
    {
        _db = db;
        _actionLog = actionLog;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProductResponse>>> GetAll(CancellationToken ct)
    {
        var products = await _db.Products
            .OrderBy(p => p.Id)
            .Select(p => new ProductResponse(p.Id, p.Name, p.Price, p.Quantity, p.CreatedAt))
            .ToListAsync(ct);

        _logger.LogInformation("Returned {Count} products", products.Count);
        return Ok(products);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductResponse>> GetById(int id, CancellationToken ct)
    {
        var p = await _db.Products.FindAsync([id], ct);
        if (p is null)
        {
            _logger.LogWarning("Product {ProductId} not found", id);
            return NotFound();
        }

        return Ok(ToResponse(p));
    }

    [Authorize]
    [HttpPost]
    public async Task<ActionResult<ProductResponse>> Create(ProductRequest request, CancellationToken ct)
    {
        var product = new Product
        {
            Name = request.Name,
            Price = request.Price,
            Quantity = request.Quantity,
            CreatedAt = DateTime.UtcNow
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync(ct);

        await _actionLog.LogAsync(ActionTypes.Create, nameof(Product),
            $"Created product #{product.Id} '{product.Name}' (price {Money(product.Price)}, qty {product.Quantity})", ct: ct);

        return CreatedAtAction(nameof(GetById), new { id = product.Id }, ToResponse(product));
    }

    [Authorize]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ProductRequest request, CancellationToken ct)
    {
        var product = await _db.Products.FindAsync([id], ct);
        if (product is null)
            return NotFound();

        var before = $"'{product.Name}', {Money(product.Price)}, {product.Quantity}";
        product.Name = request.Name;
        product.Price = request.Price;
        product.Quantity = request.Quantity;
        await _db.SaveChangesAsync(ct);

        await _actionLog.LogAsync(ActionTypes.Update, nameof(Product),
            $"Updated product #{id}: {before} -> '{product.Name}', {Money(product.Price)}, {product.Quantity}", ct: ct);

        return NoContent();
    }

    [Authorize]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var product = await _db.Products.FindAsync([id], ct);
        if (product is null)
            return NotFound();

        _db.Products.Remove(product);
        await _db.SaveChangesAsync(ct);

        await _actionLog.LogAsync(ActionTypes.Delete, nameof(Product),
            $"Deleted product #{id} '{product.Name}'", ct: ct);

        return NoContent();
    }

    // ფასი ყოველთვის წერტილით (2500.5), ვინდოუსის ენის პარამეტრების მიუხედავად
    private static string Money(decimal value) => value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

    private static ProductResponse ToResponse(Product p) => new(p.Id, p.Name, p.Price, p.Quantity, p.CreatedAt);
}
