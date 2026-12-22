namespace Izayoi.Izsd.Internal.Validation.Tests;

using Izayoi.Izsd.Internal.Validation;

public class VersionValidatorTests
{
    [Test]
    public async Task IsSemanticVersion_validates_version_syntax_independently_of_format_support()
    {
        await Assert.That(VersionValidator.IsSemanticVersion("1.2.3-rc.1+build.5")).IsTrue();
        await Assert.That(VersionValidator.IsSemanticVersion("1.01.3")).IsFalse();
        await Assert.That(VersionValidator.IsSemanticVersion(null)).IsFalse();
    }

    [Test]
    public async Task TryGetSupportedFormatVersion_returns_format_specific_settings()
    {
        await Assert.That(VersionValidator.TryGetSupportedFormatVersion("1.0.7", out bool format10AllowsTrailingCommas)).IsTrue();
        await Assert.That(format10AllowsTrailingCommas).IsFalse();

        await Assert.That(VersionValidator.TryGetSupportedFormatVersion("1.1.3-rc.1+build.5", out bool format11AllowsTrailingCommas)).IsTrue();
        await Assert.That(format11AllowsTrailingCommas).IsTrue();

        await Assert.That(VersionValidator.TryGetSupportedFormatVersion("1.2.0", out _)).IsFalse();
        await Assert.That(VersionValidator.TryGetSupportedFormatVersion("2.0.0", out _)).IsFalse();
    }
}
