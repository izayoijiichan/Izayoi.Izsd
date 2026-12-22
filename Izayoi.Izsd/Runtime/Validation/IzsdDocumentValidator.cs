#nullable enable
namespace Izayoi.Izsd.Validation
{
    using Izayoi.Izsd;
    using Izayoi.Izsd.Internal;
    using Izayoi.Izsd.Internal.Types;
    using Izayoi.Izsd.Internal.Validation;
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Numerics;
    using System.Text.Json;

    public static class IzsdDocumentValidator
    {
        public static IReadOnlyList<IzsdValidationIssue> Validate(string json)
        {
            ThrowHelper.ThrowExceptionIfArgumentIsNull(nameof(json), json);
            TryValidate(json, out IReadOnlyList<IzsdValidationIssue> issues);
            return issues;
        }

        public static IReadOnlyList<IzsdValidationIssue> Validate(byte[] utf8Json)
        {
            ThrowHelper.ThrowExceptionIfArgumentIsNull(nameof(utf8Json), utf8Json);
            TryValidate(utf8Json, out IReadOnlyList<IzsdValidationIssue> issues);
            return issues;
        }

        public static IReadOnlyList<IzsdValidationIssue> Validate(ReadOnlyMemory<byte> utf8Json)
        {
            TryValidate(utf8Json, out IReadOnlyList<IzsdValidationIssue> issues);
            return issues;
        }

        internal static IReadOnlyList<IzsdValidationIssue> Validate(JsonDocument document)
        {
            Validator validator = new Validator();
            validator.ValidateDocument(document.RootElement);
            return validator.Issues;
        }

        public static bool TryValidate(string json, out IReadOnlyList<IzsdValidationIssue> issues)
        {
            if (json is null)
            {
                issues = CreateFailureIssues("Input cannot be null.");
                return false;
            }

            return TryValidate(() => JsonDocument.Parse(json), out issues);
        }

        public static bool TryValidate(byte[] utf8Json, out IReadOnlyList<IzsdValidationIssue> issues)
        {
            if (utf8Json is null)
            {
                issues = CreateFailureIssues("Input cannot be null.");
                return false;
            }

            return TryValidate(() => JsonDocument.Parse(utf8Json), out issues);
        }

        public static bool TryValidate(ReadOnlyMemory<byte> utf8Json, out IReadOnlyList<IzsdValidationIssue> issues)
        {
            return TryValidate(() => JsonDocument.Parse(utf8Json), out issues);
        }

        private static bool TryValidate(Func<JsonDocument> parseDocument, out IReadOnlyList<IzsdValidationIssue> issues)
        {
            try
            {
                using JsonDocument document = parseDocument();
                return TryValidate(document, out issues);
            }
            catch (JsonException exception)
            {
                string location = exception.LineNumber is null
                    ? "$"
                    : $"line {exception.LineNumber.Value + 1}, byte {exception.BytePositionInLine.GetValueOrDefault() + 1}";

                issues = CreateFailureIssues($"Invalid JSON: {exception.Message}", location);
                return false;
            }
            catch (Exception exception)
            {
                issues = CreateFailureIssues($"Validation failed: {exception.Message}");
                return false;
            }
        }

        internal static bool TryValidate(JsonDocument document, out IReadOnlyList<IzsdValidationIssue> issues)
        {
            try
            {
                Validator validator = new Validator();
                validator.ValidateDocument(document.RootElement);
                issues = validator.Issues;
                return !issues.Any(issue => issue.Severity == IzsdValidationSeverity.Error);
            }
            catch (JsonException exception)
            {
                string location = exception.LineNumber is null
                    ? "$"
                    : $"line {exception.LineNumber.Value + 1}, byte {exception.BytePositionInLine.GetValueOrDefault() + 1}";

                issues = CreateFailureIssues($"Invalid JSON: {exception.Message}", location);
                return false;
            }
            catch (Exception exception)
            {
                issues = CreateFailureIssues($"Validation failed: {exception.Message}");
                return false;
            }
        }

