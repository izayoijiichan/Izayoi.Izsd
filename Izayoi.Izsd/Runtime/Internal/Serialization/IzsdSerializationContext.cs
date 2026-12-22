#nullable enable
namespace Izayoi.Izsd.Internal.Serialization
{
    using Izayoi.Izsd.Internal.Types;
    using Izayoi.Izsd.Serialization;
    using Izayoi.Izsd.Serialization.Attributes;
    using System;
    using System.Collections;
    using System.Globalization;
    using System.Linq;
    using System.Reflection;
    using System.Text.Json;
    using System.Text.Json.Nodes;

    internal sealed class IzsdSerializationContext
    {
        private readonly IzsdSerializerOptions _options;
        private readonly JsonSerializerOptions _jsonOptions;
        private readonly SerializationSchemaDefinitionRegistry _schemas;
        private readonly SerializationSchemaDefinitionBuilder _schemaBuilder;

        public IzsdSerializationContext(IzsdSerializerOptions options)
        {
            _options = options;
            _jsonOptions = options.ToJsonSerializerOptions();
            _schemas = new SerializationSchemaDefinitionRegistry();
            _schemaBuilder = new SerializationSchemaDefinitionBuilder(options);
        }

        public JsonArray BuildDocument(object?[] records, Type recordType, bool isCollection)
        {
            SerializationSchemaDefinition rootSchema = GetOrAddSchema(recordType);
            JsonArray serializedRecords = new JsonArray(records.Select(record => SerializeRecord(record!, recordType, rootSchema)).ToArray());
            JsonArray schemas = BuildSchemas();
            SerializationTypeExpression rootReference = new SerializationReferenceType(rootSchema.Id, rootSchema.Version);
            JsonNode rootType = isCollection
                ? new SerializationArrayType(rootReference).ToJson()
                : rootReference.ToJson();
            JsonNode rootValue = isCollection ? serializedRecords : serializedRecords[0]!.DeepClone();

            FileFormatType fileFormatType = new FileFormatType(IzsdConstants.Format.Id, _options.Version);

            return new JsonArray
            {
                fileFormatType.ToJson(),
                rootType,
                schemas,
                rootValue
            };
        }

        private JsonArray BuildSchemas()
        {
            JsonArray result = new JsonArray();

            foreach (SerializationSchemaDefinition schema in _schemas.OrderedSchemas)
            {
                JsonArray fields = new JsonArray();

                foreach (SerializationFieldDefinition field in schema.Fields)
                {
                    fields.Add(new JsonArray(JsonValue.Create(field.Name), field.TypeExpression.ToJson()));
                }

                result.Add(new JsonArray(JsonValue.Create(schema.Id), JsonValue.Create(schema.Version), fields));
            }

            return result;
        }

        private JsonArray SerializeRecord(
            object record,
            Type modelType,
            SerializationSchemaDefinition schema)
        {
            if (record.GetType() != modelType && !modelType.IsInstanceOfType(record))
            {
                throw new IzsdFormatException($"Expected a '{modelType.Name}' record, found '{record.GetType().Name}'.");
            }

            JsonArray result = new JsonArray();

            foreach (SerializationFieldDefinition field in schema.Fields)
            {
                object? value = field.PropertyInfo.GetValue(record);

                JsonNode? serializedValue = SerializeValue(
                    value,
                    declaredType: field.PropertyInfo.PropertyType,
                    expression: field.TypeExpression,
                    path: $"schema '{schema.Id}' field '{field.Name}'",
                    field.PropertyInfo);

                result.Add(serializedValue);
            }

            return result;
        }

