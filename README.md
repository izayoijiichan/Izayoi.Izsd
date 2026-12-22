# IZSD Documentation

## What is IZSD?

IZSD (Izayoi Schema Data) is a data format in which the data structure is defined as a schema first, and records that follow the schema are represented as arrays of values. Each record omits field names and types and instead arranges values according to the order defined by the schema. This eliminates repeated structural information when many records share the same shape, helping reduce the amount of data needed for communication or storage.

## Document Structure

An IZSD document is written in a JSON-like format and consists of an array with the following four elements:

```text
1. File-format identifier and version
2. Root data type (a single record or an array of records)
3. Schema defining the record field names, types, and order
4. Record values that follow the schema
```

The schema contains a data identifier and data version, making the structure of data types referenced within the document explicit. Types can represent scalar types such as strings, booleans, fixed-width integers, and floating-point numbers, as well as arrays, maps, and references to other schemas.

Types clearly distinguish non-null types, without `?`, from nullable types, which include `?`.

IZSD documents (1.0) are based on JSON syntax and can therefore be parsed by a JSON parser. However, valid JSON syntax alone does not make a document valid IZSD. The document format, schema, types, and record values must all conform to the IZSD rules.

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

## Differences from CSV and JSON

| Format | Data representation | Strengths | Caveats |
| --- | --- | --- | --- |
| CSV | Tabular representation using rows and columns | Suitable for exchanging simple, flat tabular data and for manual review | Nested arrays or objects, references, and type or null semantics cannot be expressed in a standard form. |
| JSON | Each record is represented as property-name/value pairs | Readable and flexible for representing hierarchical data | Property names are repeated when many records share the same shape. |
| IZSD | The schema is defined once, and each record is represented as an ordered array of values | Compact representation of large numbers of records with a shared schema and explicit types and structure | The schema is required to understand the meaning of value positions, making the format less convenient for direct editing. |

Unlike CSV, which primarily represents tabular data, IZSD can handle hierarchical data containing arrays, maps, and references. JSON objects include field names in every record, making them easier for people to read and allowing individual records to use different shapes. On the other hand, storing many records with the same schema repeats the field names. IZSD consolidates that information in the schema and represents records as arrays of values, thereby reducing duplication. The drawback is that field positions alone do not convey meaning; IZSD documents must therefore be handled together with their corresponding schema.

## Data Size and Suitable Use Cases

The data-size difference between IZSD and JSON objects varies with the number of records, field-name length, and value content. When compared in compact form without indentation or unnecessary whitespace, size reduction begins to become noticeable at around 10 records, increases as the number of records grows, and can reach approximately 50% in some cases. These figures are only guidelines; actual results depend on the data structure and values. Adding indentation can increase whitespace and line breaks, especially in deeply nested documents, potentially making them larger than compact JSON.

IZSD is suitable for sending, receiving, and storing records that share the same structure. JSON objects may be easier to use when a small number of records are edited or reviewed directly, or when records have substantially different structures.

Use tools that can resolve the schema to display or edit IZSD document contents.

## Detailed Specification

For details about the IZSD document structure and types, see [IZSD-SPEC.md](IZSD-SPEC.md).

___
Last updated: 23 December, 2026  
Editor: Izayoi Jiichan

*Copyright (C) 2026 Izayoi Jiichan. All Rights Reserved.*
