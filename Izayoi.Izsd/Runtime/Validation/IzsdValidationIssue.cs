#nullable enable
namespace Izayoi.Izsd.Validation
{
    public sealed class IzsdValidationIssue
    {
        public IzsdValidationIssue(IzsdValidationSeverity severity, string path, string message)
        {
            Severity = severity;
            Path = path;
            Message = message;
        }

        public IzsdValidationSeverity Severity { get; }
        public string Path { get; }
        public string Message { get; }

        public override string ToString() => $"{Severity}: {Path}: {Message}";
    }
}
