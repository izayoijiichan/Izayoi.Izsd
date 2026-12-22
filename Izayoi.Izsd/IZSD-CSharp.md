# Defining IZSD Schemas in C#

This guide explains how to define IZSD schemas from C# classes and structs and how to read and write IZSD documents. For details about the IZSD document format and types, see the [IZSD 1.0 specification](IZSD-SPEC.en.md).

## Schema Basics

Add the `IzsdSchema` attribute to a model class or struct and specify a data identifier and data version. Public instance properties become schema fields in declaration order. The property names and CLR types determine the field names and IZSD field types.

```csharp
using Izayoi.Izsd.Attributes;

[IzsdSchema("com.example.Person", "1.0.0")]
public class Person
{
    public uint Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? Age { get; set; }
}
```

This model corresponds to a schema with the following field order.

```text
[
  ["com.example.Person", "1.0.0", [
    ["id", "u32"],
    ["name", "str"],
    ["age", "i32?"]
  ]]
]
```

When the version in `IzsdSchema` is omitted, it defaults to `1.0.0`. Update the data version whenever the schema changes, such as when adding, removing, or reordering fields or changing field types.

## Properties and Fields

Public instance properties are added to the schema in CLR declaration order. Public indexers with getters are excluded. Properties that are always ignored with `[JsonIgnore]` are also excluded. During serialization, this order determines both the schema field order and the record value order, so changing the property order also changes the schema. During deserialization, values are assigned to properties that correspond to the schema field names, so the declaration order of C# properties is irrelevant.

By default, the C# property name becomes the field name. Use the `IzsdProperty` attribute to specify the field name explicitly.

```csharp
[IzsdSchema("com.example.Person", "1.0.0")]
public class Person
{
    [IzsdProperty("display_name")]
    public string DisplayName { get; set; } = string.Empty;
}
```

If `IzsdProperty` is not specified, the field name uses the first name applied in this order: `JsonPropertyName`, the serializer option's `PropertyNamingPolicy`, and the C# property name. The default naming convention is camelCase. During deserialization, properties are matched against the schema field names based on attributes and naming conventions, so property declarations do not need to follow the schema order.

## Nested Models

When another model is used as a property, that type must also specify `IzsdSchema`. Referenced schemas are included in the document during serialization.

```csharp
[IzsdSchema("com.example.Person", "1.0.0")]
public class Person
{
    public string Name { get; set; } = string.Empty;
    public List<Contact> Contacts { get; set; } = [];
}

[IzsdSchema("com.example.Contact", "1.0.0")]
public class Contact
{
    public string Type { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}
```

## CLR Types and IZSD Types

The main mappings are as follows.

| C# Type | IZSD Type |
| --- | --- |
| `string`, `bool` | `str`, `bool` |
| `byte`, `sbyte`, `ushort`, `short`, `uint`, `int`, `ulong`, `long` | `u8`, `i8`, `u16`, `i16`, `u32`, `i32`, `u64`, `i64` |
| `float`, `double`, `decimal` | `f32`, `f64`, `decimal` |
| `Guid`, `DateTimeOffset`, `TimeSpan` | `guid`, `datetimeoffset`, `timespan` |
| `DateOnly`, `TimeOnly` (.NET 6 and later) | `date`, `time` |
| `DateTime` | One of `date`, `time`, or `datedime`, determined by settings and attributes |
| Collections such as `List<T>` and `T[]` | `array` |
| `Dictionary<TKey, TValue>` | `map` |
| Another model with `IzsdSchema` | `ref` |
| Enum types | Base integer type; or `str`, depending on settings |

A nullable value type (for example, `int?`) maps to the nullable IZSD type (for example, `i32?`). When Nullable Reference Types are enabled, nullability such as `string?` and `Contact?` is also reflected in the schema. When Nullable Reference Types are disabled, reference-type nullability cannot be determined from compiler metadata. A non-nullable value type cannot be `null`.

The element types of arrays and the value types of maps can also use these types. Map keys must follow IZSD constraints and are limited to integer, string, and Boolean types. Map keys cannot be null.

Enum types are represented by their base integer type by default. Set `IzsdSerializerOptions.WriteEnumsAsStrings` to `true` to represent defined enum names as strings. Use the same setting during serialization and deserialization, and use the schema type that corresponds to the actual value representation.

## Dates and Times

With .NET 6 and later, use `DateOnly` and `TimeOnly` for IZSD `date` and `time`, respectively. To use `DateTime`, select the default interpretation with `IzsdSerializerOptions.DateType` and `TimeType`. Apply the `IzsdDate`, `IzsdTime`, or `IzsdDateTime` attribute to a property to explicitly represent that `DateTime` value as a date, time, or date-time. These attributes can also be applied to array elements or map values. When using attributes, also configure the corresponding option for `DateTime`: `IzsdDate` requires `DateType`, `IzsdTime` requires `TimeType`, and `IzsdDateTime` requires both settings. On netstandard2.1, `DateTime` is used as the CLR representation for dates and times.