        private static IReadOnlyList<IzsdValidationIssue> CreateFailureIssues(string message, string path = "$") =>
            new List<IzsdValidationIssue> { new IzsdValidationIssue(IzsdValidationSeverity.Error, path, message) };

        private sealed class Validator
        {
            private readonly List<IzsdValidationIssue> _issues = new List<IzsdValidationIssue>();

            public IReadOnlyList<IzsdValidationIssue> Issues => _issues;

            public void AddError(string path, string message) => _issues.Add(new(IzsdValidationSeverity.Error, path, message));
            public void AddWarning(string path, string message) => _issues.Add(new(IzsdValidationSeverity.Warning, path, message));

            public void ValidateDocument(JsonElement root)
            {
                if (!TryArray(root, "$", 4, out JsonElement[]? document))
                {
                    return;
                }

                FileFormatType.ParseResult formatTypeResult = FileFormatType.Parse(document[0], "$[0]");

                foreach (FileFormatType.ParseIssue issue in formatTypeResult.Issues)
                {
                    AddError(issue.Path, issue.Message);
                }

                if (formatTypeResult.Type is not FileFormatType fileFormatType)
                {
                    return;
                }

                if (fileFormatType.Identifier != IzsdConstants.Format.Id)
                {
                    AddError("$[0][0]", $"Format identifier must be '{IzsdConstants.Format.Id}'.");
                }

                ValidateVersion(fileFormatType.Version, "$[0][1]");

                if (!fileFormatType.Version.StartsWith(IzsdConstants.Version.Format1Prefix, StringComparison.Ordinal))
                {
                    AddWarning("$[0][1]", "This validator targets IZSD file format version 1.");
                }

                TypeSpec rootType = ParseType(document[1], "$[1]");
                string? rootId;
                string? rootVersion;
                if (rootType.Kind == TypeKind.Reference)
                {
                    rootId = rootType.Name;
                    rootVersion = rootType.Version;
                }
                else if (rootType.Kind == TypeKind.Array && rootType.ElementType?.Kind == TypeKind.Reference)
                {
                    rootId = rootType.ElementType.Name;
                    rootVersion = rootType.ElementType.Version;
                }
                else
                {
                    AddError("$[1]", "The root type must be a reference or an array of references.");
                    rootId = null;
                    rootVersion = null;
                }

                if (!TryArray(document[2], "$[2]", null, out JsonElement[]? schemaElements))
                {
                    return;
                }

                Dictionary<(string Id, string Version), SchemaDefinition> schemas = ReadSchemas(schemaElements);

                foreach (IzsdValidationIssue issue in TypeSpecValidator.Validate(schemas))
                {
                    _issues.Add(issue);
                }

                if (rootId is null || rootVersion is null)
                {
                    return;
                }

                if (!schemas.ContainsKey((rootId, rootVersion)))
                {
                    AddError("$[1]", $"Root type '{rootId}' version '{rootVersion}' is not defined in $[2].");
                    return;
                }

                ValidateValue(document[3], rootType, schemas, "$[3]");
            }

