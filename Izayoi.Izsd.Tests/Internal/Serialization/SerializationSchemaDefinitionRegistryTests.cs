namespace Izayoi.Izsd.Internal.Serialization.Tests;

using Izayoi.Izsd.Internal.Serialization;

public class SerializationSchemaDefinitionRegistryTests
{
    [Test]
    public async Task Register_preserves_registration_order_and_supports_key_lookup()
    {
        SerializationSchemaDefinition first = new("first", "1.0.0", typeof(string));
        SerializationSchemaDefinition second = new("second", "1.0.0", typeof(int));
        SerializationSchemaDefinitionRegistry registry = new();

        registry.Register(first);
        registry.Register(second);

        await Assert.That(registry.OrderedSchemas.Count).IsEqualTo(2);
        await Assert.That(registry.OrderedSchemas[0]).IsSameReferenceAs(first);
        await Assert.That(registry.OrderedSchemas[1]).IsSameReferenceAs(second);
        await Assert.That(registry[("first", "1.0.0")]).IsSameReferenceAs(first);
        await Assert.That(registry[("second", "1.0.0")]).IsSameReferenceAs(second);
    }

    [Test]
    public async Task TryGet_reports_missing_keys_without_returning_a_schema()
    {
        SerializationSchemaDefinitionRegistry registry = new();

        bool found = registry.TryGet(("missing", "1.0.0"), out SerializationSchemaDefinition? schema);

        await Assert.That(found).IsFalse();
        await Assert.That(schema).IsNull();
    }

    [Test]
    public async Task Register_rejects_duplicate_keys_without_changing_registration_order()
    {
        SerializationSchemaDefinition original = new("shared", "1.0.0", typeof(string));
        SerializationSchemaDefinition duplicate = new("shared", "1.0.0", typeof(int));
        SerializationSchemaDefinitionRegistry registry = new();
        registry.Register(original);

        Assert.Throws<ArgumentException>(() => registry.Register(duplicate));

        await Assert.That(registry.OrderedSchemas.Count).IsEqualTo(1);
        await Assert.That(registry[("shared", "1.0.0")]).IsSameReferenceAs(original);
    }
}
