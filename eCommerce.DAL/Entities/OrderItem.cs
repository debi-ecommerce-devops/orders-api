using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace eCommerce.DAL.Entities;

[BsonIgnoreExtraElements]
public class OrderItem
{
    [BsonRepresentation(BsonType.String)]
    public Guid ProductID { get; set; }

    [BsonRepresentation(BsonType.Decimal128)]
    public decimal? UnitPrice { get; set; }

    public int? Quantity { get; set; }

    [BsonRepresentation(BsonType.Decimal128)]
    public decimal? TotalPrice { get; set; }
}