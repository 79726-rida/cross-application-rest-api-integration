using System.ComponentModel.DataAnnotations;

namespace ApplicationA.Api.Models;

/// <summary>
/// A product owned by THIS application and stored in ITS OWN database.
/// This is the shape both applications agreed on for the shared API
/// contract (see the assignment's suggested JSON structure).
/// </summary>
public class Product
{
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [Range(0, double.MaxValue)]
    public decimal Price { get; set; }

    [Required]
    [MaxLength(10)]
    public string Currency { get; set; } = "PLN";

    /// <summary>
    /// Always this application's own name for products coming out of this
    /// database - set server-side, never trusted from client input.
    /// </summary>
    public string Source { get; set; } = "Application A";
}
