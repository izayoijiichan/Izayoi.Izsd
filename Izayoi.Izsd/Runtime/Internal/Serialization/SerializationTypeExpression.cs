#nullable enable
namespace Izayoi.Izsd.Internal.Serialization
{
    using System.Text.Json.Nodes;

    internal abstract class SerializationTypeExpression
    {
        public abstract JsonNode ToJson();
    }
}
