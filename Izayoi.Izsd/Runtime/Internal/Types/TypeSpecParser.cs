#nullable enable
namespace Izayoi.Izsd.Internal.Types
{
    using Izayoi.Izsd.Validation;
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;

    internal static class TypeSpecParser
    {
        public static ParseResult Parse(JsonElement element, string path)
        {
            List<ParseIssue> issues = new List<ParseIssue>();

            TypeSpec typeSpec = ParseCore(element, path, issues);

            return new ParseResult(typeSpec, issues);
        }

        private static TypeSpec ParseCore(JsonElement element, string path, List<ParseIssue> issues)
        {
            if (element.ValueKind == JsonValueKind.String)
            {
                string scalarName = element.GetString()!;

                bool nullable = scalarName.EndsWith(IzsdConstants.TypeSyntax.NullableSuffix, StringComparison.Ordinal);

                if (nullable)
                {
                    scalarName = scalarName[..^IzsdConstants.TypeSyntax.NullableSuffix.Length];
                }

                if (scalarName.Length == 0)
                {
                    issues.Add(new ParseIssue(path, "Scalar type name cannot be empty."));
                    return TypeSpec.Invalid;
                }

                return new TypeSpec(TypeKind.Scalar, scalarName, nullable: nullable);
            }

            if (element.ValueKind != JsonValueKind.Array)
            {
                issues.Add(new ParseIssue(path, "Expected a JSON array."));
                issues.Add(new ParseIssue(path, "A compound type must be a non-empty array beginning with a type name."));
                return TypeSpec.Invalid;
            }

            JsonElement[] parts = element.EnumerateArray().ToArray();

            if (parts.Length == 0 || parts[0].ValueKind != JsonValueKind.String)
            {
                issues.Add(new ParseIssue(path, "A compound type must be a non-empty array beginning with a type name."));
                return TypeSpec.Invalid;
            }

            string? constructor = parts[0].GetString();

            switch (constructor)
            {
                case IzsdConstants.CompoundType.Reference when parts.Length == 3:
                    {
                        bool hasId = TryGetString(parts[1], path + "[1]", issues, out string? id);
                        bool hasVersion = TryGetString(parts[2], path + "[2]", issues, out string? version);

                        if (!hasId || !hasVersion)
                        {
                            return TypeSpec.Invalid;
                        }

                        return new TypeSpec(TypeKind.Reference, id, version);
                    }
                case IzsdConstants.CompoundType.NullableReference when parts.Length == 3:
                    {
                        bool hasId = TryGetString(parts[1], path + "[1]", issues, out string? id);
                        bool hasVersion = TryGetString(parts[2], path + "[2]", issues, out string? version);

                        if (!hasId || !hasVersion)
                        {
                            return TypeSpec.Invalid;
                        }

                        return new TypeSpec(
                            TypeKind.Nullable,
                            underlyingType: new TypeSpec(TypeKind.Reference, id, version));
                    }
                case IzsdConstants.CompoundType.Array when parts.Length == 2:
                    return new TypeSpec(
                        TypeKind.Array,
                        elementType: ParseCore(parts[1], path + "[1]", issues));
                case IzsdConstants.CompoundType.NullableArray when parts.Length == 2:
                    return new TypeSpec(
                        TypeKind.Nullable,
                        underlyingType: new TypeSpec(
                            TypeKind.Array,
                            elementType: ParseCore(parts[1], path + "[1]", issues)));
                case IzsdConstants.CompoundType.Map when parts.Length == 3:
                    return new TypeSpec(
                        TypeKind.Map,
                        keyType: ParseCore(parts[1], path + "[1]", issues),
                        valueType: ParseCore(parts[2], path + "[2]", issues));
                case IzsdConstants.CompoundType.NullableMap when parts.Length == 3:
                    return new TypeSpec(
                        TypeKind.Nullable,
                        underlyingType: new TypeSpec(
                            TypeKind.Map,
                            keyType: ParseCore(parts[1], path + "[1]", issues),
                            valueType: ParseCore(parts[2], path + "[2]", issues)));
                default:
                    {
                        issues.Add(new ParseIssue(path, $"Invalid or unsupported type expression '{constructor}'."));
                        return TypeSpec.Invalid;
                    }
            }
        }

        private static bool TryGetString(JsonElement element, string path, List<ParseIssue> issues, out string? value)
        {
            if (element.ValueKind != JsonValueKind.String)
            {
                issues.Add(new ParseIssue(path, "Expected a string."));
                value = null;
                return false;
            }

            value = element.GetString();
            return true;
        }

        internal sealed class ParseResult
        {
            public ParseResult(TypeSpec type, IReadOnlyList<ParseIssue> issues)
            {
                Type = type;
                Issues = issues;
            }

            public TypeSpec Type { get; }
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
