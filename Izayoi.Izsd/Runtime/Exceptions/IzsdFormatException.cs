#nullable enable
namespace Izayoi.Izsd
{
    using System;

    /// <summary>Represents invalid IZSD documents or documents that cannot be mapped to the requested model.</summary>
    public sealed class IzsdFormatException : FormatException
    {
        public IzsdFormatException(string message) : base(message) { }
        public IzsdFormatException(string message, Exception innerException) : base(message, innerException) { }
    }
}
