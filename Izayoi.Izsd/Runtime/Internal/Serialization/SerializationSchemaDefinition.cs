#nullable enable
namespace Izayoi.Izsd.Internal.Serialization
{
    using System;
    using System.Collections.Generic;

    internal sealed class SerializationSchemaDefinition
    {
        public SerializationSchemaDefinition(string id, string version, Type schemaType)
        {
            Id = id;
            Version = version;
            SchemaType = schemaType;
            Fields = new List<SerializationFieldDefinition>();
        }

        public string Id { get; }
        public string Version { get; }
        public Type SchemaType { get; }
        public List<SerializationFieldDefinition> Fields { get; }
    }
}
