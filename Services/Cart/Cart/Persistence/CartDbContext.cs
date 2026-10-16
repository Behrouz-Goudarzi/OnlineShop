using Microsoft.EntityFrameworkCore;
using OnlineShop.Shared.Seedwork.Database;
using ShoppingCart = OnlineShop.Services.Cart.Domain.Carts.Cart;
using OnlineShop.Services.Cart.Domain.Carts.Entities;
namespace OnlineShop.Services.Cart.Persistence;
public sealed class CartDbContext(DbContextOptions<CartDbContext> options) : EfDbContext(options), ICartDbContext
{
    internal DbSet<ShoppingCart> Carts=>Set<ShoppingCart>(); internal DbSet<CartLine> CartLines=>Set<CartLine>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)=>modelBuilder.ApplyConfigurationsFromAssembly(typeof(CartDbContext).Assembly);
}
