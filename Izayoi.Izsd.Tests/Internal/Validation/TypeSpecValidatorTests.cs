namespace Izayoi.Izsd.Internal.Validation.Tests;

using Izayoi.Izsd.Internal.Types;
using Izayoi.Izsd.Internal.Validation;
using Izayoi.Izsd.Validation;

public class TypeSpecValidatorTests
{
    [Test]
    public async Task Validate_accepts_known_scalars_and_defined_nested_references()
    {
        Dictionary<(string Id, string Version), SchemaDefinition> schemas = new()
        {
            [("person", "1.0.0")] = CreateSchema(
                "person",
                new FieldDefinition("name", new TypeSpec(TypeKind.Scalar, IzsdConstants.ScalarType.String)),
                new FieldDefinition(
                    "contacts",
                    new TypeSpec(
                        TypeKind.Nullable,
                        underlyingType: new TypeSpec(
                            TypeKind.Array,
                            elementType: new TypeSpec(TypeKind.Reference, "contact", "1.0.0"))))),
            [("contact", "1.0.0")] = CreateSchema(
                "contact",
                new FieldDefinition("value", new TypeSpec(TypeKind.Scalar, IzsdConstants.ScalarType.String)))
        };

        IReadOnlyList<IzsdValidationIssue> issues = TypeSpecValidator.Validate(schemas);

        await Assert.That(issues.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Validate_warns_for_unknown_scalar_and_identifies_schema_and_field()
    {
        Dictionary<(string Id, string Version), SchemaDefinition> schemas = new()
        {
            [("person", "1.0.0")] = CreateSchema(
                "person",
                new FieldDefinition("amount", new TypeSpec(TypeKind.Scalar, "decimal128")))
        };

        IReadOnlyList<IzsdValidationIssue> issues = TypeSpecValidator.Validate(schemas);

        await Assert.That(issues.Count).IsEqualTo(1);
        await Assert.That(issues[0].Severity).IsEqualTo(IzsdValidationSeverity.Warning);
        await Assert.That(issues[0].Path).IsEqualTo("schema 'person' version '1.0.0', field 'amount'");
        await Assert.That(issues[0].Message).Contains("decimal128");
    }

    [Test]
    public async Task Validate_reports_invalid_reference_version_and_undefined_type()
    {
        Dictionary<(string Id, string Version), SchemaDefinition> schemas = new()
        {
            [("person", "1.0.0")] = CreateSchema(
                "person",
                new FieldDefinition("detail", new TypeSpec(TypeKind.Reference, "missing", "1.01.0")))
        };

        IReadOnlyList<IzsdValidationIssue> issues = TypeSpecValidator.Validate(schemas);

        await Assert.That(issues.Count).IsEqualTo(2);
        await Assert.That(issues.All(issue => issue.Severity == IzsdValidationSeverity.Error)).IsTrue();
        await Assert.That(issues.All(issue => issue.Path == "schema 'person' version '1.0.0', field 'detail'")).IsTrue();
        await Assert.That(issues.Any(issue => issue.Message.Contains("MAJOR.MINOR.PATCH"))).IsTrue();
        await Assert.That(issues.Any(issue => issue.Message.Contains("Referenced type 'missing'"))).IsTrue();
    }

    [Test]
    public async Task Validate_recursively_checks_map_value_and_rejects_nullable_map_key()
    {
        TypeSpec mapType = new(
            TypeKind.Map,
            keyType: new TypeSpec(TypeKind.Scalar, IzsdConstants.ScalarType.String, nullable: true),
            valueType: new TypeSpec(
                TypeKind.Nullable,
                underlyingType: new TypeSpec(TypeKind.Scalar, "decimal128")));
        Dictionary<(string Id, string Version), SchemaDefinition> schemas = new()
        {
            [("person", "1.0.0")] = CreateSchema("person", new FieldDefinition("metadata", mapType))
        };

        IReadOnlyList<IzsdValidationIssue> issues = TypeSpecValidator.Validate(schemas);

        await Assert.That(issues.Count).IsEqualTo(2);
        await Assert.That(issues.Any(issue => issue.Severity == IzsdValidationSeverity.Error
            && issue.Message.Contains("Map keys must use"))).IsTrue();
        await Assert.That(issues.Any(issue => issue.Severity == IzsdValidationSeverity.Warning
            && issue.Message.Contains("decimal128"))).IsTrue();
        await Assert.That(issues.All(issue => issue.Path == "schema 'person' version '1.0.0', field 'metadata'")).IsTrue();
    }

    private static SchemaDefinition CreateSchema(string id, params FieldDefinition[] fields) =>
        new(id, "1.0.0", fields);
}