        private SerializationTypeExpression BuildFieldType(Type declaredType, PropertyInfo property)
        {
            bool dateOverride = property.IsDefined(typeof(IzsdDateAttribute), inherit: true);
            bool timeOverride = property.IsDefined(typeof(IzsdTimeAttribute), inherit: true);
            bool dateTimeOverride = property.IsDefined(typeof(IzsdDateTimeAttribute), inherit: true);
            if (dateOverride && timeOverride)
            {
                throw new IzsdFormatException($"Property '{property.Name}' cannot use both {nameof(IzsdDateAttribute)} and {nameof(IzsdTimeAttribute)}.");
            }
            if (dateTimeOverride && (dateOverride || timeOverride))
            {
                throw new IzsdFormatException($"Property '{property.Name}' cannot combine {nameof(IzsdDateTimeAttribute)} with {nameof(IzsdDateAttribute)} or {nameof(IzsdTimeAttribute)}.");
            }
            if (dateOverride && _options.DateType != IzsdDateType.DateTime)
            {
                throw new IzsdFormatException($"Property '{property.Name}' requires DateType to be DateTime.");
            }
            if (timeOverride && _options.TimeType != IzsdTimeType.DateTime)
            {
                throw new IzsdFormatException($"Property '{property.Name}' requires TimeType to be DateTime.");
            }

            string? scalarOverride = dateOverride ? IzsdConstants.ScalarType.Date
                : timeOverride ? IzsdConstants.ScalarType.Time
                : dateTimeOverride ? IzsdConstants.ScalarType.DateTime : null;
            SerializationTypeExpression expression = BuildType(declaredType, scalarOverride);
            if (scalarOverride is not null && !ContainsScalar(expression, scalarOverride))
            {
                string attribute = dateOverride ? nameof(IzsdDateAttribute) : timeOverride ? nameof(IzsdTimeAttribute) : nameof(IzsdDateTimeAttribute);
                throw new IzsdFormatException($"Property '{property.Name}' must contain DateTime values to use {attribute}.");
            }
            return expression;
        }

        private static bool ContainsScalar(SerializationTypeExpression expression, string name) => expression switch
        {
            SerializationScalarType scalar => scalar.Name == name,
            SerializationArrayType array => ContainsScalar(array.ElementType, name),
            SerializationMapType map => ContainsScalar(map.ValueType, name),
            _ => false
        };

        private SerializationTypeExpression BuildType(Type declaredType, string? scalarOverride = null)
        {
            Type type = Nullable.GetUnderlyingType(declaredType) ?? declaredType;

            bool nullable = Nullable.GetUnderlyingType(declaredType) is not null;

            if (type == typeof(string)) return new SerializationScalarType(IzsdConstants.ScalarType.String, nullable);
            if (type == typeof(bool)) return new SerializationScalarType(IzsdConstants.ScalarType.Boolean, nullable);
            if (type == typeof(byte)) return new SerializationScalarType(IzsdConstants.ScalarType.UInt8, nullable);
            if (type == typeof(sbyte)) return new SerializationScalarType(IzsdConstants.ScalarType.Int8, nullable);
            if (type == typeof(ushort)) return new SerializationScalarType(IzsdConstants.ScalarType.UInt16, nullable);
            if (type == typeof(short)) return new SerializationScalarType(IzsdConstants.ScalarType.Int16, nullable);
            if (type == typeof(uint)) return new SerializationScalarType(IzsdConstants.ScalarType.UInt32, nullable);
            if (type == typeof(int)) return new SerializationScalarType(IzsdConstants.ScalarType.Int32, nullable);
            if (type == typeof(ulong)) return new SerializationScalarType(IzsdConstants.ScalarType.UInt64, nullable);
            if (type == typeof(long)) return new SerializationScalarType(IzsdConstants.ScalarType.Int64, nullable);
            if (type == typeof(float)) return new SerializationScalarType(IzsdConstants.ScalarType.Float32, nullable);
            if (type == typeof(double)) return new SerializationScalarType(IzsdConstants.ScalarType.Float64, nullable);
            if (type == typeof(decimal)) return new SerializationScalarType(IzsdConstants.ScalarType.Decimal, nullable);
            if (type == typeof(DateTimeOffset)) return new SerializationScalarType(IzsdConstants.ScalarType.DateTimeOffset, nullable);
            if (type == typeof(TimeSpan)) return new SerializationScalarType(IzsdConstants.ScalarType.TimeSpan, nullable);
#if NET6_0_OR_GREATER
            if (_options.DateType == IzsdDateType.DateOnly && type == typeof(DateOnly))
            {
                return new SerializationScalarType(IzsdConstants.ScalarType.Date, nullable);
            }
            if (_options.TimeType == IzsdTimeType.TimeOnly && type == typeof(TimeOnly))
            {
                return new SerializationScalarType(IzsdConstants.ScalarType.Time, nullable);
            }
#endif
            if (type == typeof(DateTime))
            {
                if (scalarOverride is not null)
                {
                    return new SerializationScalarType(scalarOverride, nullable);
                }
                if (_options.TimeType == IzsdTimeType.DateTime && _options.DateType != IzsdDateType.DateTime)
                {
                    return new SerializationScalarType(IzsdConstants.ScalarType.Time, nullable);
                }
                if (_options.DateType == IzsdDateType.DateTime)
                {
                    return new SerializationScalarType(IzsdConstants.ScalarType.Date, nullable);
                }
            }
            if (type == typeof(Guid)) return new SerializationScalarType(IzsdConstants.ScalarType.Guid, nullable);

            if (type.IsEnum)
            {
                if (_options.WriteEnumsAsStrings)
                {
                    return new SerializationScalarType(IzsdConstants.ScalarType.String, nullable);
                }

                Type underlyingType = Enum.GetUnderlyingType(type);

                string? scalarName = underlyingType switch
                {
                    _ when underlyingType == typeof(byte) => IzsdConstants.ScalarType.UInt8,
                    _ when underlyingType == typeof(sbyte) => IzsdConstants.ScalarType.Int8,
                    _ when underlyingType == typeof(ushort) => IzsdConstants.ScalarType.UInt16,
                    _ when underlyingType == typeof(short) => IzsdConstants.ScalarType.Int16,
                    _ when underlyingType == typeof(uint) => IzsdConstants.ScalarType.UInt32,
                    _ when underlyingType == typeof(int) => IzsdConstants.ScalarType.Int32,
                    _ when underlyingType == typeof(ulong) => IzsdConstants.ScalarType.UInt64,
                    _ when underlyingType == typeof(long) => IzsdConstants.ScalarType.Int64,
                    _ => null
                };

                if (scalarName is not null)
                {
                    return new SerializationScalarType(scalarName, nullable);
                }
            }

            (Type Key, Type Value)? dictionary = ClrTypeReflection.GetDictionaryArguments(type);

            if (dictionary is not null)
            {
                SerializationTypeExpression keyType = BuildType(dictionary.Value.Key);

                if (keyType is not SerializationScalarType { Nullable: false } keyScalar
                    || !ScalarTypeHelper.IsMapKeyScalar(keyScalar.Name))
                {
                    throw new IzsdFormatException($"Dictionary key type '{dictionary.Value.Key.Name}' is not a supported IZSD map key type.");
                }

                return new SerializationMapType(keyType, BuildType(dictionary.Value.Value, scalarOverride));
            }

            Type? elementType = GetCollectionElementType(type);

            if (elementType is not null)
            {
                return new SerializationArrayType(BuildType(elementType, scalarOverride));
            }

            SerializationSchemaDefinition schema = GetOrAddSchema(type);

            return new SerializationReferenceType(schema.Id, schema.Version);
        }

