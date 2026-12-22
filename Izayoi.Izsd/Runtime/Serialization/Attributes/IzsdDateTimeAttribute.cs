#nullable enable
namespace Izayoi.Izsd.Serialization.Attributes
{
    using System;

    /// <summary>Marks a DateTime property, or its collection values, as a full IZSD date-time.</summary>
    [AttributeUsage(AttributeTargets.Property, Inherited = true)]
    public sealed class IzsdDateTimeAttribute : Attribute
    {
    }
}
