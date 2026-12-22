#nullable enable
namespace Izayoi.Izsd.Serialization
{
    /// <summary>Specifies the CLR type used to represent IZSD date values.</summary>
    public enum IzsdDateType
    {
        /// <summary>Uses DateOnly on .NET 6 or later.</summary>
        DateOnly,

        /// <summary>Uses <see cref="DateTime"/> with a time of midnight.</summary>
        DateTime
    }
}
