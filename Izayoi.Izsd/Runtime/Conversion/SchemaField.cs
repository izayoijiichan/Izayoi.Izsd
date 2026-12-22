#nullable enable
namespace Izayoi.Izsd.Conversion
{
    using System.Text.Json.Nodes;

    internal sealed class SchemaField
    {
        public SchemaField(string name, JsonNode type)
        {
            Name = name;
            Type = type;
        }

        public string Name { get; }
        public JsonNode Type { get; }
    }
}
