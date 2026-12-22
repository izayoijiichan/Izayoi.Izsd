#nullable enable
namespace Izayoi.Izsd.Serialization.Attributes
{
    using System;

    /// <summary>Declares the IZSD schema identifier and version expected by a CLR model.</summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
    public sealed class IzsdSchemaAttribute : Attribute
    {
        public IzsdSchemaAttribute(string id, string version = IzsdConstants.Version.DefaultData)
        {
            Id = id;
            Version = version;
        }

        public string Id { get; }
        public string Version { get; }
    }
}
