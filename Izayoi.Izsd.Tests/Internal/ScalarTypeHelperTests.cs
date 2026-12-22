namespace Izayoi.Izsd.Internal.Tests;

public class ScalarTypeHelperTests
{
    [Test]
    public async Task IsKnownScalar_accepts_supported_scalar_names_and_rejects_unknown_names()
    {
        string[] knownScalars =
        [
            IzsdConstants.ScalarType.String,
            IzsdConstants.ScalarType.Boolean,
            IzsdConstants.ScalarType.DateTimeOffset,
            IzsdConstants.ScalarType.DateTime,
            IzsdConstants.ScalarType.Date,
            IzsdConstants.ScalarType.Time,
            IzsdConstants.ScalarType.TimeSpan,
            IzsdConstants.ScalarType.Decimal,
            IzsdConstants.ScalarType.Float32,
            IzsdConstants.ScalarType.Float64,
            IzsdConstants.ScalarType.Guid,
            IzsdConstants.ScalarType.Int8,
            IzsdConstants.ScalarType.UInt16,
            IzsdConstants.ScalarType.Int32,
            IzsdConstants.ScalarType.UInt64
        ];

        foreach (string scalarType in knownScalars)
        {
            await Assert.That(ScalarTypeHelper.IsKnownScalar(scalarType)).IsTrue();
        }

        await Assert.That(ScalarTypeHelper.IsKnownScalar("customScalar")).IsFalse();
    }

    [Test]
    public async Task IsSupportedByDeserializer_matches_the_supported_scalar_set()
    {
        await Assert.That(ScalarTypeHelper.IsSupportedByDeserializer(IzsdConstants.ScalarType.Float64)).IsTrue();
        await Assert.That(ScalarTypeHelper.IsSupportedByDeserializer(IzsdConstants.ScalarType.UInt32)).IsTrue();
        await Assert.That(ScalarTypeHelper.IsSupportedByDeserializer("customScalar")).IsFalse();
    }

    [Test]
    public async Task IsMapKeyScalar_accepts_only_string_boolean_and_integer_scalars()
    {
        await Assert.That(ScalarTypeHelper.IsMapKeyScalar(IzsdConstants.ScalarType.String)).IsTrue();
        await Assert.That(ScalarTypeHelper.IsMapKeyScalar(IzsdConstants.ScalarType.Boolean)).IsTrue();
        await Assert.That(ScalarTypeHelper.IsMapKeyScalar(IzsdConstants.ScalarType.Int64)).IsTrue();
        await Assert.That(ScalarTypeHelper.IsMapKeyScalar(IzsdConstants.ScalarType.Float32)).IsFalse();
        await Assert.That(ScalarTypeHelper.IsMapKeyScalar("customScalar")).IsFalse();
    }

    [Test]
    public async Task TryGetIntegerWidth_returns_signedness_and_width_for_valid_names()
    {
        (string Name, bool IsUnsigned, int Width)[] validTypes =
        [
            (IzsdConstants.ScalarType.Int8, false, 8),
            (IzsdConstants.ScalarType.UInt16, true, 16),
            (IzsdConstants.ScalarType.Int32, false, 32),
            (IzsdConstants.ScalarType.UInt64, true, 64)
        ];

        foreach ((string name, bool expectedUnsigned, int expectedWidth) in validTypes)
        {
            bool result = ScalarTypeHelper.TryGetIntegerWidth(name, out bool isUnsigned, out int width);

            await Assert.That(result).IsTrue();
            await Assert.That(isUnsigned).IsEqualTo(expectedUnsigned);
            await Assert.That(width).IsEqualTo(expectedWidth);
        }
    }

    [Test]
    public async Task TryGetIntegerWidth_rejects_invalid_names_and_resets_out_values()
    {
        string[] invalidTypes = ["", "i", "i7", "u128", "I8", "i8x"];

        foreach (string scalarType in invalidTypes)
        {
            bool result = ScalarTypeHelper.TryGetIntegerWidth(scalarType, out _, out _);

            await Assert.That(result).IsFalse();
        }
    }
}
