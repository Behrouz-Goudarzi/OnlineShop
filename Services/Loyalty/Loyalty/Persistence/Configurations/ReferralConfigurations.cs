using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Services.Loyalty.Domain.Referrals;

namespace OnlineShop.Services.Loyalty.Persistence.Configurations;

internal sealed class ReferralCodeConfiguration : IEntityTypeConfiguration<ReferralCode>
{
    public void Configure(EntityTypeBuilder<ReferralCode> builder)
    {
        builder.ToTable("ReferralCodes", "Loyalty");
        builder.HasKey(code => code.Id);
        builder.Property(code => code.Id).ValueGeneratedNever();
        builder.Property(code => code.UserId).IsRequired();
        builder.HasIndex(code => code.UserId).IsUnique();
        builder.Property(code => code.Code).HasMaxLength(24).IsRequired();
        builder.HasIndex(code => code.Code).IsUnique();
        builder.Property(code => code.CreatedAt).IsRequired();
    }
}

internal sealed class ReferralConfiguration : IEntityTypeConfiguration<Referral>
{
    public void Configure(EntityTypeBuilder<Referral> builder)
    {
        builder.ToTable("Referrals", "Loyalty");
        builder.HasKey(referral => referral.Id);
        builder.Property(referral => referral.Id).ValueGeneratedNever();
        builder.Property(referral => referral.ReferralCodeId).IsRequired();
        builder.Property(referral => referral.InviterUserId).IsRequired();
        builder.Property(referral => referral.InviteeUserId).IsRequired();
        // One invitee can be claimed once, so a second claim cannot pay a second reward.
        builder.HasIndex(referral => referral.InviteeUserId).IsUnique();
        builder.Property(referral => referral.Status).HasConversion<int>().IsRequired();
        builder.Property(referral => referral.CreatedAt).IsRequired();
    }
}
