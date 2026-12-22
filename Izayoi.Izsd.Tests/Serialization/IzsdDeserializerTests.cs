namespace Izayoi.Izsd.Serialization.Tests;

using Izayoi.Izsd.Serialization;
using Izayoi.Izsd.Tests.TestModels;
using System.Text;

public class IzsdDeserializerTests
{
    private const string ValidPersonDocument = """
        [
          ["IZSD", "1.0.0"],
          ["array", ["ref", "com.example.Person", "1.0.0"]],
          [
            ["com.example.Person", "1.0.0", [
              ["id", "u32"],
              ["name", "str"],
              ["languages", ["array", "str"]],
              ["contacts", ["array", ["ref", "com.example.Contact", "1.0.0"]]],
              ["options", ["array?", "str"]],
              ["scores", ["map", "u32", "str"]],
              ["status", "str"]
            ]],
            ["com.example.Contact", "1.0.0", [
              ["type", "str"], ["value", "str"]
            ]]
          ],
          [
            [123, "Ingrid", ["sv", "en"], [["email", "ingrid@example.com"], ["phone", "(555) 123-4567"]], ["option1"], [[1, "gold"], [2, "silver"]], "Active"],
            [124, "Zeke", ["en"], [["phone", "(555) 124-0000"]], null, [], "Draft"],
            [125, "Sarah", ["en", "ja"], [["email", "sarah@example.com"]], ["option1", "option2"], [[1, "gold"], [2, "silver"]], "Archived"],
            [126, "David", [], [], null, [], "Draft"]
          ]
        ]
        """;

    [Test]
    public async Task Deserialize_maps_a_single_root_record_to_a_model()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"ref\",\"com.example.SimplePerson\",\"1.0.0\"],[[\"com.example.SimplePerson\",\"1.0.0\",[[\"id\",\"u32\"],[\"name\",\"str\"]]]],[7,\"Sarah\"]]";

        SimplePerson? person = IzsdDeserializer.Deserialize<SimplePerson>(json);

