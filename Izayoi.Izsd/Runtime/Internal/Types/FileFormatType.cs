#nullable enable
namespace Izayoi.Izsd.Internal.Types
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Nodes;

    internal sealed class FileFormatType
    {
        public FileFormatType(string identifier, string version)
        {
            Identifier = identifier;
            Version = version;
        }

        public string Identifier { get; }
        public string Version { get; }

        public JsonArray ToJson() => new(JsonValue.Create(Identifier), JsonValue.Create(Version));

        public static ParseResult Parse(JsonElement element, string path)
        {
            List<ParseIssue> issues = new List<ParseIssue>();

            if (element.ValueKind != JsonValueKind.Array)
            {
                issues.Add(new ParseIssue(path, "Expected a JSON array."));
                return new ParseResult(null, issues);
            }

            JsonElement[] parts = element.EnumerateArray().ToArray();
            if (parts.Length != 2)
            {
                issues.Add(new ParseIssue(path, $"Expected exactly 2 array element(s), found {parts.Length}."));
                return new ParseResult(null, issues);
            }

            string? identifier = ReadString(parts[0], $"{path}[0]", issues);
            string? version = ReadString(parts[1], $"{path}[1]", issues);

            FileFormatType? fileFormatType = identifier is not null && version is not null
                ? new FileFormatType(identifier, version)
                : null;

            return new ParseResult(fileFormatType, issues);
        }

        private static string? ReadString(JsonElement element, string path, List<ParseIssue> issues)
        {
            if (element.ValueKind != JsonValueKind.String)
            {
                issues.Add(new ParseIssue(path, "Expected a string."));
                return null;
            }

            return element.GetString();
        }

        internal sealed class ParseResult
        {
            public ParseResult(FileFormatType? type, IReadOnlyList<ParseIssue> issues)
            {
                Type = type;
                Issues = issues;
            }

            public FileFormatType? Type { get; }
            public IReadOnlyList<ParseIssue> Issues { get; }
        }

        internal sealed class ParseIssue
        {
            public ParseIssue(string path, string message)
            {
                Path = path;
                Message = message;
            }

            public string Path { get; }
            public string Message { get; }
        }
    }
}
