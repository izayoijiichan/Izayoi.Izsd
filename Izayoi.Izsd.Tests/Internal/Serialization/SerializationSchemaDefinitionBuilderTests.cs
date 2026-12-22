namespace Izayoi.Izsd.Internal.Serialization.Tests;

using Izayoi.Izsd.Internal.Serialization;
using Izayoi.Izsd.Serialization;
using Izayoi.Izsd.Serialization.Attributes;
using Izayoi.Izsd.Tests.TestModels;
using System.Text.Json;
using System.Text.Json.Serialization;

public class SerializationSchemaDefinitionBuilderTests
{
    [Test]
    public async Task BuildFields_applies_field_name_precedence_and_filters_ignored_properties()
    {
        SerializationSchemaDefinitionBuilder builder = new(new IzsdSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        List<SerializationFieldDefinition> fields = builder.BuildFields(typeof(BuilderModel), BuildType);

        await Assert.That(fields.Count).IsEqualTo(7);
        await Assert.That(fields[0].Name).IsEqualTo("explicit_name");
        await Assert.That(fields[1].Name).IsEqualTo("json_name");
        await Assert.That(fields[2].Name).IsEqualTo("camelCaseName");
        await Assert.That(fields[3].Name).IsEqualTo("requiredItems");
        await Assert.That(fields[4].Name).IsEqualTo("optionalItems");
        await Assert.That(fields[5].Name).IsEqualTo("optionalScores");
        await Assert.That(fields[6].Name).IsEqualTo("optionalContact");
        await Assert.That(fields.Any(field => field.PropertyInfo.Name == nameof(BuilderModel.Ignored))).IsFalse();
        await Assert.That(fields.Any(field => field.PropertyInfo.GetIndexParameters().Length != 0)).IsFalse();
    }

    [Test]
    public async Task BuildFields_wraps_nullable_collection_expressions_but_not_non_nullable_collections()
    {
        SerializationSchemaDefinitionBuilder builder = new(new IzsdSerializerOptions());

        List<SerializationFieldDefinition> fields = builder.BuildFields(typeof(BuilderModel), BuildType);
        SerializationFieldDefinition requiredItems = fields.Single(field => field.PropertyInfo.Name == nameof(BuilderModel.RequiredItems));
        SerializationFieldDefinition optionalItems = fields.Single(field => field.PropertyInfo.Name == nameof(BuilderModel.OptionalItems));
        SerializationFieldDefinition optionalScores = fields.Single(field => field.PropertyInfo.Name == nameof(BuilderModel.OptionalScores));
        SerializationFieldDefinition optionalContact = fields.Single(field => field.PropertyInfo.Name == nameof(BuilderModel.OptionalContact));

        await Assert.That(requiredItems.TypeExpression).IsTypeOf<SerializationArrayType>();
        await Assert.That(optionalItems.TypeExpression).IsTypeOf<SerializationNullableType>();
        await Assert.That(((SerializationNullableType)optionalItems.TypeExpression).UnderlyingType).IsTypeOf<SerializationArrayType>();
        await Assert.That(SerializationSchemaDefinitionBuilder.IsNullableAttribute(optionalItems.PropertyInfo)).IsTrue();
        await Assert.That(SerializationSchemaDefinitionBuilder.IsNullableAttribute(requiredItems.PropertyInfo)).IsFalse();
        await Assert.That(optionalScores.TypeExpression).IsTypeOf<SerializationNullableType>();
        await Assert.That(((SerializationNullableType)optionalScores.TypeExpression).UnderlyingType).IsTypeOf<SerializationMapType>();
        await Assert.That(optionalContact.TypeExpression).IsTypeOf<SerializationNullableType>();
        await Assert.That(((SerializationNullableType)optionalContact.TypeExpression).UnderlyingType).IsTypeOf<SerializationReferenceType>();
    }

    private static SerializationTypeExpression BuildType(Type declaredType, System.Reflection.PropertyInfo property) =>
        declaredType == typeof(List<string>)
            ? new SerializationArrayType(new SerializationScalarType(IzsdConstants.ScalarType.String, nullable: false))
            : ClrTypeReflection.GetDictionaryArguments(declaredType) is not null
                ? new SerializationMapType(
                    new SerializationScalarType(IzsdConstants.ScalarType.UInt32, nullable: false),
                    new SerializationScalarType(IzsdConstants.ScalarType.String, nullable: false))
                : declaredType == typeof(Contact)
                    ? new SerializationReferenceType("contact", "1.0.0")
                    : new SerializationScalarType(IzsdConstants.ScalarType.String, nullable: false);

    private sealed class BuilderModel
    {
        [IzsdProperty("explicit_name")]
        [JsonPropertyName("json_attribute_name")]
        public string ExplicitName { get; set; } = string.Empty;

        [JsonPropertyName("json_name")]
        public string JsonNamedProperty { get; set; } = string.Empty;

        public string CamelCaseName { get; set; } = string.Empty;

        [JsonIgnore]
        public string Ignored { get; set; } = string.Empty;

        public List<string> RequiredItems { get; set; } = [];

        public List<string>? OptionalItems { get; set; }

        public Dictionary<uint, string>? OptionalScores { get; set; }

        public Contact? OptionalContact { get; set; }

        public string this[int index]
        {
            get => index.ToString();
            set { }
        }
    }
}
