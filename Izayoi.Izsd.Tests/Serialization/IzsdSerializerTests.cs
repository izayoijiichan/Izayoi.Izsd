namespace Izayoi.Izsd.Serialization.Tests;

using Izayoi.Izsd.Serialization;
using Izayoi.Izsd.Serialization.Attributes;
using Izayoi.Izsd.Tests.TestModels;
using System.Text.Json;

public class IzsdSerializerTests
{
    [Test]
    public async Task Serialize_writes_a_single_model_as_one_root_record()
    {
        string json = IzsdSerializer.Serialize(new SimplePerson { Id = 7, Name = "Sarah" });
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;

        await Assert.That(root[0][0].GetString()).IsEqualTo("IZSD");
        await Assert.That(root[0][1].GetString()).IsEqualTo("1.0.0");
        await Assert.That(root[1][0].GetString()).IsEqualTo("ref");
        await Assert.That(root[1][1].GetString()).IsEqualTo("com.example.SimplePerson");
        await Assert.That(root[2][0][2][0][0].GetString()).IsEqualTo("id");
        await Assert.That(root[2][0][2][1][0].GetString()).IsEqualTo("name");
        await Assert.That(root[3][0].GetUInt32()).IsEqualTo(7u);
        await Assert.That(root[3][1].GetString()).IsEqualTo("Sarah");
    }

    [Test]
    public async Task Serialize_uses_the_typed_root_layout_for_1_0()
    {
        IzsdSerializerOptions options = new() { Version = "1.0.0" };
        string json = IzsdSerializer.Serialize(new SimplePerson { Id = 7, Name = "Sarah" }, options);
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;

        await Assert.That(root.GetArrayLength()).IsEqualTo(4);
        await Assert.That(root[0][0].GetString()).IsEqualTo("IZSD");
        await Assert.That(root[1][0].GetString()).IsEqualTo("ref");
        await Assert.That(root[3][0].GetUInt32()).IsEqualTo(7u);
    }

    [Test]
    public async Task Serialize_writes_collection_root_type_and_an_empty_array_value()
    {
        string json = IzsdSerializer.Serialize(Array.Empty<SimplePerson>());
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;

        await Assert.That(root[1][0].GetString()).IsEqualTo("array");
        await Assert.That(root[1][1][0].GetString()).IsEqualTo("ref");
        await Assert.That(root[1][1][1].GetString()).IsEqualTo("com.example.SimplePerson");
        await Assert.That(root[3].GetArrayLength()).IsEqualTo(0);
    }

    [Test]
    public async Task Serialize_rejects_unsupported_and_invalid_versions()
    {
        foreach (string version in new[] { "1.2.0", "1.10.0", "2.0.0", "0.9.0" })
        {
            IzsdFormatException exception = Assert.Throws<IzsdFormatException>(() =>
                IzsdSerializer.Serialize(new SimplePerson { Id = 7, Name = "Sarah" }, new IzsdSerializerOptions { Version = version }));
            await Assert.That(exception.Message).Contains(version);
            await Assert.That(exception.InnerException is NotSupportedException).IsTrue();
        }

        foreach (string version in new[] { "", "1.1", "1.01.0", "not-a-version" })
        {
            IzsdFormatException exception = Assert.Throws<IzsdFormatException>(() =>
                IzsdSerializer.Serialize(new SimplePerson { Id = 7, Name = "Sarah" }, new IzsdSerializerOptions { Version = version }));
            await Assert.That(exception.InnerException is ArgumentException { ParamName: nameof(IzsdSerializerOptions.Version) }).IsTrue();
        }
    }

    [Test]
    public async Task SerializeToUtf8Bytes_returns_a_utf8_izd_document()
    {
        byte[] bytes = IzsdSerializer.SerializeToUtf8Bytes(new SimplePerson { Id = 8, Name = "James" });
        using JsonDocument document = JsonDocument.Parse(bytes);
        JsonElement root = document.RootElement;

        await Assert.That(bytes[0]).IsEqualTo((byte)'[');
        await Assert.That(root[0][0].GetString()).IsEqualTo("IZSD");
        await Assert.That(root[1][0].GetString()).IsEqualTo("ref");
        await Assert.That(root[3][0].GetUInt32()).IsEqualTo(8u);
        await Assert.That(root[3][1].GetString()).IsEqualTo("James");
    }

