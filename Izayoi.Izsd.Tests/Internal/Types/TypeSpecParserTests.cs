namespace Izayoi.Izsd.Internal.Types.Tests;

using Izayoi.Izsd.Internal.Types;
using Izayoi.Izsd.Validation;
using System.Text.Json;

public class TypeSpecParserTests
{
    [Test]
    public async Task Parse_reads_scalar_and_nullable_scalar_expressions()
    {
        TypeSpecParser.ParseResult scalar = Parse("\"str\"");
        TypeSpecParser.ParseResult nullableScalar = Parse("\"u32?\"");

        await Assert.That(scalar.Issues.Count).IsEqualTo(0);
        await Assert.That(scalar.Type.Kind).IsEqualTo(TypeKind.Scalar);
        await Assert.That(scalar.Type.Name).IsEqualTo(IzsdConstants.ScalarType.String);
        await Assert.That(scalar.Type.Nullable).IsFalse();
        await Assert.That(nullableScalar.Issues.Count).IsEqualTo(0);
        await Assert.That(nullableScalar.Type.Name).IsEqualTo(IzsdConstants.ScalarType.UInt32);
        await Assert.That(nullableScalar.Type.Nullable).IsTrue();
    }

    [Test]
    public async Task Parse_reads_nullable_array_and_map_constructors()
    {
        TypeSpecParser.ParseResult nullableArray = Parse("[\"array?\",\"str\"]");
        TypeSpecParser.ParseResult nullableElements = Parse("[\"array\",\"str?\"]");
        TypeSpecParser.ParseResult nullableMap = Parse("[\"map?\",\"str\",\"u32\"]");
        TypeSpecParser.ParseResult nullableReference = Parse("[\"ref?\",\"contact\",\"1.0.0\"]");

        await Assert.That(nullableArray.Issues.Count).IsEqualTo(0);
        await Assert.That(nullableArray.Type.Kind).IsEqualTo(TypeKind.Nullable);
        await Assert.That(nullableArray.Type.UnderlyingType!.Kind).IsEqualTo(TypeKind.Array);
        await Assert.That(nullableArray.Type.UnderlyingType.ElementType!.Nullable).IsFalse();
        await Assert.That(nullableElements.Issues.Count).IsEqualTo(0);
        await Assert.That(nullableElements.Type.Kind).IsEqualTo(TypeKind.Array);
        await Assert.That(nullableElements.Type.ElementType!.Nullable).IsTrue();
        await Assert.That(nullableMap.Issues.Count).IsEqualTo(0);
        await Assert.That(nullableMap.Type.Kind).IsEqualTo(TypeKind.Nullable);
        await Assert.That(nullableMap.Type.UnderlyingType!.Kind).IsEqualTo(TypeKind.Map);
        await Assert.That(nullableMap.Type.UnderlyingType.KeyType!.Name).IsEqualTo(IzsdConstants.ScalarType.String);
        await Assert.That(nullableMap.Type.UnderlyingType.ValueType!.Name).IsEqualTo(IzsdConstants.ScalarType.UInt32);
        await Assert.That(nullableReference.Issues.Count).IsEqualTo(0);
        await Assert.That(nullableReference.Type.Kind).IsEqualTo(TypeKind.Nullable);
        await Assert.That(nullableReference.Type.UnderlyingType!.Kind).IsEqualTo(TypeKind.Reference);
        await Assert.That(nullableReference.Type.UnderlyingType.Name).IsEqualTo("contact");
    }

    [Test]
    public async Task Parse_reads_nested_compound_type_expressions()
    {
        TypeSpecParser.ParseResult result = Parse("[\"map\",\"str\",[\"array\",[\"ref\",\"contact\",\"1.0.0\"]]]");
        TypeSpec type = result.Type;

        await Assert.That(result.Issues.Count).IsEqualTo(0);
        await Assert.That(type.Kind).IsEqualTo(TypeKind.Map);
        await Assert.That(type.KeyType!.Name).IsEqualTo(IzsdConstants.ScalarType.String);
        await Assert.That(type.ValueType!.Kind).IsEqualTo(TypeKind.Array);
        await Assert.That(type.ValueType.ElementType!.Kind).IsEqualTo(TypeKind.Reference);
        await Assert.That(type.ValueType.ElementType.Name).IsEqualTo("contact");
    }

    [Test]
    public async Task Parse_preserves_unknown_scalar_names_for_caller_policy()
    {
        TypeSpecParser.ParseResult result = Parse("\"customScalar\"");

        await Assert.That(result.Issues.Count).IsEqualTo(0);
        await Assert.That(result.Type.Kind).IsEqualTo(TypeKind.Scalar);
        await Assert.That(result.Type.Name).IsEqualTo("customScalar");
    }

    [Test]
    public async Task Parse_reports_invalid_expression_shapes_with_paths()
    {
        TypeSpecParser.ParseResult invalidRoot = Parse("42", "$.type");
        TypeSpecParser.ParseResult invalidNested = Parse("[\"array\",[]]", "$.field");
        TypeSpecParser.ParseResult invalidReference = Parse("[\"ref\",42,\"1.0.0\"]", "$.reference");

        await Assert.That(invalidRoot.Type.Kind).IsEqualTo(TypeKind.Invalid);
        await Assert.That(invalidRoot.Issues.Count).IsEqualTo(2);
        await Assert.That(invalidRoot.Issues[0].Path).IsEqualTo("$.type");
        await Assert.That(invalidRoot.Issues[0].Message).IsEqualTo("Expected a JSON array.");
        await Assert.That(invalidRoot.Issues[1].Message).Contains("compound type");
        await Assert.That(invalidNested.Type.Kind).IsEqualTo(TypeKind.Array);
        await Assert.That(invalidNested.Issues.Count).IsEqualTo(1);
        await Assert.That(invalidNested.Issues[0].Path).IsEqualTo("$.field[1]");
        await Assert.That(invalidReference.Type.Kind).IsEqualTo(TypeKind.Invalid);
        await Assert.That(invalidReference.Issues.Count).IsEqualTo(1);
        await Assert.That(invalidReference.Issues[0].Path).IsEqualTo("$.reference[1]");
    }

    [Test]
    public async Task Parse_rejects_empty_scalars_and_unknown_or_malformed_constructors()
    {
        TypeSpecParser.ParseResult emptyScalar = Parse("\"?\"");
        TypeSpecParser.ParseResult unknownConstructor = Parse("[\"tuple\",\"str\"]");
        TypeSpecParser.ParseResult legacyNullable = Parse("[\"nullable\",[\"array\",\"str\"]]");
        TypeSpecParser.ParseResult wrongArity = Parse("[\"array\",\"str\",\"bool\"]");

        await Assert.That(emptyScalar.Issues[0].Message).IsEqualTo("Scalar type name cannot be empty.");
        await Assert.That(unknownConstructor.Issues[0].Message).Contains("tuple");
        await Assert.That(legacyNullable.Type.Kind).IsEqualTo(TypeKind.Invalid);
        await Assert.That(legacyNullable.Issues[0].Message).Contains("nullable");
        await Assert.That(wrongArity.Issues[0].Message).Contains("array");
    }

    private static TypeSpecParser.ParseResult Parse(string json, string path = "$")
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return TypeSpecParser.Parse(document.RootElement, path);
    }
}
