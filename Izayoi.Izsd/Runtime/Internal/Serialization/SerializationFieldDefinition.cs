#nullable enable
namespace Izayoi.Izsd.Internal.Serialization
{
    using System.Reflection;

    internal sealed class SerializationFieldDefinition
    {
        public SerializationFieldDefinition(
            string name,
            PropertyInfo propertyInfo,
            SerializationTypeExpression typeExpression)
        {
            Name = name;
            PropertyInfo = propertyInfo;
            TypeExpression = typeExpression;
        }

        public string Name { get; }
        public PropertyInfo PropertyInfo { get; }
        public SerializationTypeExpression TypeExpression { get; }
    }
}
