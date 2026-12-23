using Marketplace.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marketplace.Data.Configurations;

public class ReturnConfiguration : IEntityTypeConfiguration<Return>
{
    public void Configure(EntityTypeBuilder<Return> b)
    {
        b.ToTable("Returns", t =>
        {
            t.HasCheckConstraint("CK_Returns_PaymentAmount", "[PaymentAmount] >= 0");
        });
        b.HasKey(x => x.ReturnId);
        b.Property(x => x.Reason).IsRequired().HasMaxLength(1000);
        b.Property(x => x.ReasonType).IsRequired().HasMaxLength(30);
        b.Property(x => x.Status).IsRequired().HasMaxLength(20);
        b.Property(x => x.PaymentAmount).HasColumnType("decimal(18,2)");
        b.Property(x => x.SellerComment).HasMaxLength(1000);
        b.Property(x => x.SupportDecision).HasMaxLength(1000);
        b.Property(x => x.AppealText).HasMaxLength(2000);
        b.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId);
        b.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
        b.HasOne(x => x.Buyer).WithMany().HasForeignKey(x => x.BuyerId);
        b.HasIndex(x => new { x.OrderId, x.ProductId });
        b.HasIndex(x => x.Status);
    }
}

public class ReturnLimitConfiguration : IEntityTypeConfiguration<ReturnLimit>
{
    public void Configure(EntityTypeBuilder<ReturnLimit> b)
    {
        b.ToTable("ReturnLimits", t =>
        {
            t.HasCheckConstraint("CK_ReturnLimits_UsedCount", "[UsedCount] >= 0");
            t.HasCheckConstraint("CK_ReturnLimits_MaxCount", "[MaxCount] BETWEEN 1 AND 50");
            t.HasCheckConstraint("CK_ReturnLimits_PaymentAmount", "[PaymentAmount] >= 0");
        });
        b.HasKey(x => x.LimitId);
        b.Property(x => x.PaymentAmount).HasColumnType("decimal(18,2)");
        b.HasOne(x => x.Buyer).WithMany().HasForeignKey(x => x.BuyerId);
        b.HasIndex(x => new { x.BuyerId, x.Year }).IsUnique();
    }
}

public class ReturnLimitSettingsConfiguration : IEntityTypeConfiguration<ReturnLimitSettings>
{
    public void Configure(EntityTypeBuilder<ReturnLimitSettings> b)
    {
        b.ToTable("ReturnLimitSettings", t =>
        {
            t.HasCheckConstraint("CK_ReturnLimitSettings_MaxCount", "[MaxCountPerYear] BETWEEN 1 AND 50");
            t.HasCheckConstraint("CK_ReturnLimitSettings_PaymentAmount", "[PaymentAmount] >= 0");
        });
        b.HasKey(x => x.SettingsId);
        b.Property(x => x.PaymentAmount).HasColumnType("decimal(18,2)");
        b.Property(x => x.ApplicableCategories).HasMaxLength(500);
        b.HasOne(x => x.UpdatedByAdmin).WithMany().HasForeignKey(x => x.UpdatedBy);
    }
}
