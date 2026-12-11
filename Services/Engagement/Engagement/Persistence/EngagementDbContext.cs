using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Engagement.Domain;
using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.Engagement.Persistence;

public sealed class EngagementDbContext(DbContextOptions<EngagementDbContext> options) : EfDbContext(options), IEngagementDbContext
{
    internal DbSet<CustomerFavorite> Favorites => Set<CustomerFavorite>();
    internal DbSet<ProductComment> Comments => Set<ProductComment>();
    internal DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SupportPushDevice>(builder =>
        {
            builder.ToTable("SupportPushDevices", "Engagement");
            builder.Property(item => item.Id).HasMaxLength(64);
            builder.Property(item => item.Endpoint).HasMaxLength(2048);
        });
        modelBuilder.Entity<SupportConversation>(builder =>
        {
            builder.ToTable("SupportConversations", "Engagement");
            builder.Property(item => item.Subject).HasMaxLength(200);
            builder.Property(item => item.Revision).IsConcurrencyToken();
            builder.HasIndex(item => new { item.CustomerId, item.UpdatedAt });
            builder.HasIndex(item => item.UpdatedAt);
            builder.HasMany(item => item.Messages).WithOne().HasForeignKey(item => item.ConversationId);
        });
        modelBuilder.Entity<SupportMessage>(builder =>
        {
            builder.ToTable("SupportMessages", "Engagement");
            builder.Property(item => item.Text).HasMaxLength(2000);
            builder.HasIndex(item => new { item.ConversationId, item.CreatedAt, item.Id });
        });
        modelBuilder.Entity<CustomerFavorite>(b => { b.ToTable("CustomerFavorites", "Engagement"); b.HasKey(x => x.Id); b.Property(x => x.Id).HasConversion(x => x.Value, x => new Domain.StronglyTypeds.FavoriteId(x)).ValueGeneratedNever(); b.Property(x => x.UserId).HasConversion(x => x.Value, x => new Domain.StronglyTypeds.CustomerId(x)).IsRequired(); b.Property(x => x.ProductId).HasConversion(x => x.Value, x => new Domain.StronglyTypeds.CatalogProductId(x)).IsRequired(); b.HasIndex(x => new { x.UserId, x.ProductId }).IsUnique(); });
        modelBuilder.Entity<ProductComment>(b => { b.ToTable("ProductComments", "Engagement"); b.HasKey(x => x.Id); b.Property(x => x.Id).HasConversion(x => x.Value, x => new Domain.StronglyTypeds.CommentId(x)).ValueGeneratedNever(); b.Property(x => x.UserId).HasConversion(x => x.Value, x => new Domain.StronglyTypeds.CustomerId(x)).IsRequired(); b.Property(x => x.ProductId).HasConversion(x => x.Value, x => new Domain.StronglyTypeds.CatalogProductId(x)).IsRequired(); b.Property(x => x.DisplayName).HasMaxLength(200).IsRequired(); b.Property(x => x.Text).HasMaxLength(2000).IsRequired(); b.HasIndex(x => new { x.ProductId, x.IsApproved, x.CreatedAt }); });
        modelBuilder.Entity<ContactMessage>(b => { b.ToTable("ContactMessages", "Engagement"); b.HasKey(x => x.Id); b.Property(x => x.Id).HasConversion(x => x.Value, x => new Domain.StronglyTypeds.ContactMessageId(x)).ValueGeneratedNever(); b.Property(x => x.Name).HasMaxLength(120).IsRequired(); b.Property(x => x.Phone).HasMaxLength(30); b.Property(x => x.Email).HasMaxLength(200); b.Property(x => x.Subject).HasMaxLength(200); b.Property(x => x.Text).HasMaxLength(2000).IsRequired(); b.HasIndex(x => new { x.IsHandled, x.CreatedAt }); });
    }
}
