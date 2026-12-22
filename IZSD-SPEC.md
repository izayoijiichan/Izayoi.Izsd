# IZSD 1.0 Specification

## Positioning

A schema is an ordered definition of field names and field types corresponding to a data identifier and data version.

A record is an array that, according to a schema, arranges the value of each field in definition order.

IZSD is a data format that presents the schema first and does not repeat field names within records. When handling many records that follow the same schema, the schema description can be shared, eliminating the need to include field names in each record. This reduces the data size and is especially effective.

## Examples

### Single Record

```json
[
  ["IZSD", "1.0.0"],
  ["ref", "com.example.Person", "1.0.0"],
  [
    ["com.example.Person", "1.0.0", [
      ["id", "u32"],
      ["name", "str"],
      ["age", "i32?"]
    ]]
  ],
  [123, "Ingrid", 18]
]
```

### Multiple Records

```json
[
  ["IZSD", "1.0.0"],
  ["array", ["ref", "com.example.Person", "1.0.0"]],
  [
    ["com.example.Person", "1.0.0", [
      ["id", "u32"],
      ["name", "str"],
      ["age", "i32?"],
      ["languages", ["array", "str"]],
      ["contacts", ["array", ["ref", "com.example.Contact", "1.0.0"]]],
      ["options", ["array?", "str"]]
    ]],
    ["com.example.Contact", "1.0.0", [
      ["type", "str"],
      ["value", "str"]
    ]]
  ],
  [
    [123, "Ingrid", 18, ["sv", "en"], [["email", "ingrid@example.com"], ["phone", "(555) 123-4567"]], ["option1"]],
    [124, "Zeke", 19, ["en"], [["phone", "(555) 124-0000"]], null],
    [125, "Sarah", null, ["en", "ja"], [["email", "sarah@example.com"]], ["option1", "option2"]],
    [126, "David", null, [], [], null]
  ]
]
```

## Document Structure

An IZSD document in file format version 1 must be parseable as valid JSON. However, not every valid JSON document is valid as IZSD: it must also satisfy the IZSD schema and record constraints.

Whitespace and line breaks follow JSON rules and may be omitted. String escaping also follows JSON rules. When an IZSD document is stored or transmitted as a byte sequence, it must be encoded in UTF-8 without a BOM (byte order mark). A UTF-8 BOM (`EF BB BF`) must not be placed at the beginning of the document.

Omission of array elements to represent `null` (such as `[,,]`) is invalid JSON and is therefore not permitted. Use an explicit `null`.

A trailing comma at the end of an array is not permitted. This is being considered for allowance in specifications from 1.1 onward.

### Document Array

The entire document is represented as a JSON array whose elements appear in the following order.

```text
[
  File format type,
  Root type,
  Schema array,
  Root value
]
```

### File Format Type

The file format type is represented as a two-element array containing the file format identifier and version in that order. The current format is `["IZSD", "1.0.0"]`.

```text
[File format identifier, File format version]
```

### Root Type

For a single record, the root type is a data type reference. For an array of records, it is an array type whose element type is that reference. Only the following two forms may be specified for the root type: nullable types and multidimensional arrays are not permitted.

```text
Single record: ["ref", Data identifier, Data version]
Multiple records: ["array", ["ref", Data identifier, Data version]]
```

For a single record in the `com.example.Person` schema, specify `["ref", "com.example.Person", "1.0.0"]`; for multiple records, specify `["array", ["ref", "com.example.Person", "1.0.0"]]`.

### Schema Array

The schema array contains the root type and the schemas required by all of its references. Each schema consists of a data identifier, a data version, and an array of field definitions.

```text
[
  [Data identifier, Data version, Field definition array],
  ...
]
```

### Root Value

The root value is the fourth element of the document array, and its structure is determined by the root type.

- For a **single record**, the root value is an array containing values in the schema's field order (for example, `[123, "Ingrid", 18]`).
- For **multiple records**, the root value is an array of records. Each record is represented as an array containing values in the schema's field order (for example, `[[123, "Ingrid", 18], [124, "Zeke", 19]]`).

For multiple records, the outer array groups the records, and each inner array represents the field values of a record. An empty record and an empty record array are both represented in JSON as `[]`; their meanings are distinguished by the root type.

## Schemas and Records

A schema and field definitions have the following respective forms.

```text
[Data identifier, Data version, Field definition array]
[Field name, Field type]
```

- Use a namespace-qualified name, such as `"com.example.Person"`, for the data identifier.
- The combination of data identifier and data version identifies one schema, and the same combination must not appear more than once in a document.
- The format does not prescribe capitalization or word separators in field names, but camelCase is recommended for interoperability and readability.
- A record is an array of values; each value position corresponds to the order of field definitions in the schema. The number of elements must match the number of fields.
- Readers must check the file format version and verify the consistency of the schema and records corresponding to the data identifier and data version.

