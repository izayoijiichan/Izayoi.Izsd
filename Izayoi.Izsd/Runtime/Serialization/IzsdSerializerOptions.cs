#nullable enable
namespace Izayoi.Izsd.Serialization
{
    using Izayoi.Izsd.Internal.Validation;
    using System;
    using System.Text.Json;

    public sealed class IzsdSerializerOptions
    {
        /// <summary>Gets or sets the IZSD file format version. The default is 1.0.0.</summary>
        /// <remarks>Versions 1.0.x and 1.1.x are supported. This option applies to serialization, not deserialization.</remarks>
        public string Version { get; set; } = IzsdConstants.Version.DefaultFormat;

        public JsonNamingPolicy? PropertyNamingPolicy { get; set; } = JsonNamingPolicy.CamelCase;

        public bool WriteIndented { get; set; }

        public bool WriteEnumsAsStrings { get; set; }

#if NET6_0_OR_GREATER
        /// <summary>Gets or sets the CLR type used for IZSD date fields. The default is <see cref="IzsdDateType.DateOnly"/>.</summary>
        public IzsdDateType DateType { get; set; } = IzsdDateType.DateOnly;

        /// <summary>Gets or sets the CLR type used for IZSD time fields. The default is <see cref="IzsdTimeType.TimeOnly"/>.</summary>
        public IzsdTimeType TimeType { get; set; } = IzsdTimeType.TimeOnly;
#else
        /// <summary>Gets or sets the CLR type used for IZSD date fields. This target supports <see cref="IzsdDateType.DateTime"/> only.</summary>
        public IzsdDateType DateType { get; set; } = IzsdDateType.DateTime;

        /// <summary>Gets or sets the CLR type used for IZSD time fields. This target supports <see cref="IzsdTimeType.DateTime"/> only.</summary>
        public IzsdTimeType TimeType { get; set; } = IzsdTimeType.DateTime;
#endif

        internal JsonSerializerOptions ToJsonSerializerOptions()
        {
            if (!VersionValidator.IsSemanticVersion(Version))
            {
                throw new ArgumentException("The IZSD version must be a semantic version string.", nameof(Version));
            }

            if (!VersionValidator.TryGetSupportedFormatVersion(Version, out bool allowTrailingCommas))
            {
                throw new NotSupportedException($"The IZSD version '{Version}' is not supported.");
            }

            if (!Enum.IsDefined(typeof(IzsdDateType), DateType))
            {
                throw new ArgumentOutOfRangeException(nameof(DateType), DateType, "The date type is not supported.");
            }
            if (!Enum.IsDefined(typeof(IzsdTimeType), TimeType))
            {
                throw new ArgumentOutOfRangeException(nameof(TimeType), TimeType, "The time type is not supported.");
            }
#if NETSTANDARD2_1
            if (DateType != IzsdDateType.DateTime)
            {
                throw new NotSupportedException("The netstandard2.1 target supports DateTime for IZSD date fields.");
            }
            if (TimeType != IzsdTimeType.DateTime)
            {
                throw new NotSupportedException("The netstandard2.1 target supports DateTime for IZSD time fields.");
            }
#endif

            return new JsonSerializerOptions
            {
                PropertyNamingPolicy = PropertyNamingPolicy,
                WriteIndented = WriteIndented,
                AllowTrailingCommas = allowTrailingCommas
            };
        }
    }
}
