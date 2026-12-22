#nullable enable
namespace Izayoi.Izsd.Serialization.Attributes
{
    using System;

    /// <summary>Marks a DateTime property, or its collection values, as IZSD time rather than date.</summary>
    [AttributeUsage(AttributeTargets.Property, Inherited = true)]
    public sealed class IzsdTimeAttribute : Attribute
    {
    }
}
