#nullable enable
namespace Izayoi.Izsd.Serialization.Attributes
{
    using System;

    /// <summary>Maps a CLR property to a field name in an IZSD schema.</summary>
    [AttributeUsage(AttributeTargets.Property, Inherited = true)]
    public sealed class IzsdPropertyAttribute : Attribute
    {
        public IzsdPropertyAttribute(string name)
        {
            Name = name;
        }

        public string Name { get; }
    }
}
