#nullable enable
namespace Izayoi.Izsd.Serialization
{
    using Izayoi.Izsd;
    using Izayoi.Izsd.Internal;
    using Izayoi.Izsd.Internal.Serialization;
    using Izayoi.Izsd.Internal.Types;
    using Izayoi.Izsd.Serialization.Attributes;
    using Izayoi.Izsd.Validation;
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Reflection;
    using System.Text;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Text.Json.Serialization;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>Reads IZSD documents and maps their positional records to CLR models.</summary>
    /// <remarks>The target type must match the declared root type: a model for a single-record root or a collection for an array root.</remarks>
    public static class IzsdDeserializer
    {
        /// <summary>Deserializes an IZSD document from a IZSD string.</summary>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> is null.</exception>
        /// <exception cref="ArgumentException">The supplied JSON options are not valid for deserialization.</exception>
        /// <exception cref="IzsdFormatException">The JSON or IZSD document is invalid, or its records cannot be mapped to <typeparamref name="T"/>.</exception>
        /// <exception cref="NotSupportedException">A target type or member has no supported JSON converter.</exception>
        /// <exception cref="InvalidOperationException">The target type's JSON metadata or <paramref name="options"/> configuration is invalid.</exception>
        public static T? Deserialize<T>(
            string source,
            IzsdDeserializerOptions? options = null)
        {
            ThrowHelper.ThrowExceptionIfArgumentIsNull(nameof(source), source);

            try
            {
                JsonDocumentOptions documentOptions = options?.ToJsonDocumentOptions() ?? default;
                using JsonDocument document = JsonDocument.Parse(source, documentOptions);

                IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(document);

                ThrowHelper.ThrowExceptionIfHasValidationErrors(issues);

                return DeserializeCore<T>(document, options);
            }
            catch (JsonException exception)
            {
                throw new IzsdFormatException($"Failed to deserialize the IZSD document: {exception.Message}", exception);
            }
        }

        /// <summary>Deserializes an IZSD document from UTF-8 bytes.</summary>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> is null.</exception>
        /// <exception cref="ArgumentException">The supplied JSON options are not valid for deserialization.</exception>
        /// <exception cref="IzsdFormatException">The UTF-8 JSON or IZSD document is invalid, or its records cannot be mapped to <typeparamref name="T"/>.</exception>
        /// <exception cref="NotSupportedException">A target type or member has no supported JSON converter.</exception>
        /// <exception cref="InvalidOperationException">The target type's JSON metadata or <paramref name="options"/> configuration is invalid.</exception>
        public static T? Deserialize<T>(
            byte[] source,
            IzsdDeserializerOptions? options = null)
        {
            ThrowHelper.ThrowExceptionIfArgumentIsNull(nameof(source), source);

            return Deserialize<T>(source.AsMemory(), options);
        }

        /// <summary>Deserializes an IZSD document from UTF-8 memory.</summary>
        /// <exception cref="ArgumentException">The supplied JSON options are not valid for deserialization.</exception>
        /// <exception cref="IzsdFormatException">The UTF-8 JSON or IZSD document is invalid, or its records cannot be mapped to <typeparamref name="T"/>.</exception>
        /// <exception cref="NotSupportedException">A target type or member has no supported JSON converter.</exception>
        /// <exception cref="InvalidOperationException">The target type's JSON metadata or <paramref name="options"/> configuration is invalid.</exception>
        public static T? Deserialize<T>(
            ReadOnlyMemory<byte> source,
            IzsdDeserializerOptions? options = null)
        {
            try
            {
                JsonDocumentOptions documentOptions = options?.ToJsonDocumentOptions() ?? default;
                using JsonDocument document = JsonDocument.Parse(source, documentOptions);

                if (!IzsdDocumentValidator.TryValidate(document, out IReadOnlyList<IzsdValidationIssue> issues))
                {
                    ThrowHelper.ThrowExceptionIfHasValidationErrors(issues);
                }

                return DeserializeCore<T>(document, options);
            }
            catch (ArgumentOutOfRangeException exception)
            {
                throw new IzsdFormatException("The IZSD document is not valid UTF-8.", exception);
            }
            catch (DecoderFallbackException exception)
            {
                throw new IzsdFormatException("The IZSD document is not valid UTF-8.", exception);
            }
            catch (JsonException exception)
            {
                throw new IzsdFormatException($"Failed to deserialize the IZSD document: {exception.Message}", exception);
            }
        }