        await Assert.That(person).IsNotNull();
        await Assert.That(person!.Id).IsEqualTo(7u);
        await Assert.That(person.Name).IsEqualTo("Sarah");
    }

    [Test]
    public async Task Deserialize_maps_spec_example_from_string()
    {
        List<Person>? people = IzsdDeserializer.Deserialize<List<Person>>(ValidPersonDocument);

        await Assert.That(people).IsNotNull();
        await Assert.That(people!.Count).IsEqualTo(4);
        await Assert.That(people[0].Id).IsEqualTo(123u);
        await Assert.That(people[0].Name).IsEqualTo("Ingrid");
        await Assert.That(people[0].Contacts.Count).IsEqualTo(2);
        await Assert.That(people[0].Contacts[0].Type).IsEqualTo("email");
        await Assert.That(people[0].Contacts[0].Value).IsEqualTo("ingrid@example.com");
        await Assert.That(people[0].Scores[2]).IsEqualTo("silver");
        await Assert.That(people[0].Status).IsEqualTo(RecordStatus.Active);
    }

    [Test]
    public async Task Deserialize_maps_all_root_records_from_utf8_bytes()
    {
        List<Person>? people = IzsdDeserializer.Deserialize<List<Person>>(Encoding.UTF8.GetBytes(ValidPersonDocument));

        await Assert.That(people).IsNotNull();
        await Assert.That(people!.Count).IsEqualTo(4);
        await Assert.That(people[1].Name).IsEqualTo("Zeke");
        await Assert.That(people[2].Name).IsEqualTo("Sarah");
        await Assert.That(people[3].Name).IsEqualTo("David");
    }

    [Test]
    public async Task Deserialize_maps_all_root_records_from_read_only_memory()
    {
        ReadOnlyMemory<byte> source = Encoding.UTF8.GetBytes(ValidPersonDocument);

        List<Person>? people = IzsdDeserializer.Deserialize<List<Person>>(source);

        await Assert.That(people).IsNotNull();
        await Assert.That(people!.Count).IsEqualTo(4);
        await Assert.That(people[0].Name).IsEqualTo("Ingrid");
    }

    [Test]
    public async Task Deserialize_rejects_bom_in_string_bytes_memory_and_stream()
    {
        byte[] content = Encoding.UTF8.GetBytes(ValidPersonDocument);
        byte[] source = new byte[3 + content.Length];
        source[0] = 0xEF;
        source[1] = 0xBB;
        source[2] = 0xBF;
        content.CopyTo(source, 3);

        IzsdFormatException stringError = Assert.Throws<IzsdFormatException>(() => IzsdDeserializer.Deserialize<List<Person>>("\uFEFF" + ValidPersonDocument));
        IzsdFormatException bytesError = Assert.Throws<IzsdFormatException>(() => IzsdDeserializer.Deserialize<List<Person>>(source));
        IzsdFormatException memoryError = Assert.Throws<IzsdFormatException>(() => IzsdDeserializer.Deserialize<List<Person>>(source.AsMemory()));
        await Assert.That(stringError.InnerException).IsTypeOf<System.Text.Json.JsonException>();
        await Assert.That(bytesError.InnerException).IsTypeOf<System.Text.Json.JsonException>();
        await Assert.That(memoryError.InnerException).IsTypeOf<System.Text.Json.JsonException>();

        using PartialReadStream stream = new PartialReadStream(source, maxReadSize: 1);
        IzsdFormatException? streamError = null;
        try
        {
            await IzsdDeserializer.DeserializeAsync<List<Person>>(stream);
        }
        catch (IzsdFormatException exception)
        {
            streamError = exception;
        }
        await Assert.That(streamError).IsNotNull();
        await Assert.That(streamError!.Message).Contains("BOM");
        await Assert.That(stream.CanRead).IsTrue();
    }

    [Test]
    public async Task Deserialize_preserves_bom_character_inside_string_values()
    {
        string json = "[[\"IZSD\",\"1.0.0\"],[\"ref\",\"com.example.SimplePerson\",\"1.0.0\"],[[\"com.example.SimplePerson\",\"1.0.0\",[[\"id\",\"u32\"],[\"name\",\"str\"]]]],[7,\"\uFEFFSarah\"]]";
        SimplePerson? person = IzsdDeserializer.Deserialize<SimplePerson>(Encoding.UTF8.GetBytes(json));

        await Assert.That(person).IsNotNull();
        await Assert.That(person!.Name).IsEqualTo("\uFEFFSarah");
    }

    [Test]
    public async Task DeserializeAsync_maps_all_root_records_from_stream_and_leaves_stream_open()
    {
        using MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(ValidPersonDocument));

        IReadOnlyList<Person>? people = await IzsdDeserializer.DeserializeAsync<IReadOnlyList<Person>>(stream);

        await Assert.That(people).IsNotNull();
        await Assert.That(people!.Count).IsEqualTo(4);
        await Assert.That(stream.CanRead).IsTrue();
    }

    [Test]
    public async Task DeserializeAsync_reads_streams_that_return_partial_chunks()
    {
        using PartialReadStream stream = new PartialReadStream(Encoding.UTF8.GetBytes(ValidPersonDocument), maxReadSize: 1);

        IReadOnlyList<Person>? people = await IzsdDeserializer.DeserializeAsync<IReadOnlyList<Person>>(stream);

        await Assert.That(people).IsNotNull();
        await Assert.That(people!.Count).IsEqualTo(4);
        await Assert.That(people[1].Name).IsEqualTo("Zeke");
        await Assert.That(people[2].Name).IsEqualTo("Sarah");
        await Assert.That(people[3].Name).IsEqualTo("David");
        await Assert.That(stream.CanRead).IsTrue();
    }

    [Test]
    public async Task DeserializeAsync_rejects_short_documents_and_leaves_stream_open()
    {
        foreach (string source in new[] { "", "[", "[\"" })
        {
            using PartialReadStream stream = new PartialReadStream(Encoding.UTF8.GetBytes(source), maxReadSize: 1);
            IzsdFormatException? error = null;
            try
            {
                await IzsdDeserializer.DeserializeAsync<Person>(stream);
            }
            catch (IzsdFormatException exception)
            {
                error = exception;
            }

            await Assert.That(error).IsNotNull();
            await Assert.That(stream.CanRead).IsTrue();
        }
    }

    [Test]
    public async Task DeserializeAsync_respects_cancellation_and_leaves_stream_open()
    {
        using PartialReadStream stream = new PartialReadStream(Encoding.UTF8.GetBytes(ValidPersonDocument), maxReadSize: 1);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        bool canceled = false;
        try
        {
            await IzsdDeserializer.DeserializeAsync<Person>(stream, cancellationToken: cancellation.Token);
        }
        catch (OperationCanceledException)
        {
            canceled = true;
        }

        await Assert.That(canceled).IsTrue();
        await Assert.That(stream.CanRead).IsTrue();
    }

    [Test]
    public async Task Deserialize_rejects_array_root_for_a_single_record_target()
    {
        IzsdFormatException exception = Assert.Throws<IzsdFormatException>(() => IzsdDeserializer.Deserialize<Person>(ValidPersonDocument));

        await Assert.That(exception.Message).Contains("must be deserialized as a collection");
    }

    [Test]
    public async Task Deserialize_reads_v1_single_record_and_collection_roots()
    {
        const string schemas = "[[\"com.example.SimplePerson\",\"1.0.0\",[[\"id\",\"u32\"],[\"name\",\"str\"]]]]";
        string singleDocument = $"[[\"IZSD\",\"1.0.0\"],[\"ref\",\"com.example.SimplePerson\",\"1.0.0\"],{schemas},[7,\"Sarah\"]]";
        string collectionDocument = $"[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"com.example.SimplePerson\",\"1.0.0\"]],{schemas},[[7,\"Sarah\"],[8,\"James\"]]]";
        string emptyCollectionDocument = $"[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"com.example.SimplePerson\",\"1.0.0\"]],{schemas},[]]";

        SimplePerson? person = IzsdDeserializer.Deserialize<SimplePerson>(singleDocument);
        List<SimplePerson>? people = IzsdDeserializer.Deserialize<List<SimplePerson>>(collectionDocument);
        List<SimplePerson>? empty = IzsdDeserializer.Deserialize<List<SimplePerson>>(emptyCollectionDocument);

        await Assert.That(person).IsNotNull();
        await Assert.That(person!.Id).IsEqualTo(7u);
        await Assert.That(person.Name).IsEqualTo("Sarah");
        await Assert.That(people).IsNotNull();
        await Assert.That(people!.Count).IsEqualTo(2);
        await Assert.That(people[1].Name).IsEqualTo("James");
        await Assert.That(empty).IsNotNull();
        await Assert.That(empty!.Count).IsEqualTo(0);

        IzsdFormatException arrayAsRecord = Assert.Throws<IzsdFormatException>(() => IzsdDeserializer.Deserialize<SimplePerson>(collectionDocument));
        IzsdFormatException recordAsArray = Assert.Throws<IzsdFormatException>(() => IzsdDeserializer.Deserialize<List<SimplePerson>>(singleDocument));
        await Assert.That(arrayAsRecord.Message).Contains("must be deserialized as a collection");
        await Assert.That(recordAsArray.Message).Contains("single record");
    }

    [Test]
    public async Task Deserialize_rejects_documents_that_violate_the_schema()
    {
        const string invalid = "[[\"IZSD\",\"1.0.0\"],[\"ref\",\"person\",\"1.0.0\"],[[\"person\",\"1.0.0\",[[\"name\",\"str\"]]]],[null]]";

        IzsdFormatException exception = Assert.Throws<IzsdFormatException>(() => IzsdDeserializer.Deserialize<NamedRecord>(invalid));

        await Assert.That(exception.Message).Contains("Expected a string value");
    }

    [Test]
    public async Task Deserialize_rejects_unknown_scalar_types_after_validation_warning()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"ref\",\"record\",\"1.0.0\"],[[\"record\",\"1.0.0\",[[\"value\",\"customScalar\"]]]],[123]]";

        IzsdFormatException exception = Assert.Throws<IzsdFormatException>(() => IzsdDeserializer.Deserialize<NamedRecord>(json));

        await Assert.That(exception.Message).Contains("Scalar type 'customScalar' is not supported");
    }

    [Test]
    public async Task Deserialize_maps_schema_names_to_properties_with_izd_field_attribute()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"ref\",\"record\",\"1.0.0\"],[[\"record\",\"1.0.0\",[[\"display_name\",\"str\"]]]],[\"Sarah\"]]";

        AnnotatedRecord? result = IzsdDeserializer.Deserialize<AnnotatedRecord>(json);

        await Assert.That(result).IsNotNull();
        await Assert.That(result!.DisplayName).IsEqualTo("Sarah");
    }

    [Test]
    public async Task Deserialize_checks_declared_schema_metadata()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"ref\",\"other\",\"1.0.0\"],[[\"other\",\"1.0.0\",[[\"name\",\"str\"]]]],[\"Sarah\"]]";

        IzsdFormatException exception = Assert.Throws<IzsdFormatException>(() => IzsdDeserializer.Deserialize<Person>(json));

        await Assert.That(exception.Message).Contains("declares IZSD schema");
    }
}
