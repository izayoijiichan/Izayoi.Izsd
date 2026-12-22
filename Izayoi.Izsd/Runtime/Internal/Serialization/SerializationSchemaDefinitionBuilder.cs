#nullable enable
namespace Izayoi.Izsd.Internal.Serialization
{
    using Izayoi.Izsd.Serialization;
    using Izayoi.Izsd.Serialization.Attributes;
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;
    using System.Text.Json.Serialization;

    internal sealed class SerializationSchemaDefinitionBuilder
    {
        private readonly IzsdSerializerOptions _options;

#if NET5_0_OR_GREATER
        private readonly NullabilityInfoContext _nullabilityInfoContext = new NullabilityInfoContext();
#endif

        public SerializationSchemaDefinitionBuilder(IzsdSerializerOptions options)
        {
            _options = options;
        }

        public List<SerializationFieldDefinition> BuildFields(
            Type schemaType,
            Func<Type, PropertyInfo, SerializationTypeExpression> buildType)
        {
            List<SerializationFieldDefinition> fields = new List<SerializationFieldDefinition>();

            foreach (PropertyInfo propertyInfo in ClrTypeReflection.GetPublicModelProperties(schemaType))
            {
                string fieldName = GetFieldName(propertyInfo);
                SerializationTypeExpression typeExpression = buildType(propertyInfo.PropertyType, propertyInfo);

                if (typeExpression is SerializationArrayType or SerializationMapType or SerializationReferenceType
                    && IsNullableProperty(propertyInfo))
                {
                    typeExpression = new SerializationNullableType(typeExpression);
                }

                fields.Add(new SerializationFieldDefinition(fieldName, propertyInfo, typeExpression));
            }

            return fields;
        }

        private bool IsNullableProperty(PropertyInfo propertyInfo)
        {
#if NET5_0_OR_GREATER
            return _nullabilityInfoContext.Create(propertyInfo).ReadState == NullabilityState.Nullable;
#else
            return IsNullableAttribute(propertyInfo);
#endif
        }

        internal static bool IsNullableAttribute(PropertyInfo propertyInfo)
        {
            CustomAttributeData? nullableAttribute = propertyInfo.CustomAttributes.FirstOrDefault(attribute =>
                attribute.AttributeType.FullName == "System.Runtime.CompilerServices.NullableAttribute");

            if (nullableAttribute is null || nullableAttribute.ConstructorArguments.Count == 0)
            {
                return false;
            }

            object? nullableFlags = nullableAttribute.ConstructorArguments[0].Value;
            if (nullableFlags is byte flag)
            {
                return flag == 2;
            }

            return nullableFlags is IEnumerable<CustomAttributeTypedArgument> flags
                && flags.FirstOrDefault().Value is byte topLevelFlag
                && topLevelFlag == 2;
        }

        private string GetFieldName(PropertyInfo propertyInfo) =>
            propertyInfo.GetCustomAttribute<IzsdPropertyAttribute>()?.Name
            ?? propertyInfo.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name
            ?? _options.PropertyNamingPolicy?.ConvertName(propertyInfo.Name)
            ?? propertyInfo.Name;

    }
}
