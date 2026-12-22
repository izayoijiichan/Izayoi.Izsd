#nullable enable
namespace Izayoi.Izsd.Serialization.Attributes
{
    using System;

    /// <summary>Marks a DateTime property, or its collection values, as IZSD date rather than time.</summary>
    [AttributeUsage(AttributeTargets.Property, Inherited = true)]
    public sealed class IzsdDateAttribute : Attribute
    {
    }
}