        /// <summary>Asynchronously deserializes an IZSD document from a readable UTF-8 stream without closing the stream.</summary>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="source"/> is not readable, or the supplied JSON options are not valid for deserialization.</exception>
        /// <exception cref="IzsdFormatException">The UTF-8 JSON or IZSD document is invalid, or its records cannot be mapped to <typeparamref name="T"/>.</exception>
        /// <exception cref="NotSupportedException">A target type or member has no supported JSON converter, or the stream does not support reading.</exception>
        /// <exception cref="InvalidOperationException">The target type's JSON metadata or <paramref name="options"/> configuration is invalid.</exception>
        /// <exception cref="IOException">An error occurs while reading <paramref name="source"/>.</exception>
        /// <exception cref="ObjectDisposedException"><paramref name="source"/> is disposed.</exception>
        /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> is canceled.</exception>
        public static async Task<T?> DeserializeAsync<T>(
            Stream source,
            IzsdDeserializerOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            ThrowHelper.ThrowExceptionIfArgumentIsNull(nameof(source), source);

            if (!source.CanRead)
            {
                throw new ArgumentException("The stream must be readable.", nameof(source));
            }

            try
            {
                byte[] prefix = new byte[3];
                int prefixLength = 0;
                while (prefixLength < prefix.Length)
                {
                    int count = await source.ReadAsync(prefix, prefixLength, prefix.Length - prefixLength, cancellationToken).ConfigureAwait(false);
                    if (count == 0)
                    {
                        break;
                    }
                    prefixLength += count;
                }
                if (prefixLength == 3 && prefix[0] == 0xEF && prefix[1] == 0xBB && prefix[2] == 0xBF)
                {
                    throw new IzsdFormatException("An IZSD document must not start with a UTF-8 BOM.");
                }

                using PrefixedReadStream stream = new PrefixedReadStream(source, prefix, prefixLength);
                JsonDocumentOptions documentOptions = options?.ToJsonDocumentOptions() ?? default;
                using JsonDocument document = await JsonDocument.ParseAsync(stream, documentOptions, cancellationToken).ConfigureAwait(false);

                if (!IzsdDocumentValidator.TryValidate(document, out IReadOnlyList<IzsdValidationIssue> issues))
                {
                    ThrowHelper.ThrowExceptionIfHasValidationErrors(issues);
                }

                return DeserializeCore<T>(document, options);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (JsonException exception)
            {
                throw new IzsdFormatException($"Failed to deserialize the IZSD document: {exception.Message}", exception);
            }
        }

        private static T? DeserializeCore<T>(JsonDocument document, IzsdDeserializerOptions? options)
        {
            try
            {
                JsonElement root = document.RootElement;

                TypeSpecParser.ParseResult rootTypeResult = TypeSpecParser.Parse(root[1], "$[1]");
                TypeSpec rootType = rootTypeResult.Type;
                (string Id, string Version) rootKey;
                bool rootIsCollection;

                if (rootType.Kind == TypeKind.Reference)
                {
                    rootKey = (rootType.Name!, rootType.Version!);
                    rootIsCollection = false;
                }
                else if (rootType.Kind == TypeKind.Array && rootType.ElementType?.Kind == TypeKind.Reference)
                {
                    rootKey = (rootType.ElementType.Name!, rootType.ElementType.Version!);
                    rootIsCollection = true;
                }
                else
                {
                    throw new IzsdFormatException("$[1]: The root type must be a reference or an array of references.");
                }

                Dictionary<(string Id, string Version), SchemaDefinition> schemas = ReadSchemas(root[2]);
                SchemaDefinition rootSchema = schemas[rootKey];
                Type targetType = typeof(T);
                Type? collectionElementType = ClrTypeReflection.GetEnumerableElementType(targetType);
                Type recordType = collectionElementType ?? targetType;

                VerifyAnnotatedType(recordType, rootSchema, "$[1]");

                if (rootIsCollection != (collectionElementType is not null))
                {
                    throw new IzsdFormatException(rootIsCollection
                        ? $"The root type is an array and must be deserialized as a collection, not '{targetType.Name}'."
                        : $"The root type is a single record and cannot be deserialized as collection '{targetType.Name}'.");
                }

                JsonElement rootData = root[3];
                JsonElement[] records = rootIsCollection
                    ? rootData.EnumerateArray().ToArray()
                    : new[] { rootData };

                JsonSerializerOptions jsonOptions = (options ?? new IzsdDeserializerOptions()).ToJsonSerializerOptions();

                JsonNode result;
                const string dataPath = "$[3]";

                if (collectionElementType is not null)
                {
                    JsonArray array = new JsonArray();

                    for (int index = 0; index < records.Length; index++)
                    {
                        array.Add(ConvertRecord(records[index], rootSchema, recordType, schemas, jsonOptions, $"{dataPath}[{index}]"));
                    }

                    result = array;
                }
                else
                {
                    result = ConvertRecord(records[0], rootSchema, recordType, schemas, jsonOptions, dataPath);
                }

                return result.Deserialize<T>(jsonOptions);
            }
            catch (JsonException exception)
            {
                throw new IzsdFormatException($"Failed to deserialize the IZSD document: {exception.Message}", exception);
            }
        }

        private static JsonObject ConvertRecord(
            JsonElement record,
            SchemaDefinition schema,
            Type targetType,
            IReadOnlyDictionary<(string Id, string Version),
            SchemaDefinition> schemas,
            JsonSerializerOptions options,
            string path)
        {
            if (record.ValueKind != JsonValueKind.Array || record.GetArrayLength() != schema.Fields.Count)
            {
                throw new IzsdFormatException($"{path}: record field count does not match schema '{schema.Id}' version '{schema.Version}'.");
            }

            PropertyInfo[] properties = ClrTypeReflection.GetPublicModelProperties(targetType);

            JsonObject result = new JsonObject();

            JsonElement[] values = record.EnumerateArray().ToArray();

            for (int index = 0; index < schema.Fields.Count; index++)
            {
                FieldDefinition field = schema.Fields[index];

                PropertyInfo property = FindProperty(field.Name, properties, options, path);

                string jsonName = property.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name
                    ?? options.PropertyNamingPolicy?.ConvertName(property.Name)
                    ?? property.Name;

                Type propertyType = property.PropertyType;

                JsonNode? value = ConvertValue(values[index], field.Type, propertyType, schemas, options, $"{path}[{index}] ({field.Name})");

                if (!result.TryAdd(jsonName, value))
                {
                    throw new IzsdFormatException($"{path}: multiple schema fields map to JSON property '{jsonName}'.");
                }
            }

            return result;
        }

        private static JsonNode? ConvertValue(
            JsonElement value,
            TypeSpec typeSpec,
            Type targetType,
            IReadOnlyDictionary<(string Id, string Version), SchemaDefinition> schemas,
            JsonSerializerOptions options,
            string path)
        {
            if (value.ValueKind == JsonValueKind.Null)
            {
                if (typeSpec.Kind == TypeKind.Nullable || typeSpec.Kind == TypeKind.Scalar && typeSpec.Nullable)
                {
                    return null;
                }
                throw new IzsdFormatException($"{path}: null is not permitted by the schema.");
            }

            switch (typeSpec.Kind)
            {
                case TypeKind.Scalar:
                    {
                        Type enumType = Nullable.GetUnderlyingType(targetType) ?? targetType;
                        if (typeSpec.Name == IzsdConstants.ScalarType.Time && enumType == typeof(DateTime)
                            && value.ValueKind == JsonValueKind.String
                            && DateTime.TryParseExact(value.GetString(), new[] { "HH:mm:ss", "HH:mm:ss.FFFFFFF" },
                                CultureInfo.InvariantCulture, DateTimeStyles.NoCurrentDateDefault, out DateTime time))
                        {
                            return JsonValue.Create(time);
                        }
#if NETSTANDARD2_1
                        if (typeSpec.Name == IzsdConstants.ScalarType.Date && enumType == typeof(DateTime)
                            && value.ValueKind == JsonValueKind.String
                            && DateTime.TryParseExact(
                                value.GetString(),
                                "yyyy-MM-dd",
                                CultureInfo.InvariantCulture,
                                DateTimeStyles.None,
                                out DateTime date))
                        {
                            return JsonValue.Create(date);
                        }
#endif

                        if (enumType.IsEnum && value.ValueKind == JsonValueKind.String)
                        {
                            string name = value.GetString()!;

                            if (!Enum.TryParse(enumType, name, ignoreCase: false, out object? parsed)
                                || parsed is null
                                || !Enum.IsDefined(enumType, parsed))
                            {
                                throw new IzsdFormatException($"{path}: '{name}' is not a defined name of enum '{enumType.Name}'.");
                            }

                            object underlyingValue = Convert.ChangeType(parsed, Enum.GetUnderlyingType(enumType), CultureInfo.InvariantCulture);
                            return JsonSerializer.SerializeToNode(underlyingValue, Enum.GetUnderlyingType(enumType), options);
                        }
                        return JsonNode.Parse(value.GetRawText());
                    }
                case TypeKind.Nullable:
                    return ConvertValue(value, typeSpec.UnderlyingType!, Nullable.GetUnderlyingType(targetType) ?? targetType, schemas, options, path);
                case TypeKind.Array:
                    {
                        if (value.ValueKind != JsonValueKind.Array)
                        {
                            throw new IzsdFormatException($"{path}: expected an array value.");
                        }

                        Type elementType = ClrTypeReflection.GetEnumerableElementType(targetType)
                            ?? throw new IzsdFormatException($"{path}: '{targetType.Name}' must be an array or generic collection for an IZSD array.");

                        JsonArray result = new JsonArray();

                        int index = 0;
                        foreach (JsonElement item in value.EnumerateArray())
                        {
                            result.Add(ConvertValue(item, typeSpec.ElementType!, elementType, schemas, options, $"{path}[{index}]"));
                            index++;
                        }
                        return result;
                    }
                case TypeKind.Map:
                    {
                        if (value.ValueKind != JsonValueKind.Array)
                        {
                            throw new IzsdFormatException($"{path}: expected an array of key/value pairs for an IZSD map.");
                        }

                        (Type Key, Type Value) arguments = ClrTypeReflection.GetDictionaryArguments(targetType)
                            ?? throw new IzsdFormatException($"{path}: '{targetType.Name}' must be a generic dictionary for an IZSD map.");

                        JsonObject result = new JsonObject();

                        int index = 0;
                        foreach (JsonElement pair in value.EnumerateArray())
                        {
                            JsonElement[] pairValues = pair.EnumerateArray().ToArray();

                            string jsonKey = GetJsonMapKey(pairValues[0], arguments.Key, path);

                            JsonNode? item = ConvertValue(pairValues[1], typeSpec.ValueType!, arguments.Value, schemas, options, $"{path}[{index}][1]");

                            if (!result.TryAdd(jsonKey, item))
                            {
                                throw new IzsdFormatException($"{path}: map key '{jsonKey}' is duplicated.");
                            }

                            index++;
                        }
                        return result;
                    }
                case TypeKind.Reference:
                    {
                        if (!schemas.TryGetValue((typeSpec.Name!, typeSpec.Version!), out SchemaDefinition? referencedSchema))
                        {
                            throw new IzsdFormatException($"{path}: referenced type '{typeSpec.Name}' version '{typeSpec.Version}' is not defined.");
                        }

                        Type referencedType = Nullable.GetUnderlyingType(targetType) ?? targetType;

                        VerifyAnnotatedType(referencedType, referencedSchema, path);

                        return ConvertRecord(value, referencedSchema, referencedType, schemas, options, path);
                    }
                default:
                    throw new IzsdFormatException($"{path}: unsupported IZSD type.");
            }
        }

        private static PropertyInfo FindProperty(
            string fieldName,
            IReadOnlyList<PropertyInfo> properties,
            JsonSerializerOptions options,
            string path)
        {
            StringComparison comparison = options.PropertyNameCaseInsensitive
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;

            PropertyInfo[] matches = properties.Where(property =>
            {
                string? izdName = property.GetCustomAttribute<IzsdPropertyAttribute>()?.Name;
                string? jsonName = property.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name;

                if (izdName is not null)
                {
                    return string.Equals(izdName, fieldName, comparison);
                }

                string? policyName = options.PropertyNamingPolicy?.ConvertName(property.Name);

                return string.Equals(jsonName, fieldName, comparison)
                    || string.Equals(policyName, fieldName, comparison)
                    || string.Equals(property.Name, fieldName, comparison);
            }).ToArray();

            return matches.Length switch
            {
                1 => matches[0],
                0 => throw new IzsdFormatException($"{path}: no public property on the target type maps to schema field '{fieldName}'. Add an {nameof(IzsdPropertyAttribute)} to specify its name."),
                _ => throw new IzsdFormatException($"{path}: schema field '{fieldName}' matches more than one target property.")
            };
        }

        private static string GetJsonMapKey(JsonElement key, Type keyType, string path)
        {
            if (key.ValueKind == JsonValueKind.String)
            {
                return key.GetString()!;
            }

            if (key.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                return key.GetBoolean() ? "true" : "false";
            }

            if (key.ValueKind == JsonValueKind.Number)
            {
                return key.GetRawText();
            }

            throw new IzsdFormatException($"{path}: invalid map key for '{keyType.Name}'.");
        }

        private static TypeSpec ParseType(JsonElement element, string path)
        {
            TypeSpecParser.ParseResult result = TypeSpecParser.Parse(element, path);

            if (result.Issues.Count != 0)
            {
                throw new IzsdFormatException(string.Join(
                    Environment.NewLine,
                    result.Issues.Select(issue => $"{issue.Path}: {issue.Message}")));
            }

            ValidateDeserializerScalarSupport(result.Type);
            return result.Type;
        }

        private static void ValidateDeserializerScalarSupport(TypeSpec typeSpec)
        {
            switch (typeSpec.Kind)
            {
                case TypeKind.Scalar:
                    if (!ScalarTypeHelper.IsSupportedByDeserializer(typeSpec.Name!))
                    {
                        throw new IzsdFormatException($"Scalar type '{typeSpec.Name}' is not supported by this IZSD parser.");
                    }
                    break;
                case TypeKind.Array:
                    ValidateDeserializerScalarSupport(typeSpec.ElementType!);
                    break;
                case TypeKind.Map:
                    ValidateDeserializerScalarSupport(typeSpec.KeyType!);
                    ValidateDeserializerScalarSupport(typeSpec.ValueType!);
                    break;
                case TypeKind.Nullable:
                    ValidateDeserializerScalarSupport(typeSpec.UnderlyingType!);
                    break;
            }
        }

        private static Dictionary<(string Id, string Version), SchemaDefinition> ReadSchemas(JsonElement schemaArray)
        {
            Dictionary<(string Id, string Version), SchemaDefinition> schemas = new Dictionary<(string Id, string Version), SchemaDefinition>();

            JsonElement[] schemaElements = schemaArray.EnumerateArray().ToArray();

            for (int schemaIndex = 0; schemaIndex < schemaElements.Length; schemaIndex++)
            {
                JsonElement schema = schemaElements[schemaIndex];

                string id = schema[0].GetString()!;
                string version = schema[1].GetString()!;

                JsonElement[] fieldElements = schema[2].EnumerateArray().ToArray();

                FieldDefinition[] fields = new FieldDefinition[fieldElements.Length];

                for (int fieldIndex = 0; fieldIndex < fieldElements.Length; fieldIndex++)
                {
                    JsonElement field = fieldElements[fieldIndex];
                    fields[fieldIndex] = new FieldDefinition(
                        name: field[0].GetString()!,
                        type: ParseType(field[1], $"$[2][{schemaIndex}][2][{fieldIndex}][1]"));
                }

                schemas.Add((id, version), new SchemaDefinition(id, version, fields));
            }
            return schemas;
        }

        private static void VerifyAnnotatedType(Type targetType, SchemaDefinition schema, string path)
        {
            IzsdSchemaAttribute? attribute = targetType.GetCustomAttribute<IzsdSchemaAttribute>();

            if (attribute is not null &&
                (attribute.Id != schema.Id || attribute.Version != schema.Version))
            {
                throw new IzsdFormatException($"{path}: target type '{targetType.Name}' declares IZSD schema '{attribute.Id}' version '{attribute.Version}', but document uses '{schema.Id}' version '{schema.Version}'.");
            }
        }
    }
}
