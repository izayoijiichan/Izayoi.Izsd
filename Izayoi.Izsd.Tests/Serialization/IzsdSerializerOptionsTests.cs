namespace Izayoi.Izsd.Serialization.Tests;

using Izayoi.Izsd.Serialization;
using System.Text.Json;

public class IzsdSerializerOptionsTests
{
    [Test]
    public async Task Version_defaults_to_the_v1_format()
    {
        IzsdSerializerOptions options = new();

        await Assert.That(options.Version).IsEqualTo("1.0.0");
    }

    [Test]
    public async Task PropertyNamingPolicy_defaults_to_camel_case()
    {
        IzsdSerializerOptions options = new();

        await Assert.That(options.PropertyNamingPolicy).IsEqualTo(JsonNamingPolicy.CamelCase);
    }

    [Test]
    public async Task DateType_defaults_to_the_target_framework_representation()
    {
        IzsdSerializerOptions options = new();
#if NET6_0_OR_GREATER
        await Assert.That(options.DateType).IsEqualTo(IzsdDateType.DateOnly);
#else
        await Assert.That(options.DateType).IsEqualTo(IzsdDateType.DateTime);
#endif
    }

    [Test]
    public async Task TimeType_defaults_to_the_target_framework_representation()
    {
        IzsdSerializerOptions options = new();
#if NET6_0_OR_GREATER
        await Assert.That(options.TimeType).IsEqualTo(IzsdTimeType.TimeOnly);
#else
        await Assert.That(options.TimeType).IsEqualTo(IzsdTimeType.DateTime);
#endif
    }

    [Test]
    public async Task TimeType_rejects_undefined_values()
    {
        IzsdSerializerOptions options = new() { TimeType = (IzsdTimeType)123 };
        ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() => options.ToJsonSerializerOptions());

        await Assert.That(exception.ParamName).IsEqualTo(nameof(IzsdSerializerOptions.TimeType));
    }

    [Test]
    public async Task ToJsonSerializerOptions_uses_selected_version_settings()
    {
        foreach ((string version, bool allowTrailingCommas) in new[]
        {
            ("1.0.0", false), ("1.0.7", false), ("1.1.0", true), ("1.1.3-rc.1+build.5", true)
        })
        {
            IzsdSerializerOptions options = new IzsdSerializerOptions { Version = version };
            JsonSerializerOptions jsonOptions = options.ToJsonSerializerOptions();

            await Assert.That(jsonOptions.AllowTrailingCommas).IsEqualTo(allowTrailingCommas);
        }

        JsonSerializerOptions configuredOptions = new IzsdSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true
        }.ToJsonSerializerOptions();

        await Assert.That(configuredOptions.PropertyNamingPolicy).IsEqualTo(JsonNamingPolicy.CamelCase);
        await Assert.That(configuredOptions.WriteIndented).IsTrue();
    }
}
