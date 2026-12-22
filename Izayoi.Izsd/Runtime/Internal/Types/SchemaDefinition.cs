#nullable enable
namespace Izayoi.Izsd.Internal.Types
{
    using System.Collections.Generic;

    internal sealed class SchemaDefinition
    {
        public SchemaDefinition(
            string id,
            string version,
            IReadOnlyList<FieldDefinition> fields)
        {
            Id = id;
            Version = version;
            Fields = fields;
        }

        public string Id { get; }
        public string Version { get; }
        public IReadOnlyList<FieldDefinition> Fields { get; }
    }
}
