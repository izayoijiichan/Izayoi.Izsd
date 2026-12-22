#nullable enable
namespace Izayoi.Izsd.Internal.Types
{
    using Izayoi.Izsd.Validation;

    internal sealed class TypeSpec
    {
        public TypeSpec(
            TypeKind kind,
            string? name = null,
            string? version = null,
            TypeSpec? elementType = null,
            TypeSpec? keyType = null,
            TypeSpec? valueType = null,
            TypeSpec? underlyingType = null,
            bool nullable = false)
        {
            Kind = kind;
            Name = name;
            Version = version;
            ElementType = elementType;
            KeyType = keyType;
            ValueType = valueType;
            UnderlyingType = underlyingType;
            Nullable = nullable;
        }

        public TypeKind Kind { get; }
        public string? Name { get; }
        public string? Version { get; }
        public TypeSpec? ElementType { get; }
        public TypeSpec? KeyType { get; }
        public TypeSpec? ValueType { get; }
        public TypeSpec? UnderlyingType { get; }
        public bool Nullable { get; }

        public bool IsAllowedMapKey() =>
            Kind == TypeKind.Scalar
            && !Nullable
            && ScalarTypeHelper.IsMapKeyScalar(Name ?? string.Empty);

        public static TypeSpec Invalid => new(TypeKind.Invalid);
    }
}
