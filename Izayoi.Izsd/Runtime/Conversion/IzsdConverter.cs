#nullable enable
namespace Izayoi.Izsd.Conversion
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using Izayoi.Izsd;
    using Izayoi.Izsd.Validation;

    public static class IzsdConverter
    {
        public static string ToJson(string source)
        {
            IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(source);

            IzsdValidationIssue[] errors = issues.Where(issue => issue.Severity == IzsdValidationSeverity.Error).ToArray();

            if (errors.Length > 0)
            {
                throw new FormatException(string.Join(Environment.NewLine, errors.Select(issue => issue.ToString())));
            }

            using JsonDocument document = JsonDocument.Parse(source);

            JsonElement root = document.RootElement;
            JsonElement rootType = root[1];

            Dictionary<(string Id, string Version), JsonElement> schemas = root[2]
                .EnumerateArray()
                .ToDictionary(schema => (schema[0].GetString()!, schema[1].GetString()!));

            bool isCollection = rootType[0].GetString() == IzsdConstants.CompoundType.Array;

            JsonElement reference = isCollection ? rootType[1] : rootType;

            (string Id, string Version) rootKey = (reference[1].GetString()!, reference[2].GetString()!);

            JsonElement schema = schemas[rootKey];

            JsonNode? result;

            if (isCollection)
            {
                JsonArray records = new();
                foreach (JsonElement record in root[3].EnumerateArray())
                {
                    records.Add(ConvertRecord(record, schema, schemas));
                }
                result = records;
            }
            else
            {
                result = ConvertRecord(root[3], schema, schemas);
            }

            return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
        }

        public static string ToIzsd(string source)
        {
            using JsonDocument document = JsonDocument.Parse(source);

            JsonElement root = document.RootElement;

            EnsureUniqueProperties(root, "$");

            bool isCollection = root.ValueKind == JsonValueKind.Array;

            JsonElement[] records = isCollection
                ? root.EnumerateArray().ToArray()
                : new[] { root };

            if (records.Length == 0)
            {
                throw new FormatException("An empty JSON array has no record shape to infer. Provide at least one object.");
            }
            if (records.Any(record => record.ValueKind != JsonValueKind.Object))
            {
                throw new FormatException("The JSON root must be an object or an array of objects.");
            }

            List<SchemaModel> schemas = new List<SchemaModel>();

            SchemaModel rootSchema = BuildSchema("com.izsd.converter.Root", records, schemas, new List<int>());

            JsonArray schemaNodes = new();

            foreach (SchemaModel schema in schemas)
            {
                schemaNodes.Add(schema.ToJson());
            }

            JsonArray data = new();

            foreach (JsonElement record in records)
            {
                data.Add(ConvertRecordToIzsd(record, rootSchema, schemas));
            }

            JsonArray rootType = isCollection
                ? new JsonArray(JsonValue.Create(IzsdConstants.CompoundType.Array), new JsonArray(JsonValue.Create(IzsdConstants.CompoundType.Reference), JsonValue.Create(rootSchema.Id), JsonValue.Create(IzsdConstants.Version.DefaultData)))
                : new JsonArray(JsonValue.Create(IzsdConstants.CompoundType.Reference), JsonValue.Create(rootSchema.Id), JsonValue.Create(IzsdConstants.Version.DefaultData));

            JsonNode? rootData = isCollection ? data : data[0]!.DeepClone();

            JsonArray izsd = new(
                new JsonArray(JsonValue.Create(IzsdConstants.Format.Id), JsonValue.Create(IzsdConstants.Version.DefaultFormat)),
                rootType,
                schemaNodes,
                rootData);

            string result = JsonSerializer.Serialize(izsd, new JsonSerializerOptions { WriteIndented = true });

            IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(result);

            IzsdValidationIssue[] errors = issues.Where(issue => issue.Severity == IzsdValidationSeverity.Error).ToArray();

            if (errors.Length > 0)
            {
                throw new FormatException(string.Join(Environment.NewLine, errors.Select(issue => issue.ToString())));
            }

            return result;
        }

        private static JsonObject ConvertRecord(
            JsonElement record,
            JsonElement schema,
            IReadOnlyDictionary<(string Id, string Version), JsonElement> schemas)
        {
            JsonObject result = new();
            JsonElement[] fields = schema[2].EnumerateArray().ToArray();
            JsonElement[] values = record.EnumerateArray().ToArray();

            for (int index = 0; index < fields.Length; index++)
            {
                result.Add(fields[index][0].GetString()!, ConvertValue(values[index], fields[index][1], schemas));
            }

            return result;
        }

        private static JsonNode? ConvertValue(
            JsonElement value,
            JsonElement type,
            IReadOnlyDictionary<(string Id, string Version), JsonElement> schemas)
        {
            if (value.ValueKind == JsonValueKind.Null)
            {
                return null;
            }

            if (type.ValueKind == JsonValueKind.String)
            {
                return JsonNode.Parse(value.GetRawText());
            }

            string constructor = type[0].GetString()!;

            if (constructor.EndsWith(IzsdConstants.TypeSyntax.NullableSuffix, StringComparison.Ordinal))
            {
                constructor = constructor.Substring(0, constructor.Length - IzsdConstants.TypeSyntax.NullableSuffix.Length);
            }

            switch (constructor)
            {
                case IzsdConstants.CompoundType.Reference:
                    {
                        JsonElement schema = schemas[(type[1].GetString()!, type[2].GetString()!)];
                        return ConvertRecord(value, schema, schemas);
                    }
                case IzsdConstants.CompoundType.Array:
                    {
                        JsonArray array = new();
                        foreach (JsonElement item in value.EnumerateArray())
                        {
                            array.Add(ConvertValue(item, type[1], schemas));
                        }
                        return array;
                    }
                case IzsdConstants.CompoundType.Map:
                    {
                        JsonObject map = new();
                        foreach (JsonElement pair in value.EnumerateArray())
                        {
                            JsonElement[] parts = pair.EnumerateArray().ToArray();
                            string key = parts[0].ValueKind == JsonValueKind.String
                                ? parts[0].GetString()!
                                : parts[0].GetRawText();
                            if (map.ContainsKey(key))
                            {
                                throw new FormatException($"The IZSD map contains duplicate JSON key '{key}'.");
                            }
                            map.Add(key, ConvertValue(parts[1], type[2], schemas));
                        }
                        return map;
                    }
                default:
                    throw new FormatException($"Unsupported IZSD type '{constructor}'.");
            }
        }

        private static SchemaModel BuildSchema(
            string id,
            IReadOnlyList<JsonElement> records,
            List<SchemaModel> schemas,
            List<int> path)
        {
            SchemaModel schema = new SchemaModel(id);

            schemas.Add(schema);

            List<string> fieldNames = new List<string>();

            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);

            foreach (JsonElement record in records)
            {
                foreach (JsonProperty property in record.EnumerateObject())
                {
                    if (seen.Add(property.Name))
                    {
                        fieldNames.Add(property.Name);
                    }
                }
            }

            for (int index = 0; index < fieldNames.Count; index++)
            {
                string name = fieldNames[index];

                List<JsonElement> values = new List<JsonElement>();

                bool nullable = false;

                foreach (JsonElement record in records)
                {
                    if (record.TryGetProperty(name, out JsonElement value))
                    {
                        values.Add(value);
                        nullable |= value.ValueKind == JsonValueKind.Null;
                    }
                    else
                    {
                        nullable = true;
                    }
                }

                List<int> childPath = new List<int>(path) { index };

                JsonNode type = InferType(values, nullable, schemas, childPath);

                schema.Fields.Add(new SchemaField(name, type));
            }
            return schema;
        }

        private static JsonNode InferType(
            IReadOnlyList<JsonElement> values,
            bool nullable,
            List<SchemaModel> schemas,
            List<int> path)
        {
            JsonElement[] nonNull = values.Where(value => value.ValueKind != JsonValueKind.Null).ToArray();

            if (nonNull.Length == 0)
            {
                throw new FormatException("Cannot infer the type of a property containing only null values. Provide at least one non-null value.");
            }

            JsonValueKind kind = nonNull[0].ValueKind;

            if (nonNull.Any(value => !AreCompatibleKinds(kind, value.ValueKind)))
            {
                throw new FormatException("A JSON property contains incompatible value types; convert values to a consistent type first.");
            }

            JsonNode type = kind switch
            {
                JsonValueKind.String => JsonValue.Create(IzsdConstants.ScalarType.String)!,
                JsonValueKind.True or JsonValueKind.False => JsonValue.Create(IzsdConstants.ScalarType.Boolean)!,
                JsonValueKind.Number => JsonValue.Create(InferNumberType(nonNull))!,
                JsonValueKind.Object => InferObjectType(nonNull, schemas, path),
                JsonValueKind.Array => InferArrayType(nonNull, schemas, path),
                _ => throw new FormatException("The JSON contains a value that cannot be represented in IZSD.")
            };

            return NullableType(type, nullable);
        }

        private static JsonNode InferObjectType(JsonElement[] values, List<SchemaModel> schemas, List<int> path)
        {
            List<int> objectPath = new List<int>(path) { 0 };

            SchemaModel schema = BuildSchema(SchemaId(objectPath), values, schemas, objectPath);

            return new JsonArray(JsonValue.Create(IzsdConstants.CompoundType.Reference), JsonValue.Create(schema.Id), JsonValue.Create(IzsdConstants.Version.DefaultData));
        }

        private static JsonNode InferArrayType(JsonElement[] values, List<SchemaModel> schemas, List<int> path)
        {
            JsonElement[] items = values.SelectMany(value => value.EnumerateArray()).ToArray();

            if (items.Length == 0)
            {
                throw new FormatException("Cannot infer the element type of an empty JSON array. Provide at least one representative item.");
            }

            bool nullableElements = items.Any(item => item.ValueKind == JsonValueKind.Null);

            List<int> elementPath = new List<int>(path) { 1 };

            JsonNode elementType = InferType(items, nullableElements, schemas, elementPath);

            return new JsonArray(JsonValue.Create(IzsdConstants.CompoundType.Array), elementType);
        }

        private static bool AreCompatibleKinds(JsonValueKind first, JsonValueKind second) =>
            first == second
            || (first is JsonValueKind.True or JsonValueKind.False)
                && (second is JsonValueKind.True or JsonValueKind.False);

        private static string InferNumberType(JsonElement[] values)
        {
            if (values.All(value => value.TryGetUInt64(out _)))
            {
                return IzsdConstants.ScalarType.UInt64;
            }

            if (values.All(value => value.TryGetInt64(out _)))
            {
                return IzsdConstants.ScalarType.Int64;
            }

            return values.All(value => value.TryGetDecimal(out _))
                ? IzsdConstants.ScalarType.Decimal
                : IzsdConstants.ScalarType.Float64;
        }

        private static JsonNode NullableType(JsonNode type, bool nullable)
        {
            if (!nullable)
            {
                return type;
            }

            if (type is JsonValue scalar)
            {
                string scalarType = scalar.GetValue<string>();
                return JsonValue.Create(scalarType + IzsdConstants.TypeSyntax.NullableSuffix)!;
            }

            JsonArray compound = (JsonArray)type;

            string constructor = compound[0]!.GetValue<string>();

            compound[0] = JsonValue.Create(constructor + IzsdConstants.TypeSyntax.NullableSuffix);

            return compound;
        }

        private static string SchemaId(IReadOnlyList<int> path) =>
            "com.izsd.converter.Root." + string.Join('.', path.Select(index => "F" + index.ToString(CultureInfo.InvariantCulture)));

        private static void EnsureUniqueProperties(JsonElement element, string path)
        {
            if (element.ValueKind == JsonValueKind.Object)
            {
                HashSet<string> names = new(StringComparer.Ordinal);

                foreach (JsonProperty property in element.EnumerateObject())
                {
                    if (!names.Add(property.Name))
                    {
                        throw new FormatException($"Duplicate JSON property '{property.Name}' at {path}.");
                    }
                    EnsureUniqueProperties(property.Value, $"{path}.{property.Name}");
                }
            }
            else if (element.ValueKind == JsonValueKind.Array)
            {
                int index = 0;
                foreach (JsonElement item in element.EnumerateArray())
                {
                    EnsureUniqueProperties(item, $"{path}[{index}]");
                    index++;
                }
            }
        }

        private static JsonArray ConvertRecordToIzsd(JsonElement record, SchemaModel schema, IReadOnlyList<SchemaModel> schemas)
        {
            JsonArray result = new();
            foreach (SchemaField field in schema.Fields)
            {
                result.Add(record.TryGetProperty(field.Name, out JsonElement value)
                    ? ConvertValueToIzsd(value, field.Type, schemas)
                    : null);
            }
            return result;
        }

        private static JsonNode? ConvertValueToIzsd(JsonElement value, JsonNode type, IReadOnlyList<SchemaModel> schemas)
        {
            if (value.ValueKind == JsonValueKind.Null)
            {
                return null;
            }

            if (type is JsonValue scalar)
            {
                return JsonNode.Parse(value.GetRawText());
            }

            JsonArray compound = (JsonArray)type;

            string constructor = compound[0]!.GetValue<string>();

            if (constructor.EndsWith(IzsdConstants.TypeSyntax.NullableSuffix, StringComparison.Ordinal))
            {
                constructor = constructor.Substring(0, constructor.Length - IzsdConstants.TypeSyntax.NullableSuffix.Length);
            }

            switch (constructor)
            {
                case IzsdConstants.CompoundType.Reference:
                    {
                        string id = compound[1]!.GetValue<string>();
                        SchemaModel schema = schemas.Single(item => item.Id == id);
                        return ConvertRecordToIzsd(value, schema, schemas);
                    }
                case IzsdConstants.CompoundType.Array:
                    {
                        JsonArray array = new();
                        foreach (JsonElement item in value.EnumerateArray())
                        {
                            array.Add(ConvertValueToIzsd(item, compound[1]!, schemas));
                        }
                        return array;
                    }
                default:
                    throw new FormatException($"Unsupported inferred IZSD type '{constructor}'.");
            }
        }
    }
}
