#nullable enable
namespace Izayoi.Izsd.Internal.Types
{
    internal sealed class FieldDefinition
    {
        public FieldDefinition(string name, TypeSpec type)
        {
            Name = name;
            Type = type;
        }

        public string Name { get; }
        public TypeSpec Type { get; }
    }
}
