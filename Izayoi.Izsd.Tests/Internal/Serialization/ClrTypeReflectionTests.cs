namespace Izayoi.Izsd.Internal.Serialization.Tests;

using Izayoi.Izsd.Internal.Serialization;
using System.Reflection;
using System.Text.Json.Serialization;

public class ClrTypeReflectionTests
{
    [Test]
    public async Task GetPublicModelProperties_excludes_indexers_and_always_ignored_properties_in_declaration_order()
    {
        PropertyInfo[] properties = ClrTypeReflection.GetPublicModelProperties(typeof(ReflectionModel));

        await Assert.That(properties.Length).IsEqualTo(2);
        await Assert.That(properties[0].Name).IsEqualTo(nameof(ReflectionModel.First));
        await Assert.That(properties[1].Name).IsEqualTo(nameof(ReflectionModel.Last));
    }

    [Test]
    public async Task GetEnumerableElementType_handles_arrays_generic_collections_and_strings()
    {
        await Assert.That(ClrTypeReflection.GetEnumerableElementType(typeof(int[]))).IsEqualTo(typeof(int));
        await Assert.That(ClrTypeReflection.GetEnumerableElementType(typeof(List<string>))).IsEqualTo(typeof(string));
        await Assert.That(ClrTypeReflection.GetEnumerableElementType(typeof(string))).IsNull();
        await Assert.That(ClrTypeReflection.GetEnumerableElementType(typeof(int))).IsNull();
    }

    [Test]
    public async Task GetEnumerableElementType_returns_dictionary_entry_type()
    {
        Type? elementType = ClrTypeReflection.GetEnumerableElementType(typeof(Dictionary<string, int>));

        await Assert.That(elementType).IsEqualTo(typeof(KeyValuePair<string, int>));
    }

    [Test]
    public async Task GetDictionaryArguments_finds_dictionary_interfaces_and_returns_null_for_other_types()
    {
        (Type Key, Type Value)? mutableArguments = ClrTypeReflection.GetDictionaryArguments(typeof(Dictionary<string, int>));
        (Type Key, Type Value)? readOnlyArguments = ClrTypeReflection.GetDictionaryArguments(typeof(IReadOnlyDictionary<int, string>));
        (Type Key, Type Value)? noArguments = ClrTypeReflection.GetDictionaryArguments(typeof(List<string>));

        await Assert.That(mutableArguments?.Key).IsEqualTo(typeof(string));
        await Assert.That(mutableArguments?.Value).IsEqualTo(typeof(int));
        await Assert.That(readOnlyArguments?.Key).IsEqualTo(typeof(int));
        await Assert.That(readOnlyArguments?.Value).IsEqualTo(typeof(string));
        await Assert.That(noArguments).IsNull();
    }

    private sealed class ReflectionModel
    {
        public string First { get; set; } = string.Empty;

        [JsonIgnore]
        public string Ignored { get; set; } = string.Empty;

        public string this[int index]
        {
            get => index.ToString();
            set { }
        }

        public string Last { get; set; } = string.Empty;
    }
}
