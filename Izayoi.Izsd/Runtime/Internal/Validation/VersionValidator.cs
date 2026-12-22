#nullable enable
namespace Izayoi.Izsd.Internal.Validation
{
    using System;
    using System.Text.RegularExpressions;

    internal static class VersionValidator
    {
        public const string SemanticVersionRequirement = "Version must use the MAJOR.MINOR.PATCH form (for example, '1.0.0').";

        private static readonly Regex SemanticVersionPattern = new(
            @"^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(?:-[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?(?:\+[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?$",
            RegexOptions.CultureInvariant);

        public static bool IsSemanticVersion(string? version) =>
            version is not null && SemanticVersionPattern.IsMatch(version);

        public static bool TryGetSupportedFormatVersion(string version, out bool allowTrailingCommas)
        {
            if (version.StartsWith(IzsdConstants.Version.Format10Prefix, StringComparison.Ordinal))
            {
                allowTrailingCommas = false;
                return true;
            }

            if (version.StartsWith(IzsdConstants.Version.Format11Prefix, StringComparison.Ordinal))
            {
                allowTrailingCommas = true;
                return true;
            }

            allowTrailingCommas = false;
            return false;
        }
    }
}
