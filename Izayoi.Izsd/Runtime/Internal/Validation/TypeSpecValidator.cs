#nullable enable
namespace Izayoi.Izsd.Internal.Validation
{
    using Izayoi.Izsd.Internal.Types;
    using Izayoi.Izsd.Validation;
    using System.Collections.Generic;

    internal static class TypeSpecValidator
    {
        public static IReadOnlyList<IzsdValidationIssue> Validate(
            IReadOnlyDictionary<(string Id, string Version), SchemaDefinition> schemas)
        {
            List<IzsdValidationIssue> issues = new List<IzsdValidationIssue>();

            foreach (SchemaDefinition schema in schemas.Values)
            {
                foreach (FieldDefinition field in schema.Fields)
                {
                    string path = $"schema '{schema.Id}' version '{schema.Version}', field '{field.Name}'";
                    Validate(field.Type, path, schemas, issues);
                }
            }

            return issues;
        }

        private static void Validate(
            TypeSpec typeSpec,
            string path,
            IReadOnlyDictionary<(string Id, string Version), SchemaDefinition> schemas,
            List<IzsdValidationIssue> issues)
        {
            switch (typeSpec.Kind)
            {
                case TypeKind.Scalar:
                    if (!ScalarTypeHelper.IsKnownScalar(typeSpec.Name!))
                    {
                        issues.Add(new IzsdValidationIssue(
                            IzsdValidationSeverity.Warning,
                            path,
                            $"Scalar type '{typeSpec.Name}' is not defined by the current draft; its value type cannot be checked."));
                    }
                    break;
                case TypeKind.Reference:
                    if (!VersionValidator.IsSemanticVersion(typeSpec.Version))
                    {
                        issues.Add(new IzsdValidationIssue(
                            IzsdValidationSeverity.Error,
                            path,
                            VersionValidator.SemanticVersionRequirement));
                    }
                    if (!schemas.ContainsKey((typeSpec.Name!, typeSpec.Version!)))
                    {
                        issues.Add(new IzsdValidationIssue(
                            IzsdValidationSeverity.Error,
                            path,
                            $"Referenced type '{typeSpec.Name}' version '{typeSpec.Version}' is not defined."));
                    }
                    break;
                case TypeKind.Array:
                    Validate(typeSpec.ElementType!, path, schemas, issues);
                    break;
                case TypeKind.Map:
                    Validate(typeSpec.KeyType!, path, schemas, issues);
                    Validate(typeSpec.ValueType!, path, schemas, issues);
                    if (!typeSpec.KeyType!.IsAllowedMapKey())
                    {
                        issues.Add(new IzsdValidationIssue(
                            IzsdValidationSeverity.Error,
                            path,
                            "Map keys must use an integer, string, or boolean scalar type and cannot be nullable."));
                    }
                    break;
                case TypeKind.Nullable:
                    Validate(typeSpec.UnderlyingType!, path, schemas, issues);
                    break;
            }
        }
    }
}
