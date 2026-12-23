using Marketplace.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marketplace.Data.Configurations;

public class SupportTicketConfiguration : IEntityTypeConfiguration<SupportTicket>
{
    public void Configure(EntityTypeBuilder<SupportTicket> b)
    {
        b.ToTable("SupportTickets");
        b.HasKey(x => x.TicketId);
        b.Property(x => x.UserType).IsRequired().HasMaxLength(20);
        b.Property(x => x.Type).IsRequired().HasMaxLength(30);
        b.Property(x => x.Text).IsRequired().HasMaxLength(4000);
        b.Property(x => x.Status).IsRequired().HasMaxLength(20);
        b.Property(x => x.Resolution).HasMaxLength(2000);
        b.HasOne(x => x.AssignedToAdmin).WithMany().HasForeignKey(x => x.AssignedTo);
        b.HasIndex(x => x.Status);
        b.HasIndex(x => new { x.UserId, x.UserType });
    }
}

public class ComplaintConfiguration : IEntityTypeConfiguration<Complaint>
{
    public void Configure(EntityTypeBuilder<Complaint> b)
    {
        b.ToTable("Complaints");
        b.HasKey(x => x.ComplaintId);
        b.Property(x => x.Text).IsRequired().HasMaxLength(4000);
        b.Property(x => x.Status).IsRequired().HasMaxLength(20);
        b.Property(x => x.Decision).HasMaxLength(2000);
        b.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId);
        b.HasOne(x => x.Buyer).WithMany().HasForeignKey(x => x.BuyerId);
        b.HasOne(x => x.Seller).WithMany().HasForeignKey(x => x.SellerId);
        b.HasOne(x => x.ProcessedByAdmin).WithMany().HasForeignKey(x => x.ProcessedBy);
    }
}

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> b)
    {
        b.ToTable("Notifications");
        b.HasKey(x => x.NotificationId);
        b.Property(x => x.UserType).IsRequired().HasMaxLength(20);
        b.Property(x => x.Type).IsRequired().HasMaxLength(20);
        b.Property(x => x.Message).IsRequired().HasMaxLength(500);
        b.HasIndex(x => new { x.UserId, x.UserType, x.IsRead });
        b.HasIndex(x => new
        {
            x.UserId,
            x.UserType,
            x.CreatedDate
        })
    .HasDatabaseName(
        "IX_Notifications_UserId_UserType_CreatedDate")
    .IsDescending(false, false, true);
    }
}

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.ToTable("AuditLog");
        b.HasKey(x => x.LogId);
        b.Property(x => x.UserType).IsRequired().HasMaxLength(20);
        b.Property(x => x.Action).IsRequired().HasMaxLength(50);
        b.Property(x => x.EntityType).IsRequired().HasMaxLength(50);
        b.Property(x => x.OldValue).HasMaxLength(2000);
        b.Property(x => x.NewValue).HasMaxLength(2000);
        b.HasIndex(x => x.Timestamp);
    }
}