### Versioning

The second element of the file format type and the data version are each represented as independent semantic-version strings. Examples are `"1.0.0"`.

- MAJOR is used for incompatible changes, MINOR for backward-compatible feature additions, and PATCH for backward-compatible fixes.
- Update the data version of a schema when fields are added to, removed from, or reordered within it, or when a field type changes.
- When the data version of a referenced schema changes, the referencing schema also changes, so update the data version of the referencing schema.
- Until compatibility rules between versions are defined, MAJOR version updates are safe for schema field additions, removals, reordering, and type changes. Do not determine readability based only on the version; also validate the schema.

## Field Types

### Supported Types

IZSD supports the scalar, array, and map types listed below. A scalar type can allow `null` by appending `?` to the type name. Enum types are represented as integer or string types as shown in the table. Representative examples are shown in the CLR type column for array and map types.

| IZSD Type | CLR Type / Value Representation |
| --- | --- |
| `str` | `string` |
| `bool` | `bool` |
| `u8`, `i8`, `u16`, `i16`, `u32`, `i32`, `u64`, `i64` | `byte`, `sbyte`, `ushort`, `short`, `uint`, `int`, `ulong`, `long` |
| `f32`, `f64` | `float`, `double` |
| `decimal` | `decimal` |
| `guid` | `Guid` |
| `date`, `time`, `datedime`, `datetimeoffset`, `timespan` | See details for date, time, and duration types |
| `array` | `List<T>` |
| `map` | `Dictionary<TKey, TValue>` |

### Nullability

`null` is specified explicitly as a value and is distinct from omission of a field value. For example, for the two-field record `["Sarah", null]`, the record is valid if the second field type allows `null`, but `["Sarah"]` is invalid because the element count does not match.

A scalar type indicates nullability by appending `?` to the type name (for example, `"str?"` or `"i32?"`). For reference, array, and map types, the respective constructor names are `"ref?"`, `"array?"`, and `"map?"`. For example, `["array?", "str"]` means an array of strings or `null`; `["array", "str?"]` means an array whose elements may be strings or `null`. `["map?", "str", "u32"]` means a map from strings to integers or `null`, and `["ref?", "com.example.Contact", "1.0.0"]` means the referenced record or `null`. Nullability for enum types is expressed with the underlying type, for example `"u8?"` or `"str?"`.

### String and Boolean Types

`"str"` represents a string, and `"bool"` represents a Boolean value. An empty string and `null` are distinct values.

### Numeric Types

Integer types express signedness and bit width in the type name. The supported types are `"u8"`, `"i8"`, `"u16"`, `"i16"`, `"u32"`, `"i32"`, `"u64"`, and `"i64"`, and they are stored as JSON numbers. Their value ranges follow the ranges of the corresponding .NET integer types.

Floating-point types are represented by `"f32"` (.NET `float`) and `"f64"` (.NET `double`) and are stored as JSON numbers. `"decimal"` represents a decimal number as a JSON number that can be interpreted within the range and precision of .NET `decimal`.

### Enum Types

Enum types do not have a dedicated type form; they are represented by their underlying integer or string type.

- In an underlying-integer representation, enum values are stored as values of the underlying type. For example, an enum with an underlying `byte` type is `"u8"`, and an enum with an underlying `int` type is `"i32"`.
- In a string representation, enum values are stored as strings containing the defined enum names. For example, `RecordStatus.Active` is stored as `"Active"`. The string must match a defined name of the enum type; undefined names and numeric strings are not valid enum names.

For example, to represent `RecordStatus` as a string, define `["status", "str"]` in the schema and store defined enum names such as `"Active"` or `"Draft"` in the record.

- Whether an enum type is output as a string or an underlying integer is determined by the configuration of the data reader and writer. The schema type must match the actual value representation.

### GUID Type

`"guid"` represents a GUID string in the standard hyphenated form (`xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx`) and corresponds to .NET `Guid` in CLR types.

### Date, Time, and Duration Types

`"date"` represents an ISO 8601 date string in `yyyy-MM-dd` format. In CLR, with .NET 10, `IzsdSerializerOptions.DateType` can be used to select `DateOnly` or `DateTime` (the default is `DateOnly`). When `DateTime` is used, the time portion is not stored; on read, it is 00:00 (`Unspecified`).

`"time"` is a time string without an offset, represented by `HH:mm:ss` followed by an optional fractional-second value of 1 to 7 digits (for example, `23:59:59.1234567`). The range is `00:00:00` or later and below `24:00:00`. In CLR, with .NET 10, `IzsdSerializerOptions.TimeType` can be used to select `TimeOnly` or `DateTime` (the default is `TimeOnly`). When `DateTime` is used, the date portion and `Kind` are not stored during serialization; on read, the date is `0001-01-01` and `Kind` is `Unspecified`.