        private SerializationSchemaDefinition GetOrAddSchema(Type schemaType)
        {
            IzsdSchemaAttribute schemaAttribute = schemaType.GetCustomAttribute<IzsdSchemaAttribute>()
                ?? throw new IzsdFormatException($"Model type '{schemaType.Name}' must declare {nameof(IzsdSchemaAttribute)}.");

            (string Id, string Version) schemaKey = (schemaAttribute.Id, schemaAttribute.Version);

            if (_schemas.TryGet(schemaKey, out SerializationSchemaDefinition? existing))
            {
                if (existing.SchemaType != schemaType)
                {
                    throw new IzsdFormatException($"Multiple CLR types declare IZSD schema '{schemaAttribute.Id}' version '{schemaAttribute.Version}'.");
                }
                return existing;
            }

            SerializationSchemaDefinition schema = new(schemaKey.Id, schemaKey.Version, schemaType);
            _schemas.Register(schema);

            schema.Fields.AddRange(_schemaBuilder.BuildFields(schemaType, BuildFieldType));

            return schema;
        }

        internal static Type? GetCollectionElementType(Type declaredType)
        {
            if (ClrTypeReflection.GetDictionaryArguments(declaredType) is not null)
            {
                return null;
            }

            return ClrTypeReflection.GetEnumerableElementType(declaredType);
        }