    [Test]
    public async Task SerializeAsync_writes_to_stream_without_closing_it()
    {
        using MemoryStream stream = new MemoryStream();
        await IzsdSerializer.SerializeAsync(stream, new SimplePerson { Id = 9, Name = "Sarah" });

        await Assert.That(stream.CanWrite).IsTrue();
        await Assert.That(stream.ToArray()[0]).IsEqualTo((byte)'[');
        stream.Position = 0;
        using JsonDocument document = await JsonDocument.ParseAsync(stream);
        JsonElement root = document.RootElement;

        await Assert.That(root[0][0].GetString()).IsEqualTo("IZSD");
        await Assert.That(root[3][0].GetUInt32()).IsEqualTo(9u);
        await Assert.That(root[3][1].GetString()).IsEqualTo("Sarah");
    }

    [Test]
    public async Task Serialize_uses_json_property_naming_policy_for_schema_fields()
    {
        IzsdSerializerOptions options = new IzsdSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        string json = IzsdSerializer.Serialize(new SimplePerson { Id = 10, Name = "Sarah" }, options);
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;

        await Assert.That(root[2][0][2][0][0].GetString()).IsEqualTo("id");
        await Assert.That(root[2][0][2][1][0].GetString()).IsEqualTo("name");
        await Assert.That(root[3][0].GetUInt32()).IsEqualTo(10u);
        await Assert.That(root[3][1].GetString()).IsEqualTo("Sarah");
    }

    [Test]
    public async Task Serialize_requires_schema_metadata()
    {
        IzsdFormatException exception = Assert.Throws<IzsdFormatException>(() => IzsdSerializer.Serialize(new NamedRecord { Name = "Sarah" }));

        await Assert.That(exception.Message).Contains(nameof(IzsdSchemaAttribute));
        await Assert.That(exception.InnerException is null).IsTrue();
    }

    [Test]
    public async Task Serialize_wraps_root_collection_enumeration_failures()
    {
        InvalidOperationException cause = new InvalidOperationException("Enumeration failed.");

        IEnumerable<SimplePerson> Records()
        {
            yield return new SimplePerson { Id = 1, Name = "Sarah" };
            throw cause;
        }

        IzsdFormatException exception = Assert.Throws<IzsdFormatException>(() => IzsdSerializer.Serialize(Records()));

        await Assert.That(ReferenceEquals(exception.InnerException, cause)).IsTrue();
        await Assert.That(exception.Message).Contains(cause.Message);
    }

    [Test]
    public async Task Serialize_wraps_property_getter_failures()
    {
        IzsdFormatException exception = Assert.Throws<IzsdFormatException>(() => IzsdSerializer.Serialize(new ThrowingRecord()));

        await Assert.That(exception.InnerException is System.Reflection.TargetInvocationException
        {
            InnerException: InvalidOperationException { Message: "Getter failed." }
        }).IsTrue();
    }

    [Test]
    public async Task Serialize_wraps_json_serialization_failures()
    {
        IzsdFormatException exception = Assert.Throws<IzsdFormatException>(() => IzsdSerializer.Serialize(new FloatingPointRecord { Value = double.NaN }));

        await Assert.That(exception.InnerException is ArgumentException).IsTrue();
    }

    [Test]
    public void Serialize_preserves_null_argument_exception()
    {
        Assert.Throws<ArgumentNullException>(() => IzsdSerializer.Serialize<SimplePerson>(null!));
    }

    [IzsdSchema("throwing-record", "1.0.0")]
    private sealed class ThrowingRecord
    {
        public string Value => throw new InvalidOperationException("Getter failed.");
    }

    [IzsdSchema("floating-point-record", "1.0.0")]
    private sealed class FloatingPointRecord
    {
        public double Value { get; set; }
    }
}
