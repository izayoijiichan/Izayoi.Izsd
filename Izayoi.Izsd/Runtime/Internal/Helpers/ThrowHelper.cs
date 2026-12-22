#nullable enable
namespace Izayoi.Izsd.Internal
{
    using Izayoi.Izsd.Validation;
    using System;
    using System.Collections.Generic;

    internal static class ThrowHelper
    {
        public static void ThrowExceptionIfArgumentIsNull<T>(string parameterName, T parameter)
        {
            if (parameter == null)
            {
                throw new ArgumentNullException(parameterName);
            }
        }

        public static void ThrowExceptionIfHasValidationErrors(IReadOnlyList<IzsdValidationIssue> issues)
        {
            List<string> errors = new List<string>();

            foreach (IzsdValidationIssue issue in issues)
            {
                if (issue.Severity == IzsdValidationSeverity.Error)
                {
                    errors.Add(issue.ToString());
                }
            }

            if (errors.Count != 0)
            {
                throw new IzsdFormatException(string.Join(Environment.NewLine, errors));
            }
        }
    }
}
