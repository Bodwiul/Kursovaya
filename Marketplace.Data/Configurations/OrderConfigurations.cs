using Marketplace.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marketplace.Data.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> b)
    {
        b.ToTable("Orders", t =>
        {
            t.HasCheckConstraint("CK_Orders_TotalAmount", "[TotalAmount] >= 0");
        });
        b.HasKey(x => x.OrderId);
        b.Property(x => x.Status).IsRequired().HasMaxLength(30);
        b.Property(x => x.TotalAmount).HasColumnType("decimal(18,2)");
        b.Property(x => x.DeliveryAddress).IsRequired().HasMaxLength(500);
        b.Property(x => x.PaymentMethod).IsRequired().HasMaxLength(50);
        b.Property(x => x.Comment).HasMaxLength(500);
        b.HasOne(x => x.Buyer).WithMany().HasForeignKey(x => x.BuyerId);
        b.HasOne(x => x.PromoCode).WithMany().HasForeignKey(x => x.PromoCodeId);
        b.HasIndex(x => new { x.BuyerId, x.OrderDate });
        b.HasIndex(x => x.OrderDate)
    .HasDatabaseName("IX_Orders_OrderDate")
    .IncludeProperties(x => new
    {
        x.Status,
        x.TotalAmount,
        x.BuyerId,
        x.PromoCodeId
    });
    }
}

public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> b)
    {
        b.ToTable("OrderItems", t =>
        {
            t.HasCheckConstraint("CK_OrderItems_Quantity", "[Quantity] > 0");
            t.HasCheckConstraint("CK_OrderItems_Price", "[Price] > 0");
        });
        b.HasKey(x => x.OrderItemId);
        b.Property(x => x.Price).HasColumnType("decimal(18,2)");
        b.HasOne(x => x.Order).WithMany(o => o.Items).HasForeignKey(x => x.OrderId);
        b.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
    }
}

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> b)
    {
        b.ToTable("Payments", t =>
        {
            t.HasCheckConstraint("CK_Payments_Amount", "[Amount] >= 0");
        });
        b.HasKey(x => x.PaymentId);
        b.Property(x => x.Amount).HasColumnType("decimal(18,2)");
        b.Property(x => x.PaymentMethod).IsRequired().HasMaxLength(50);
        b.Property(x => x.Status).IsRequired().HasMaxLength(20);
        b.Property(x => x.TransactionId).HasMaxLength(100);
        b.HasOne(x => x.Order).WithOne(o => o.Payment).HasForeignKey<Payment>(x => x.OrderId);
        b.HasOne(x => x.Partner).WithMany().HasForeignKey(x => x.PartnerId);
    }
}

public class PromoCodeConfiguration : IEntityTypeConfiguration<PromoCode>
{
    public void Configure(EntityTypeBuilder<PromoCode> b)
    {
        b.ToTable("PromoCodes", t =>
        {
            t.HasCheckConstraint("CK_PromoCodes_DiscountPercent", "[DiscountPercent] >= 0 AND [DiscountPercent] <= 100");
            t.HasCheckConstraint("CK_PromoCodes_Validity", "[ValidFrom] <= [ValidTo]");
            t.HasCheckConstraint("CK_PromoCodes_UsageCounts", "[MaxUsages] >= 0 AND [CurrentUsages] >= 0 AND [CurrentUsages] <= [MaxUsages]");
        });
        b.HasKey(x => x.PromoCodeId);
        b.Property(x => x.Code).IsRequired().HasMaxLength(50);
        b.HasIndex(x => x.Code).IsUnique();
        b.Property(x => x.DiscountPercent).HasColumnType("decimal(5,2)");
        b.Property(x => x.Status).IsRequired().HasMaxLength(20);
    }
}

public class DeliveryConfiguration : IEntityTypeConfiguration<Delivery>
{
    public void Configure(EntityTypeBuilder<Delivery> b)
    {
        b.ToTable("Deliveries", t =>
        {
            t.HasCheckConstraint("CK_Deliveries_Cost", "[Cost] >= 0");
        });
        b.HasKey(x => x.DeliveryId);
        b.Property(x => x.TrackingNumber).HasMaxLength(50);
        b.Property(x => x.DeliveryAddress).IsRequired().HasMaxLength(500);
        b.Property(x => x.Status).IsRequired().HasMaxLength(20);
        b.Property(x => x.Cost).HasColumnType("decimal(18,2)");
        b.HasOne(x => x.Order).WithOne(o => o.Delivery).HasForeignKey<Delivery>(x => x.OrderId);
        b.HasOne(x => x.Partner).WithMany().HasForeignKey(x => x.PartnerId);
    }
}