            private Dictionary<(string Id, string Version), SchemaDefinition> ReadSchemas(JsonElement[] elements)
            {
                Dictionary<(string Id, string Version), SchemaDefinition> schemas = new Dictionary<(string Id, string Version), SchemaDefinition>();

                for (int index = 0; index < elements.Length; index++)
                {
                    string path = $"$[2][{index}]";

                    if (!TryArray(elements[index], path, 3, out JsonElement[]? schema))
                    {
                        continue;
                    }

                    if (!TryString(schema[0], $"{path}[0]", out string? id) ||
                        !TryString(schema[1], $"{path}[1]", out string? version))
                    {
                        continue;
                    }

                    ValidateVersion(version, $"{path}[1]");

                    if (!TryArray(schema[2], $"{path}[2]", null, out JsonElement[]? fieldElements))
                    {
                        continue;
                    }

                    List<FieldDefinition> fields = new List<FieldDefinition>();
                    HashSet<string> fieldNames = new HashSet<string>(StringComparer.Ordinal);

                    for (int fieldIndex = 0; fieldIndex < fieldElements.Length; fieldIndex++)
                    {
                        string fieldPath = $"{path}[2][{fieldIndex}]";

                        if (!TryArray(fieldElements[fieldIndex], fieldPath, 2, out JsonElement[]? field) ||
                            !TryString(field[0], $"{fieldPath}[0]", out string? fieldName))
                        {
                            continue;
                        }

                        if (!fieldNames.Add(fieldName))
                        {
                            AddError(
                                $"schema '{id}' version '{version}', field '{fieldName}'",
                                $"Field '{fieldName}' is duplicated in schema '{id}' version '{version}'.");
                        }

                        TypeSpec type = ParseType(field[1], $"{fieldPath}[1]");

                        fields.Add(new FieldDefinition(fieldName, type));
                    }

                    if (!schemas.TryAdd((id, version), new SchemaDefinition(id, version, fields)))
                    {
                        AddError(path, $"Schema '{id}' version '{version}' is duplicated.");
                    }
                }

                return schemas;
            }

            private TypeSpec ParseType(JsonElement element, string path)
            {
                TypeSpecParser.ParseResult result = TypeSpecParser.Parse(element, path);
                foreach (TypeSpecParser.ParseIssue issue in result.Issues)
                {
                    AddError(issue.Path, issue.Message);
                }

                return result.Type;
            }

            private void ValidateRecord(
                JsonElement value,
                SchemaDefinition schema,
                IReadOnlyDictionary<(string Id, string Version), SchemaDefinition> schemas,
                string path)
            {
                if (!TryArray(value, path, schema.Fields.Count, out JsonElement[]? values))
                {
                    return;
                }

                for (int index = 0; index < values.Length; index++)
                {
                    FieldDefinition field = schema.Fields[index];

                    ValidateValue(values[index], field.Type, schemas, $"{path}[{index}] ({field.Name})");
                }
            }

            private void ValidateValue(
                JsonElement value,
                TypeSpec typeSpec,
                IReadOnlyDictionary<(string Id, string Version), SchemaDefinition> schemas,
                string path)
            {
                switch (typeSpec.Kind)
                {
                    case TypeKind.Scalar:
                        if (value.ValueKind == JsonValueKind.Null && typeSpec.Nullable)
                        {
                            return;
                        }
                        ValidateScalar(value, typeSpec.Name!, path);
                        break;
                    case TypeKind.Nullable:
                        if (value.ValueKind != JsonValueKind.Null)
                        {
                            ValidateValue(value, typeSpec.UnderlyingType!, schemas, path);
                        }
                        break;
                    case TypeKind.Array:
                        if (TryArray(value, path, null, out JsonElement[]? items))
                        {
                            for (int index = 0; index < items.Length; index++)
                            {
                                ValidateValue(items[index], typeSpec.ElementType!, schemas, $"{path}[{index}]");
                            }
                        }
                        break;
                    case TypeKind.Map:
                        ValidateMap(value, typeSpec.KeyType!, typeSpec.ValueType!, schemas, path);
                        break;
                    case TypeKind.Reference:
                        if (schemas.TryGetValue((typeSpec.Name!, typeSpec.Version!), out SchemaDefinition? targetSchema))
                        {
                            ValidateRecord(value, targetSchema, schemas, path);
                        }
                        break;
                    case TypeKind.Invalid:
                        break;
                }
            }

            private void ValidateMap(
                JsonElement value,
                TypeSpec keyType,
                TypeSpec valueType,
                IReadOnlyDictionary<(string Id, string Version), SchemaDefinition> schemas,
                string path)
            {
                if (!TryArray(value, path, null, out JsonElement[]? pairs))
                {
                    return;
                }

                HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);

