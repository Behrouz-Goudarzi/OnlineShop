using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Payments.Domain.Channels;
namespace OnlineShop.Services.Payments.Persistence.Configurations;
internal sealed class PaymentChannelConfiguration : IEntityTypeConfiguration<PaymentChannel>
{
    public void Configure(EntityTypeBuilder<PaymentChannel> builder) { builder.ToTable("PaymentChannels", "Payments"); builder.HasKey(x=>x.Id); builder.Property(x=>x.Name).HasMaxLength(160).IsRequired(); builder.Property(x=>x.Kind).HasConversion<int>().IsRequired(); builder.Property(x=>x.Provider).HasMaxLength(100); builder.Property(x=>x.TerminalName).HasMaxLength(100); builder.Property(x=>x.AccountingAccountId).IsRequired(); builder.HasIndex(x=>new{x.Kind,x.Name}).IsUnique(); }
}
