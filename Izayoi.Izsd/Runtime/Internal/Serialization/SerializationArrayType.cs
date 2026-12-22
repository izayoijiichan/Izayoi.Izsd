#nullable enable
namespace Izayoi.Izsd.Internal.Serialization
{
    using System.Text.Json.Nodes;

    internal sealed class SerializationArrayType : SerializationTypeExpression
    {
        public SerializationArrayType(SerializationTypeExpression elementType)
        {
            ElementType = elementType;
        }

        public SerializationTypeExpression ElementType { get; }

        public override JsonNode ToJson()
            => new JsonArray(JsonValue.Create(IzsdConstants.CompoundType.Array), ElementType.ToJson());
    }
}
