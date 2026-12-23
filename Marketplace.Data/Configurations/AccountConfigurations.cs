using Marketplace.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marketplace.Data.Configurations;

public class BuyerConfiguration : IEntityTypeConfiguration<Buyer>
{
    public void Configure(EntityTypeBuilder<Buyer> b)
    {
        b.ToTable("Buyers");
        b.HasKey(x => x.BuyerId);
        b.Property(x => x.Email).IsRequired().HasMaxLength(256);
        b.HasIndex(x => x.Email).IsUnique();
        b.Property(x => x.PasswordHash).IsRequired().HasMaxLength(100);
        b.Property(x => x.FirstName).IsRequired().HasMaxLength(100);
        b.Property(x => x.LastName).IsRequired().HasMaxLength(100);
        b.Property(x => x.Phone).IsRequired().HasMaxLength(32);
        b.Property(x => x.DefaultAddress).HasMaxLength(500);
        b.Property(x => x.Status).IsRequired().HasMaxLength(20);
        b.Ignore(x => x.FullName);
    }
}

public class SellerConfiguration : IEntityTypeConfiguration<Seller>
{
    public void Configure(EntityTypeBuilder<Seller> b)
    {
        b.ToTable("Sellers");
        b.HasKey(x => x.SellerId);
        b.Property(x => x.Email).IsRequired().HasMaxLength(256);
        b.HasIndex(x => x.Email).IsUnique();
        b.Property(x => x.PasswordHash).IsRequired().HasMaxLength(100);
        b.Property(x => x.CompanyName).IsRequired().HasMaxLength(200);
        b.Property(x => x.Inn).IsRequired().HasMaxLength(12);
        b.Property(x => x.Ogrn).IsRequired().HasMaxLength(15);
        b.Property(x => x.Phone).IsRequired().HasMaxLength(32);
        b.Property(x => x.Address).IsRequired().HasMaxLength(500);
        b.Property(x => x.BankAccount).IsRequired().HasMaxLength(20);
        b.Property(x => x.Bik).IsRequired().HasMaxLength(9);
        b.Property(x => x.Status).IsRequired().HasMaxLength(20);
    }
}

public class AdministratorConfiguration : IEntityTypeConfiguration<Administrator>
{
    public void Configure(EntityTypeBuilder<Administrator> b)
    {
        b.ToTable("Administrators");
        b.HasKey(x => x.AdminId);
        b.Property(x => x.Email).IsRequired().HasMaxLength(256);
        b.HasIndex(x => x.Email).IsUnique();
        b.Property(x => x.PasswordHash).IsRequired().HasMaxLength(100);
        b.Property(x => x.FullName).IsRequired().HasMaxLength(200);
        b.Property(x => x.Role).IsRequired().HasMaxLength(50);
        b.Property(x => x.Status).IsRequired().HasMaxLength(20);
    }
}

public class PaymentPartnerConfiguration : IEntityTypeConfiguration<PaymentPartner>
{
    public void Configure(EntityTypeBuilder<PaymentPartner> b)
    {
        b.ToTable("PaymentPartners");
        b.HasKey(x => x.PartnerId);
        b.Property(x => x.Name).IsRequired().HasMaxLength(100);
        b.Property(x => x.ApiKey).HasMaxLength(200);
        b.Property(x => x.Status).IsRequired().HasMaxLength(20);
        b.Property(x => x.ContactInfo).HasMaxLength(300);
    }
}

public class LogisticsPartnerConfiguration : IEntityTypeConfiguration<LogisticsPartner>
{
    public void Configure(EntityTypeBuilder<LogisticsPartner> b)
    {
        b.ToTable("LogisticsPartners");
        b.HasKey(x => x.PartnerId);
        b.Property(x => x.Name).IsRequired().HasMaxLength(100);
        b.Property(x => x.ApiKey).HasMaxLength(200);
        b.Property(x => x.Status).IsRequired().HasMaxLength(20);
        b.Property(x => x.ContactInfo).HasMaxLength(300);
    }
}
