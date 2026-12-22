#nullable enable
namespace Izayoi.Izsd.Internal.Serialization
{
    using System.Text.Json.Nodes;

    internal sealed class SerializationMapType : SerializationTypeExpression
    {
        public SerializationMapType(SerializationTypeExpression keyType, SerializationTypeExpression valueType)
        {
            KeyType = keyType;
            ValueType = valueType;
        }

        public SerializationTypeExpression KeyType { get; }
        public SerializationTypeExpression ValueType { get; }

        public override JsonNode ToJson()
            => new JsonArray(JsonValue.Create(IzsdConstants.CompoundType.Map), KeyType.ToJson(), ValueType.ToJson());
    }
}
