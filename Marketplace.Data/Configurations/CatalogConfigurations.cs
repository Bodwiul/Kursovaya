using Marketplace.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marketplace.Data.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> b)
    {
        b.ToTable("Categories");
        b.HasKey(x => x.CategoryId);
        b.Property(x => x.Name).IsRequired().HasMaxLength(100);
        b.Property(x => x.Description).HasMaxLength(500);
        b.HasOne(x => x.Parent).WithMany().HasForeignKey(x => x.ParentCategoryId);
    }
}

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> b)
    {
        b.ToTable("Products", t =>
        {
            t.HasCheckConstraint("CK_Products_Price", "[Price] > 0");
            t.HasCheckConstraint("CK_Products_Quantity", "[Quantity] >= 0");
        });
        b.HasKey(x => x.ProductId);
        b.Property(x => x.Name).IsRequired().HasMaxLength(200);
        b.Property(x => x.Description).HasMaxLength(4000);
        b.Property(x => x.Characteristics).HasMaxLength(4000);
        b.Property(x => x.Price).HasColumnType("decimal(18,2)");
        b.Property(x => x.Status).IsRequired().HasMaxLength(20);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.HasOne(x => x.Seller).WithMany().HasForeignKey(x => x.SellerId);
        b.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId);
        b.HasIndex(x => x.SellerId);
        b.HasIndex(x => new { x.Status, x.CategoryId });
    }
}

public class ProductPhotoConfiguration : IEntityTypeConfiguration<ProductPhoto>
{
    public void Configure(EntityTypeBuilder<ProductPhoto> b)
    {
        b.ToTable("ProductPhotos");
        b.HasKey(x => x.PhotoId);
        b.Property(x => x.Url).IsRequired().HasMaxLength(500);
        b.HasOne(x => x.Product).WithMany(p => p.Photos).HasForeignKey(x => x.ProductId);
    }
}

public class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> b)
    {
        b.ToTable("Reviews", t => t.HasCheckConstraint("CK_Reviews_Rating", "[Rating] >= 1 AND [Rating] <= 5"));
        b.HasKey(x => x.ReviewId);
        b.Property(x => x.Text).HasMaxLength(2000);
        b.Property(x => x.SellerReply).HasMaxLength(2000);
        b.Property(x => x.Status).IsRequired().HasMaxLength(20);
        b.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
        b.HasOne(x => x.Buyer).WithMany().HasForeignKey(x => x.BuyerId);
        b.HasIndex(x => new { x.ProductId, x.Status });
    }
}

public class ReviewPhotoConfiguration : IEntityTypeConfiguration<ReviewPhoto>
{
    public void Configure(EntityTypeBuilder<ReviewPhoto> b)
    {
        b.ToTable("ReviewPhotos");
        b.HasKey(x => x.PhotoId);
        b.Property(x => x.Url).IsRequired().HasMaxLength(500);
        b.HasOne(x => x.Review).WithMany(r => r.Photos).HasForeignKey(x => x.ReviewId);
    }
}
