namespace Marketplace.Data.Entities;

public class Category
{
    public int CategoryId { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public int? ParentCategoryId { get; set; }
    public Category Parent { get; set; }
}

public class Product
{
    public int ProductId { get; set; }
    public int SellerId { get; set; }
    public int CategoryId { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    /// <summary>Характеристики: по одной на строку в формате «название: значение».</summary>
    public string Characteristics { get; set; }
    public decimal Price { get; set; }
    public int Quantity { get; set; }
    public string Status { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime UpdatedDate { get; set; }
    /// <summary>Маркер версии строки: защита остатков от одновременного изменения (оптимистичная блокировка).</summary>
    public byte[] RowVersion { get; set; }

    public Seller Seller { get; set; }
    public Category Category { get; set; }
    public ICollection<ProductPhoto> Photos { get; set; } = new List<ProductPhoto>();
}

public class ProductPhoto
{
    public int PhotoId { get; set; }
    public int ProductId { get; set; }
    public string Url { get; set; }
    public int SortOrder { get; set; }
    public Product Product { get; set; }
}

public class Review
{
    public int ReviewId { get; set; }
    public int ProductId { get; set; }
    public int BuyerId { get; set; }
    public int Rating { get; set; }
    public string Text { get; set; }
    public string Status { get; set; }
    public DateTime CreatedDate { get; set; }
    /// <summary>Ответ продавца на отзыв (BR-24); добавлено к модели лр5.</summary>
    public string SellerReply { get; set; }
    public DateTime? ReplyDate { get; set; }

    public Product Product { get; set; }
    public Buyer Buyer { get; set; }
    public ICollection<ReviewPhoto> Photos { get; set; } = new List<ReviewPhoto>();
}

public class ReviewPhoto
{
    public int PhotoId { get; set; }
    public int ReviewId { get; set; }
    public string Url { get; set; }
    public Review Review { get; set; }
}
