#nullable enable
namespace Izayoi.Izsd.Internal.Serialization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;
    using System.Text.Json.Serialization;

    internal static class ClrTypeReflection
    {
        public static PropertyInfo[] GetPublicModelProperties(Type modelType) => modelType
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(propertyInfo => propertyInfo.GetIndexParameters().Length == 0
                && propertyInfo.GetMethod is { IsPublic: true }
                && propertyInfo.GetCustomAttribute<JsonIgnoreAttribute>()?.Condition != JsonIgnoreCondition.Always)
            .OrderBy(propertyInfo => propertyInfo.MetadataToken)
            .ToArray();

        public static Type? GetEnumerableElementType(Type declaredType)
        {
            if (declaredType == typeof(string))
            {
                return null;
            }

            if (declaredType.IsArray)
            {
                return declaredType.GetElementType();
            }

            return declaredType
                .GetInterfaces()
                .Append(declaredType)
                .Where(candidate => candidate.IsGenericType && candidate.GetGenericTypeDefinition() == typeof(IEnumerable<>))
                .Select(candidate => candidate.GetGenericArguments()[0])
                .FirstOrDefault();
        }

        public static (Type Key, Type Value)? GetDictionaryArguments(Type dictionaryType)
        {
            Type? dictionary = dictionaryType
                .GetInterfaces()
                .Append(dictionaryType)
                .FirstOrDefault(candidate => candidate.IsGenericType
                    && (candidate.GetGenericTypeDefinition() == typeof(IDictionary<,>)
                        || candidate.GetGenericTypeDefinition() == typeof(IReadOnlyDictionary<,>)));

            if (dictionary is null)
            {
                return null;
            }

            Type[] arguments = dictionary.GetGenericArguments();
            return (arguments[0], arguments[1]);
        }
    }
}