`"datedime"` represents a date and time string in `yyyy-MM-ddTHH:mm:ss` format, optionally followed by 1 to 7 fractional-second digits and an optional `Z` or `±HH:mm` UTC offset. In CLR, applying `[IzsdDateTime]` to `DateTime` or `DateTime?` outputs this type. The attribute may also be applied to array elements or map values and cannot be combined with `[IzsdDate]` or `[IzsdTime]`. `DateTimeKind.Unspecified` is stored without an offset, `Utc` as `Z`, and `Local` with the local offset. Reading an offset-bearing string into `DateTime` converts it to local time, so the original clock display or offset is not preserved across different time zones. Use `datetimeoffset` if the offset itself must be preserved.

`"datetimeoffset"` is an ISO 8601 date-time string that includes an explicit UTC offset and corresponds to .NET `DateTimeOffset` in CLR.

`"timespan"` is a string representing a duration and corresponds to CLR `TimeSpan`. The value must use the canonical standard `c` format of `TimeSpan` in the .NET invariant culture: `[-][days.]hh:mm:ss[.fffffff]`. Days are output only if nonzero, and fractional seconds are output only if nonzero (for example, `00:00:00`, `1.02:03:04.0000001`, `-00:00:00.0000001`). Negative durations and durations of 24 hours or more are supported; the range and precision follow .NET `TimeSpan`. Unlike `time`, it represents a duration.

`DateOnly` and `TimeOnly` are available in .NET 6 and later. The current library targets .NET 10 and netstandard2.1. In a netstandard2.1 assembly, use `DateTime` on .NET 6 or later and in Unity. For Unity, place an assembly built for netstandard2.1 together with dependent assemblies such as `System.Text.Json`.

If both `DateType` and `TimeType` are `DateTime`, a `DateTime` without attributes is treated as `date`. Use `[IzsdDate]` to specify a date and `[IzsdTime]` to specify a time. Each attribute is valid only when `DateType` or `TimeType`, respectively, is `DateTime`, and may be applied to `DateTime?`, array elements, and map values. Both attributes cannot be specified on the same property. If `DateType` is `DateOnly` and `TimeType` is `DateTime`, a `DateTime` without attributes is treated as `time`. Attributes are used to determine the type during serialization; deserialization follows the schema and target CLR type.

### Data Type References

```text
["ref", Data identifier, Data version]
["ref?", Data identifier, Data version]
```

The referenced schema must be included in the document. The value is represented as a record array ordered according to the fields of the referenced schema. The referenced data version is also explicit. `"ref"` requires the referenced record and does not allow `null`. `"ref?"` represents the referenced record or `null`, allowing `null` at the corresponding value position.

### Array Type

```text
["array", Element type]
```

Each array element follows the specified type. Arrays of primitive types or reference types can be represented, and an empty array `[]` is also valid. Multidimensional arrays can be represented by specifying another array as the element type.

When the array itself may be `null`, specify `"array?"` and use `["array?", Element type]`. Conversely, when individual array elements may be `null`, make the element type nullable. For example, `["array?", "str"]` is an array of strings or `null`, and `["array", "str?"]` is an array whose elements may be strings or `null`.

### Map Type

```text
Type: ["map", Key type, Value type]
Nullable type: ["map?", Key type, Value type]
Value: [[Key, Value], ...] or null (for map?)
```

- In v1, key types are limited to integers, strings, and Booleans; `null` is not permitted. Floating-point types, reference types, array types, and map types cannot be used as keys.
- The value may be any IZSD type, including reference types and array types.
- Maps are represented as arrays of key-value pairs, including maps with string keys. An empty map is represented by `[]`. For example, `[[1, "gold"], [2, "silver"]]` of type `["map", "u32", "str"]` represents a map from integer keys to string values.
- Pair order has no meaning. Duplicate keys within the same map are prohibited.
- Key equality is determined for integers by numeric value, for strings by the decoded string, and for Booleans by value. Strings are not Unicode-normalized.

## Open Issues

- Whether document comments are permitted and their notation.
- Detailed constraints for strings and other types.
- Detailed constraints for nullable nesting and duplicate specifications, array omission notation, and similar cases.
- The strict syntax of namespace-qualified identifiers and the handling of semantic-version prerelease and build metadata.
- Schema matching and compatibility rules between different data versions, including reading older data, field defaults, and handling field addition, removal, and type changes.
- Whether to adopt aliases for type names and field names. A proposed approach of recording old names in a new reader-side schema was considered but has not been adopted.
- Whether to adopt recursive types, general union types, logical types, and similar constructs.
- Detailed JSON constraints and methods for schema validation and normalization.