        private JsonNode? SerializeValue(
            object? value,
            Type declaredType,
            SerializationTypeExpression expression,
            string path,
            PropertyInfo? property = null)
        {
            if (value is null)
            {
                if (expression is SerializationNullableType or SerializationScalarType { Nullable: true }
                    || Nullable.GetUnderlyingType(declaredType) is not null)
                {
                    return null;
                }
                throw new IzsdFormatException($"{path}: null is not permitted by the CLR type '{declaredType.Name}'.");
            }

            switch (expression)
            {
                case SerializationNullableType nullable:
                    return SerializeValue(value, declaredType, nullable.UnderlyingType, path, property);
                case SerializationScalarType scalar:
                    {
                        Type scalarType = Nullable.GetUnderlyingType(declaredType) ?? declaredType;

#if NET6_0_OR_GREATER
                        if (scalarType == typeof(DateOnly))
                        {
                            return JsonValue.Create(((DateOnly)value).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                        }
                        if (scalarType == typeof(TimeOnly))
                        {
                            return JsonValue.Create(((TimeOnly)value).ToString("HH:mm:ss.fffffff", CultureInfo.InvariantCulture));
                        }
#endif
                        if (scalarType == typeof(DateTime))
                        {
                            string format = scalar.Name switch
                            {
                                IzsdConstants.ScalarType.Time => "HH:mm:ss.fffffff",
                                IzsdConstants.ScalarType.DateTime => "yyyy-MM-dd'T'HH:mm:ss.fffffffK",
                                _ => "yyyy-MM-dd"
                            };
                            return JsonValue.Create(((DateTime)value).ToString(format, CultureInfo.InvariantCulture));
                        }

                        if (scalarType == typeof(TimeSpan))
                        {
                            return JsonValue.Create(((TimeSpan)value).ToString("c", CultureInfo.InvariantCulture));
                        }

                        if (scalarType.IsEnum)
                        {
                            if (_options.WriteEnumsAsStrings)
                            {
                                string name = Enum.GetName(scalarType, value)
                                    ?? throw new IzsdFormatException($"{path}: value '{value}' is not a defined name of enum '{scalarType.Name}'.");
                                return JsonValue.Create(name);
                            }

                            Type underlyingType = Enum.GetUnderlyingType(scalarType);

                            object underlyingValue = Convert.ChangeType(value, underlyingType, CultureInfo.InvariantCulture);

                            return JsonSerializer.SerializeToNode(underlyingValue, underlyingType, _jsonOptions);
                        }

                        return JsonSerializer.SerializeToNode(value, declaredType, _jsonOptions);
                    }
                case SerializationReferenceType reference:
                    {
                        SerializationSchemaDefinition schema = _schemas[(reference.Id, reference.Version)];

                        return SerializeRecord(value, declaredType, schema);
                    }
                case SerializationArrayType array:
                    {
                        if (value is not IEnumerable items || value is string)
                        {
                            throw new IzsdFormatException($"{path}: expected an enumerable value.");
                        }

                        Type itemType = GetCollectionElementType(declaredType)
                            ?? throw new IzsdFormatException($"{path}: cannot determine the element type of '{declaredType.Name}'.");

                        JsonArray result = new JsonArray();

                        int index = 0;
                        foreach (object? item in items)
                        {
                            result.Add(SerializeValue(item, itemType, array.ElementType, $"{path}[{index}]"));
                            index++;
                        }

                        return result;
                    }
                case SerializationMapType map:
                    {
                        if (value is not IEnumerable entries)
                        {
                            throw new IzsdFormatException($"{path}: expected a dictionary value.");
                        }

                        (Type Key, Type Value) arguments = ClrTypeReflection.GetDictionaryArguments(declaredType)
                            ?? throw new IzsdFormatException($"{path}: cannot determine dictionary key and value types.");

                        JsonArray result = new JsonArray();

                        foreach (object? entry in entries)
                        {
                            if (entry is null)
                            {
                                throw new IzsdFormatException($"{path}: dictionary entry cannot be null.");
                            }

                            Type entryType = entry.GetType();
                            object? key = entryType.GetProperty("Key")!.GetValue(entry);
                            object? item = entryType.GetProperty("Value")!.GetValue(entry);

                            JsonArray pair = new JsonArray
                            {
                                SerializeValue(key, arguments.Key, map.KeyType, $"{path} key"),
                                SerializeValue(item, arguments.Value, map.ValueType, $"{path} value")
                            };

                            result.Add(pair);
                        }
                        return result;
                    }
                default:
                    throw new IzsdFormatException($"{path}: unsupported CLR type '{declaredType.Name}'.");
            }
        }
    }
}
