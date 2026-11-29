using System.ComponentModel.DataAnnotations.Schema;

namespace RobotStore.Api.Models;

public class Product
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public decimal Price { get; set; }
    public string? ImageFileName { get; set; }
    public bool IsFeatured { get; set; }

    [NotMapped]
    public string? ImageUrl { get; set; }
}
