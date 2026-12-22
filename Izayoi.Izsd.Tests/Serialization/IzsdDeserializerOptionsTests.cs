namespace Izayoi.Izsd.Serialization.Tests;

using Izayoi.Izsd.Serialization;
using Izayoi.Izsd.Tests.TestModels;
using System.Text.Json;

public class IzsdDeserializerOptionsTests
{
    [Test]
    public async Task PropertyNameCaseInsensitive_defaults_to_true()
    {
        IzsdDeserializerOptions options = new IzsdDeserializerOptions();

        await Assert.That(options.PropertyNameCaseInsensitive).IsTrue();
    }

    [Test]
    public async Task Deserialize_respects_maximum_document_depth()
    {
        const string document = "[[\"IZSD\",\"1.0.0\"],[\"ref\",\"com.example.SimplePerson\",\"1.0.0\"],[[\"com.example.SimplePerson\",\"1.0.0\",[[\"id\",\"u32\"],[\"name\",\"str\"]]]],[7,\"Sarah\"]]";
        IzsdDeserializerOptions options = new IzsdDeserializerOptions { MaxDepth = 2 };

        Assert.Throws<IzsdFormatException>(() => IzsdDeserializer.Deserialize<SimplePerson>(document, options));
    }

    [Test]
    public async Task Deserialize_uses_property_naming_policy_from_options()
    {
        const string document = "[[\"IZSD\",\"1.0.0\"],[\"ref\",\"com.example.SimplePerson\",\"1.0.0\"],[[\"com.example.SimplePerson\",\"1.0.0\",[[\"id\",\"u32\"],[\"name\",\"str\"]]]],[7,\"Sarah\"]]";
        IzsdDeserializerOptions options = new IzsdDeserializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        SimplePerson? person = IzsdDeserializer.Deserialize<SimplePerson>(document, options);

        await Assert.That(person).IsNotNull();
        await Assert.That(person!.Id).IsEqualTo(7u);
        await Assert.That(person.Name).IsEqualTo("Sarah");
    }

    [Test]
    public async Task Deserialize_uses_case_insensitive_property_matching_when_enabled()
    {
        const string document = "[[\"IZSD\",\"1.0.0\"],[\"ref\",\"com.example.SimplePerson\",\"1.0.0\"],[[\"com.example.SimplePerson\",\"1.0.0\",[[\"ID\",\"u32\"],[\"NAME\",\"str\"]]]],[7,\"Sarah\"]]";
        IzsdDeserializerOptions options = new IzsdDeserializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        SimplePerson? person = IzsdDeserializer.Deserialize<SimplePerson>(document, options);

        await Assert.That(person).IsNotNull();
        await Assert.That(person!.Id).IsEqualTo(7u);
        await Assert.That(person.Name).IsEqualTo("Sarah");
    }

}
