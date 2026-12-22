#nullable enable
namespace Izayoi.Izsd.Internal.Serialization
{
    using System.Text.Json.Nodes;

    internal sealed class SerializationNullableType : SerializationTypeExpression
    {
        public SerializationNullableType(SerializationTypeExpression underlyingType)
        {
            UnderlyingType = underlyingType;
        }

        public SerializationTypeExpression UnderlyingType { get; }

        public override JsonNode ToJson() => UnderlyingType switch
        {
            SerializationArrayType array => new JsonArray(
                JsonValue.Create(IzsdConstants.CompoundType.NullableArray),
                array.ElementType.ToJson()),
            SerializationMapType map => new JsonArray(
                JsonValue.Create(IzsdConstants.CompoundType.NullableMap),
                map.KeyType.ToJson(),
                map.ValueType.ToJson()),
            SerializationReferenceType reference => new JsonArray(
                JsonValue.Create(IzsdConstants.CompoundType.NullableReference),
                JsonValue.Create(reference.Id),
                JsonValue.Create(reference.Version)),
            _ => throw new IzsdFormatException("Nullable types must be arrays, maps, or references.")
        };
    }
}