```csharp
[IzsdSchema("com.example.TemporalDateRecord", "1.0.0")]
public class TemporalDateRecord
{
    [IzsdDate]
    public DateTime Date { get; set; }

    [IzsdTime]
    public DateTime StartTime { get; set; }

    [IzsdDateTime]
    public DateTime Timestamp { get; set; }
}
```

To use the IzsdDateTime attribute, set both `DateType` and `TimeType` to `DateTime` during serialization.

```csharp
IzsdSerializerOptions options = new IzsdSerializerOptions
{
    DateType = IzsdDateType.DateTime,
    TimeType = IzsdTimeType.DateTime
};

string document = IzsdSerializer.Serialize(new TemporalDateRecord(), options);
```

## Serialization and Deserialization

A single model is serialized as a single record, while a collection is serialized as multiple records. During deserialization, likewise specify the model or collection according to the root type of the document.

```csharp
using Izayoi.Izsd.Serialization;

Person person = new Person
{
    Id = 123,
    Name = "Ingrid",
    Age = 18
};

string singleDocument = IzsdSerializer.Serialize(person);
Person? restoredPerson = IzsdDeserializer.Deserialize<Person>(singleDocument);

List<Person> people = new List<Person> { person };
string collectionDocument = IzsdSerializer.Serialize(people);
List<Person>? restoredPeople = IzsdDeserializer.Deserialize<List<Person>>(collectionDocument);
```

## IzsdSerializerOptions

`IzsdSerializerOptions` is the class that groups serialization settings. It provides the following properties.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Version` | `string` | `"1.0.0"` | The IZSD file-format version to output. |
| `PropertyNamingPolicy` | `JsonNamingPolicy?` | `JsonNamingPolicy.CamelCase` | The JSON naming convention to apply when a name has not been specified by an explicit attribute. By default, C# property names are converted to camelCase. |
| `WriteIndented` | `bool` | `false` | Whether to indent and format the output JSON. |
| `WriteEnumsAsStrings` | `bool` | `false` | Whether to output enum values by their defined names instead of by their underlying integer values. |
| `DateType` | `IzsdDateType` | `DateOnly` on .NET 6 and later; otherwise `DateTime` | The CLR type representing the IZSD date type. |
| `TimeType` | `IzsdTimeType` | `TimeOnly` on .NET 6 and later; otherwise `DateTime` | The CLR type representing the IZSD time type. |

The following example explicitly specifies all settings. Specify the default CLR types for dates and times according to the target framework.

```csharp
using System.Text.Json;
using Izayoi.Izsd.Serialization;

IzsdSerializerOptions options = new IzsdSerializerOptions
{
    Version = "1.0.0",
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    WriteIndented = true,
    WriteEnumsAsStrings = true,
#if NET6_0_OR_GREATER
    DateType = IzsdDateType.DateOnly,
    TimeType = IzsdTimeType.TimeOnly
#else
    DateType = IzsdDateType.DateTime,
    TimeType = IzsdTimeType.DateTime
#endif
};

string document = IzsdSerializer.Serialize(person, options);
```

When explicitly representing a `DateTime` type with the `IzsdDate`, `IzsdTime`, or `IzsdDateTime` attribute, set the corresponding `DateType` or `TimeType` to `DateTime` as well. For `IzsdDateTime`, set both to `DateTime`.

## IzsdDeserializerOptions

`IzsdDeserializerOptions` is the class that groups deserialization settings. It can be used with string, UTF-8 byte array, memory, and stream inputs in the deserialization APIs.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `PropertyNameCaseInsensitive` | `bool` | `true` | Whether to ignore case when matching IZSD field names to CLR property names. |
| `PropertyNamingPolicy` | `JsonNamingPolicy?` | `null` | The naming convention to apply to CLR property names. It is used to match schema field names and select the CLR properties to populate. |
| `MaxDepth` | `int` | `0` (uses the default maximum depth) | The maximum depth allowed for the input document and converted values. `0` uses the standard default value. |

For example, configure a naming convention and maximum depth as follows.

```csharp
using System.Text.Json;
using Izayoi.Izsd.Serialization;

IzsdDeserializerOptions options = new IzsdDeserializerOptions
{
    PropertyNameCaseInsensitive = true,
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    MaxDepth = 128
};

Person? restored = IzsdDeserializer.Deserialize<Person>(document, options);
```

Use `IzsdSerializerOptions` during serialization and `IzsdDeserializerOptions` during deserialization.
