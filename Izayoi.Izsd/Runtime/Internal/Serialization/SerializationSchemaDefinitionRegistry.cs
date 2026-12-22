#nullable enable
namespace Izayoi.Izsd.Internal.Serialization
{
    using System.Collections.Generic;
    using System.Diagnostics.CodeAnalysis;

    internal sealed class SerializationSchemaDefinitionRegistry
    {
        private readonly Dictionary<(string Id, string Version), SerializationSchemaDefinition> _schemasByIdAndVersion = new Dictionary<(string Id, string Version), SerializationSchemaDefinition>();
        private readonly List<SerializationSchemaDefinition> _orderedSchemas = new List<SerializationSchemaDefinition>();

        public IReadOnlyList<SerializationSchemaDefinition> OrderedSchemas => _orderedSchemas;

        public SerializationSchemaDefinition this[(string Id, string Version) key] => _schemasByIdAndVersion[key];

        public bool TryGet(
            (string Id, string Version) key,
            [NotNullWhen(true)] out SerializationSchemaDefinition? schema) =>
            _schemasByIdAndVersion.TryGetValue(key, out schema);

        public void Register(SerializationSchemaDefinition schema)
        {
            (string Id, string Version) key = (schema.Id, schema.Version);

            _schemasByIdAndVersion.Add(key, schema);

            _orderedSchemas.Add(schema);
        }
    }
}
