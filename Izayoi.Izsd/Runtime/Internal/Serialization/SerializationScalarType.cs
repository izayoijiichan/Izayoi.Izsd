#nullable enable
namespace Izayoi.Izsd.Internal.Serialization
{
    using System.Text.Json.Nodes;

    internal sealed class SerializationScalarType : SerializationTypeExpression
    {
        public SerializationScalarType(string name, bool nullable)
        {
            Name = name;
            Nullable = nullable;
        }

        public string Name { get; }
        public bool Nullable { get; }

        public override JsonNode ToJson()
            => JsonValue.Create(Nullable ? Name + IzsdConstants.TypeSyntax.NullableSuffix : Name)!;
    }
}
