#nullable enable
namespace Izayoi.Izsd.Internal.Serialization
{
    using System.Text.Json.Nodes;

    internal sealed class SerializationReferenceType : SerializationTypeExpression
    {
        public SerializationReferenceType(string id, string version)
        {
            Id = id;
            Version = version;
        }

        public string Id { get; }
        public string Version { get; }

        public override JsonNode ToJson()
            => new JsonArray(JsonValue.Create(IzsdConstants.CompoundType.Reference), JsonValue.Create(Id), JsonValue.Create(Version));
    }
}
