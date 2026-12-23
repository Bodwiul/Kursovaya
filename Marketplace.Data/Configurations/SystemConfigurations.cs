using Marketplace.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marketplace.Data.Configurations;

public class StaffRoleConfiguration : IEntityTypeConfiguration<StaffRole>
{
    public void Configure(EntityTypeBuilder<StaffRole> b)
    {
        b.ToTable("StaffRoles");
        b.HasKey(x => x.RoleId);
        b.Property(x => x.Name).IsRequired().HasMaxLength(50);
        b.HasIndex(x => x.Name).IsUnique();
        b.Property(x => x.Description).HasMaxLength(300);
    }
}

public class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> b)
    {
        b.ToTable("RolePermissions");
        b.HasKey(x => x.RolePermissionId);
        b.Property(x => x.Permission).IsRequired().HasMaxLength(100);
        b.HasOne(x => x.Role).WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => new { x.RoleId, x.Permission }).IsUnique();
    }
}

public class PasswordResetTokenConfiguration : IEntityTypeConfiguration<PasswordResetToken>
{
    public void Configure(EntityTypeBuilder<PasswordResetToken> b)
    {
        b.ToTable("PasswordResetTokens");
        b.HasKey(x => x.TokenId);
        b.Property(x => x.UserType).IsRequired().HasMaxLength(20);
        b.Property(x => x.CodeHash).IsRequired().HasMaxLength(100);
        b.HasIndex(x => new { x.UserType, x.UserId });
    }
}

public class StrategicDecisionConfiguration : IEntityTypeConfiguration<StrategicDecision>
{
    public void Configure(EntityTypeBuilder<StrategicDecision> b)
    {
        b.ToTable("StrategicDecisions");
        b.HasKey(x => x.DecisionId);
        b.Property(x => x.Type).IsRequired().HasMaxLength(50);
        b.Property(x => x.Description).IsRequired().HasMaxLength(2000);
        b.Property(x => x.Responsible).IsRequired().HasMaxLength(300);
        b.Property(x => x.Status).IsRequired().HasMaxLength(20);
        b.HasOne(x => x.CreatedByAdmin).WithMany().HasForeignKey(x => x.CreatedBy);
    }
}

public class CustomerSegmentConfiguration : IEntityTypeConfiguration<CustomerSegment>
{
    public void Configure(EntityTypeBuilder<CustomerSegment> b)
    {
        b.ToTable("CustomerSegments");
        b.HasKey(x => x.SegmentId);
        b.Property(x => x.Name).IsRequired().HasMaxLength(200);
        b.Property(x => x.Frequency).IsRequired().HasMaxLength(40);
        b.Property(x => x.MinTotal).HasColumnType("decimal(18,2)");
        b.Property(x => x.Region).HasMaxLength(100);
        b.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId);
    }
}

public class BackupRecordConfiguration : IEntityTypeConfiguration<BackupRecord>
{
    public void Configure(EntityTypeBuilder<BackupRecord> b)
    {
        b.ToTable("BackupRecords");
        b.HasKey(x => x.BackupId);
        b.Property(x => x.Objects).IsRequired().HasMaxLength(200);
        b.Property(x => x.FilePath).HasMaxLength(500);
        b.Property(x => x.Status).IsRequired().HasMaxLength(20);
        b.Property(x => x.Message).HasMaxLength(1000);
    }
}

public class IncidentConfiguration : IEntityTypeConfiguration<Incident>
{
    public void Configure(EntityTypeBuilder<Incident> b)
    {
        b.ToTable("Incidents");
        b.HasKey(x => x.IncidentId);
        b.Property(x => x.Type).IsRequired().HasMaxLength(60);
        b.Property(x => x.Source).IsRequired().HasMaxLength(100);
        b.Property(x => x.Description).HasMaxLength(2000);
        b.Property(x => x.Status).IsRequired().HasMaxLength(20);
        b.Property(x => x.Measures).HasMaxLength(2000);
        b.Property(x => x.Cause).HasMaxLength(2000);
        b.HasIndex(x => x.Status);
    }
}

public class SystemSettingConfiguration : IEntityTypeConfiguration<SystemSetting>
{
    public void Configure(EntityTypeBuilder<SystemSetting> b)
    {
        b.ToTable("SystemSettings");
        b.HasKey(x => x.SettingKey);
        b.Property(x => x.SettingKey).HasMaxLength(100);
        b.Property(x => x.Value).HasMaxLength(500);
    }
}
