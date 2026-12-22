namespace Izayoi.Izsd.Internal.Types.Tests;

using Izayoi.Izsd.Internal.Types;
using Izayoi.Izsd.Validation;

public class TypeSpecTests
{
    [Test]
    public async Task IsAllowedMapKey_accepts_non_nullable_string_boolean_and_integer_scalars()
    {
        TypeSpec[] allowedTypes =
        [
            new(TypeKind.Scalar, IzsdConstants.ScalarType.String),
            new(TypeKind.Scalar, IzsdConstants.ScalarType.Boolean),
            new(TypeKind.Scalar, IzsdConstants.ScalarType.Int8),
            new(TypeKind.Scalar, IzsdConstants.ScalarType.UInt16),
            new(TypeKind.Scalar, IzsdConstants.ScalarType.Int32),
            new(TypeKind.Scalar, IzsdConstants.ScalarType.UInt64)
        ];

        foreach (TypeSpec type in allowedTypes)
        {
            await Assert.That(type.IsAllowedMapKey()).IsTrue();
        }
    }

    [Test]
    public async Task IsAllowedMapKey_rejects_nullable_and_non_key_types()
    {
        TypeSpec[] disallowedTypes =
        [
            new(TypeKind.Scalar, IzsdConstants.ScalarType.String, nullable: true),
            new(TypeKind.Scalar, IzsdConstants.ScalarType.Float32),
            new(TypeKind.Scalar, "u7"),
            new(TypeKind.Reference, "record", "1.0.0"),
            new(TypeKind.Array, elementType: new(TypeKind.Scalar, IzsdConstants.ScalarType.String)),
            new(TypeKind.Map),
            TypeSpec.Invalid
        ];

        foreach (TypeSpec type in disallowedTypes)
        {
            await Assert.That(type.IsAllowedMapKey()).IsFalse();
        }
    }

}