                for (int index = 0; index < pairs.Length; index++)
                {
                    string pairPath = $"{path}[{index}]";

                    if (!TryArray(pairs[index], pairPath, 2, out JsonElement[]? pair))
                    {
                        continue;
                    }

                    ValidateValue(pair[0], keyType, schemas, $"{pairPath}[0]");
                    ValidateValue(pair[1], valueType, schemas, $"{pairPath}[1]");

                    if (TryMapKey(pair[0], keyType, out string? canonicalKey) && !keys.Add(canonicalKey))
                    {
                        AddError($"{pairPath}[0]", "Map keys must not be duplicated.");
                    }
                }
            }

            private void ValidateScalar(JsonElement value, string scalarType, string path)
            {
                if (scalarType == IzsdConstants.ScalarType.String)
                {
                    if (value.ValueKind != JsonValueKind.String)
                    {
                        AddError(path, "Expected a string value.");
                    }
                    return;
                }

                if (scalarType == IzsdConstants.ScalarType.Boolean)
                {
                    if (value.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                    {
                        AddError(path, "Expected a boolean value.");
                    }
                    return;
                }

                if (scalarType == IzsdConstants.ScalarType.Date)
                {
                    if (value.ValueKind != JsonValueKind.String
                        || !DateTime.TryParseExact(
                            value.GetString(),
                            "yyyy-MM-dd",
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.None,
                            out _))
                    {
                        AddError(path, "Expected a calendar date string in yyyy-MM-dd format.");
                    }
                    return;
                }

                if (scalarType == IzsdConstants.ScalarType.Time)
                {
                    string? time = value.ValueKind == JsonValueKind.String ? value.GetString() : null;
                    if (time is null
                        || !(time.Length == 8 || time.Length is >= 10 and <= 16 && time[8] == '.')
                        || !DateTime.TryParseExact(time, new[] { "HH:mm:ss", "HH:mm:ss.FFFFFFF" },
                            CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                    {
                        AddError(path, "Expected a time string in HH:mm:ss format with up to 7 fractional digits.");
                    }
                    return;
                }

                if (scalarType == IzsdConstants.ScalarType.TimeSpan)
                {
                    string? text = value.ValueKind == JsonValueKind.String ? value.GetString() : null;
                    if (text is null
                        || !TimeSpan.TryParseExact(text, "c", CultureInfo.InvariantCulture, out TimeSpan duration)
                        || text != duration.ToString("c", CultureInfo.InvariantCulture))
                    {
                        AddError(path, "Expected a canonical TimeSpan string in constant format within the System.TimeSpan range.");
                    }
                    return;
                }

                if (scalarType == IzsdConstants.ScalarType.DateTime)
                {
                    string? text = value.ValueKind == JsonValueKind.String ? value.GetString() : null;
                    int suffix = text?.EndsWith("Z", StringComparison.Ordinal) == true ? 1
                        : text is not null && text.Length >= 25 && (text[text.Length - 6] == '+' || text[text.Length - 6] == '-') ? 6 : 0;
                    int contentLength = (text?.Length ?? 0) - suffix;
                    bool validLength = contentLength == 19 || contentLength is >= 21 and <= 27 && text![19] == '.';
                    if (!validLength || value.ValueKind != JsonValueKind.String || !value.TryGetDateTime(out _))
                    {
                        AddError(path, "Expected an ISO 8601 date-time with seconds and up to 7 fractional digits.");
                    }
                    return;
                }

                if (scalarType == IzsdConstants.ScalarType.DateTimeOffset)
                {
                    string?[] formats = new[]
                    {
                        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz",
                        "yyyy-MM-dd'T'HH:mm:sszzz",
                        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'",
                        "yyyy-MM-dd'T'HH:mm:ss'Z'"
                    };
                    if (value.ValueKind != JsonValueKind.String
                        || !DateTimeOffset.TryParseExact(
                            value.GetString(),
                            formats!,
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.None,
                            out _))
                    {
                        AddError(path, "Expected an ISO 8601 date-time string with an explicit UTC offset.");
                    }
                    return;
                }

                if (scalarType == IzsdConstants.ScalarType.Decimal)
                {
                    if (value.ValueKind != JsonValueKind.Number || !value.TryGetDecimal(out _))
                    {
                        AddError(path, "Expected a decimal number value within the System.Decimal range.");
                    }
                    return;
                }

                if (scalarType == IzsdConstants.ScalarType.Guid)
                {
                    if (value.ValueKind != JsonValueKind.String || !Guid.TryParseExact(value.GetString(), "D", out _))
                    {
                        AddError(path, "Expected a GUID string in the standard hyphenated format.");
                    }
                    return;
                }

                if (scalarType is IzsdConstants.ScalarType.Float32 or IzsdConstants.ScalarType.Float64)
                {
                    if (value.ValueKind != JsonValueKind.Number)
                    {
                        AddError(path, $"Expected a number value for '{scalarType}'.");
                    }
                    return;
                }

                if (ScalarTypeHelper.TryGetIntegerWidth(scalarType, out bool isUnsigned, out int width))
                {
                    if (value.ValueKind != JsonValueKind.Number
                        || !BigInteger.TryParse(value.GetRawText(), NumberStyles.Integer, CultureInfo.InvariantCulture, out BigInteger number))
                    {
                        AddError(path, $"Expected an integer value for '{scalarType}'.");
                        return;
                    }

                    BigInteger minimum = isUnsigned ? BigInteger.Zero : -(BigInteger.One << (width - 1));
                    BigInteger maximum = isUnsigned ? (BigInteger.One << width) - 1 : (BigInteger.One << (width - 1)) - 1;

                    if (number < minimum || number > maximum)
                    {
                        AddError(path, $"Value is outside the range of '{scalarType}'.");
                    }
                }
            }

            private bool TryMapKey(JsonElement value, TypeSpec keyType, out string canonicalKey)
            {
                canonicalKey = string.Empty;

                if (value.ValueKind == JsonValueKind.String && keyType.Name == IzsdConstants.ScalarType.String)
                {
                    canonicalKey = "s:" + value.GetString();
                    return true;
                }

                if (value.ValueKind is JsonValueKind.True or JsonValueKind.False && keyType.Name == IzsdConstants.ScalarType.Boolean)
                {
                    canonicalKey = "b:" + value.GetBoolean();
                    return true;
                }

                if (value.ValueKind == JsonValueKind.Number && ScalarTypeHelper.IsInteger(keyType.Name ?? string.Empty)
                    && BigInteger.TryParse(value.GetRawText(), NumberStyles.Integer, CultureInfo.InvariantCulture, out BigInteger number))
                {
                    canonicalKey = "i:" + number.ToString(CultureInfo.InvariantCulture);
                    return true;
                }

                return false;
            }

            private bool TryArray(
                JsonElement element,
                string path,
                int? expectedCount,
                out JsonElement[] values)
            {
                values = Array.Empty<JsonElement>();

                if (element.ValueKind != JsonValueKind.Array)
                {
                    AddError(path, "Expected a JSON array.");
                    return false;
                }

                values = element.EnumerateArray().ToArray();

                if (expectedCount is not null && values.Length != expectedCount.Value)
                {
                    AddError(path, $"Expected exactly {expectedCount.Value} array element(s), found {values.Length}.");
                    return false;
                }

                return true;
            }

            private bool TryString(JsonElement element, string path, out string value)
            {
                value = string.Empty;

                if (element.ValueKind != JsonValueKind.String)
                {
                    AddError(path, "Expected a string.");
                    return false;
                }

                value = element.GetString()!;

                return true;
            }

            private void ValidateVersion(string version, string path)
            {
                if (!VersionValidator.IsSemanticVersion(version))
                {
                    AddError(path, VersionValidator.SemanticVersionRequirement);
                }
            }

        }
    }
}
