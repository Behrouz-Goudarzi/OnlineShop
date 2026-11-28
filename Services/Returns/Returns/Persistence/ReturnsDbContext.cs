using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Returns.Domain.ReturnRequests;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Returns.Persistence;

public sealed class ReturnsDbContext(DbContextOptions<ReturnsDbContext> options)
    : EfDbContext(options), IReturnsDbContext
{
    internal DbSet<ReturnRequest> ReturnRequests => Set<ReturnRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ReturnsDbContext).Assembly);
}
