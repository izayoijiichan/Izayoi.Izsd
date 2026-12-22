#nullable enable
namespace Izayoi.Izsd.Conversion
{
    using System.Collections.Generic;
    using System.Text.Json.Nodes;

    internal sealed class SchemaModel
    {
        public SchemaModel(string id)
        {
            Id = id;
        }

        public string Id { get; }
        public List<SchemaField> Fields { get; } = new List<SchemaField>();

        public JsonArray ToJson()
        {
            JsonArray fields = new();
            foreach (SchemaField field in Fields)
            {
                fields.Add(new JsonArray(JsonValue.Create(field.Name), field.Type.DeepClone()));
            }
            return new JsonArray(JsonValue.Create(Id), JsonValue.Create(IzsdConstants.Version.DefaultData), fields);
        }
    }
}
