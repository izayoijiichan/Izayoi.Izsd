#nullable enable
namespace Izayoi.Izsd
{
    internal static class IzsdConstants
    {
        internal static class Format
        {
            public const string Id = "IZSD";
        }

        internal static class CompoundType
        {
            public const string Reference = "ref";
            public const string NullableReference = "ref?";
            public const string Array = "array";
            public const string NullableArray = "array?";
            public const string Map = "map";
            public const string NullableMap = "map?";
        }

        internal static class ScalarType
        {
            public const string String = "str";
            public const string Boolean = "bool";
            public const string UInt8 = "u8";
            public const string Int8 = "i8";
            public const string UInt16 = "u16";
            public const string Int16 = "i16";
            public const string UInt32 = "u32";
            public const string Int32 = "i32";
            public const string UInt64 = "u64";
            public const string Int64 = "i64";
            public const string Float32 = "f32";
            public const string Float64 = "f64";
            public const string DateTimeOffset = "datetimeoffset";
            public const string DateTime = "datedime";
            public const string Date = "date";
            public const string Time = "time";
            public const string TimeSpan = "timespan";
            public const string Decimal = "decimal";
            public const string Guid = "guid";
        }

        internal static class TypeSyntax
        {
            public const string NullableSuffix = "?";
        }

        internal static class Version
        {
            public const string DefaultFormat = "1.0.0";
            public const string DefaultData = "1.0.0";
            public const string Format1Prefix = "1.";
            public const string Format10Prefix = "1.0.";
            public const string Format11Prefix = "1.1.";
        }
    }
}
