#nullable enable
namespace Izayoi.Izsd.Internal
{
    using System;
    using System.Globalization;

    internal static class ScalarTypeHelper
    {
        public static bool IsInteger(string scalarType)
            => TryGetIntegerWidth(scalarType, out _, out _);

        public static bool IsKnownScalar(string scalarType) =>
            scalarType is IzsdConstants.ScalarType.String
                or IzsdConstants.ScalarType.Boolean
                or IzsdConstants.ScalarType.DateTimeOffset
                or IzsdConstants.ScalarType.DateTime
                or IzsdConstants.ScalarType.Date
                or IzsdConstants.ScalarType.Time
                or IzsdConstants.ScalarType.TimeSpan
                or IzsdConstants.ScalarType.Decimal
                or IzsdConstants.ScalarType.Float32
                or IzsdConstants.ScalarType.Float64
                or IzsdConstants.ScalarType.Guid
            || TryGetIntegerWidth(scalarType, out _, out _);

        public static bool IsMapKeyScalar(string scalarType) =>
            scalarType is IzsdConstants.ScalarType.String or IzsdConstants.ScalarType.Boolean
            || IsInteger(scalarType);

        public static bool IsSupportedByDeserializer(string scalarType)
            => IsKnownScalar(scalarType);

        public static bool TryGetIntegerWidth(
            string scalarType,
            out bool isUnsigned,
            out int width)
        {
            isUnsigned = false;

            width = 0;

            if (scalarType.Length < 2 || scalarType[0] is not ('u' or 'i')
                || !int.TryParse(scalarType.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out width)
                || width is not (8 or 16 or 32 or 64))
            {
                return false;
            }

            isUnsigned = scalarType[0] == 'u';

            return true;
        }
    }
}
