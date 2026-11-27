using Microsoft.EntityFrameworkCore;
using RobotStore.Api.Models;

namespace RobotStore.Api.Data;

public class RobotStoreContext : DbContext
{
    public RobotStoreContext(DbContextOptions<RobotStoreContext> options) : base(options)
    {
    }

    public DbSet<Product> Products { get; set; }
}