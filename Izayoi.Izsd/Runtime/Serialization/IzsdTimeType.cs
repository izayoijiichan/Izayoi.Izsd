#nullable enable
namespace Izayoi.Izsd.Serialization
{
    /// <summary>Specifies the CLR type used to represent IZSD time values.</summary>
    public enum IzsdTimeType
    {
        /// <summary>Uses TimeOnly on .NET 6 or later.</summary>
        TimeOnly,

        /// <summary>Uses the time-of-day component of DateTime.</summary>
        DateTime
    }
}
