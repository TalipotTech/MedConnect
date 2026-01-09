using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;

namespace MedConnect.API.Models.MongoDB;

/// <summary>
/// Custom BSON serializer that handles ProviderId as both string and int
/// This allows backward compatibility with existing MongoDB documents that have string provider IDs
/// </summary>
public class FlexibleProviderIdSerializer : SerializerBase<int?>
{
    public override int? Deserialize(BsonDeserializationContext context, BsonDeserializationArgs args)
    {
        var bsonType = context.Reader.GetCurrentBsonType();
        
        switch (bsonType)
        {
            case BsonType.Null:
                context.Reader.ReadNull();
                return null;
                
            case BsonType.Int32:
                return context.Reader.ReadInt32();
                
            case BsonType.Int64:
                return (int)context.Reader.ReadInt64();
                
            case BsonType.Double:
                return (int)context.Reader.ReadDouble();
                
            case BsonType.String:
                // Handle string values - try to parse as int, return null if not a valid int
                var stringValue = context.Reader.ReadString();
                if (int.TryParse(stringValue, out var intValue))
                {
                    return intValue;
                }
                // If it's a provider code like "provider-mvp", return null
                // The application should handle this by looking up the provider by code
                return null;
                
            default:
                throw new FormatException($"Cannot deserialize ProviderId from BsonType {bsonType}");
        }
    }

    public override void Serialize(BsonSerializationContext context, BsonSerializationArgs args, int? value)
    {
        if (value.HasValue)
        {
            context.Writer.WriteInt32(value.Value);
        }
        else
        {
            context.Writer.WriteNull();
        }
    }
}
