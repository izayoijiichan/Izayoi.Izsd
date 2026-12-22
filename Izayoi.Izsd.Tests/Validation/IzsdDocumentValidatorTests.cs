namespace Izayoi.Izsd.Validation.Tests;

using Izayoi.Izsd.Validation;

public class IzsdDocumentValidatorTests
{
    [Test]
    public async Task TryValidate_accepts_valid_json_string()
    {
        bool isValid = IzsdDocumentValidator.TryValidate("[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"person\",\"1.0.0\"]],[[\"person\",\"1.0.0\",[]]],[]]", out IReadOnlyList<IzsdValidationIssue> issues);

        await Assert.That(isValid).IsTrue();
        await Assert.That(issues.Count).IsEqualTo(0);
    }

    [Test]
    public async Task TryValidate_reports_null_json_string_without_throwing()
    {
        bool isValid = IzsdDocumentValidator.TryValidate((string)null!, out IReadOnlyList<IzsdValidationIssue> issues);

        await Assert.That(isValid).IsFalse();
        await Assert.That(issues.Count).IsEqualTo(1);
        await Assert.That(issues[0].Message).Contains("cannot be null");
    }

    [Test]
    public async Task TryValidate_reports_invalid_json_string()
    {
        bool isValid = IzsdDocumentValidator.TryValidate("[\"IZSD\",]", out IReadOnlyList<IzsdValidationIssue> issues);

        await Assert.That(isValid).IsFalse();
        await Assert.That(issues.Count).IsEqualTo(1);
        await Assert.That(issues[0].Message).Contains("Invalid JSON");
    }

    [Test]
    public async Task TryValidate_accepts_valid_utf8_bytes()
    {
        byte[] utf8Json = System.Text.Encoding.UTF8.GetBytes("[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"person\",\"1.0.0\"]],[[\"person\",\"1.0.0\",[]]],[]]");

        bool isValid = IzsdDocumentValidator.TryValidate(utf8Json, out IReadOnlyList<IzsdValidationIssue> issues);

        await Assert.That(isValid).IsTrue();
        await Assert.That(issues.Count).IsEqualTo(0);
    }

    [Test]
    public async Task TryValidate_reports_null_utf8_bytes_without_throwing()
    {
        bool isValid = IzsdDocumentValidator.TryValidate((byte[])null!, out IReadOnlyList<IzsdValidationIssue> issues);

        await Assert.That(isValid).IsFalse();
        await Assert.That(issues.Count).IsEqualTo(1);
        await Assert.That(issues[0].Message).Contains("cannot be null");
    }

    [Test]
    public async Task TryValidate_reports_invalid_utf8_bytes()
    {
        byte[] utf8Json = System.Text.Encoding.UTF8.GetBytes("[\"IZSD\",]");

        bool isValid = IzsdDocumentValidator.TryValidate(utf8Json, out IReadOnlyList<IzsdValidationIssue> issues);

        await Assert.That(isValid).IsFalse();
        await Assert.That(issues.Count).IsEqualTo(1);
        await Assert.That(issues[0].Message).Contains("Invalid JSON");
    }

    [Test]
    public async Task TryValidate_accepts_valid_read_only_memory_utf8_json()
    {
        byte[] utf8Json = System.Text.Encoding.UTF8.GetBytes("[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"person\",\"1.0.0\"]],[[\"person\",\"1.0.0\",[]]],[]]");

        bool isValid = IzsdDocumentValidator.TryValidate(new ReadOnlyMemory<byte>(utf8Json), out IReadOnlyList<IzsdValidationIssue> issues);

        await Assert.That(isValid).IsTrue();
        await Assert.That(issues.Count).IsEqualTo(0);
    }

    [Test]
    public async Task TryValidate_reports_invalid_read_only_memory_utf8_json()
    {
        ReadOnlyMemory<byte> utf8Json = System.Text.Encoding.UTF8.GetBytes("[\"IZSD\",]");

        bool isValid = IzsdDocumentValidator.TryValidate(utf8Json, out IReadOnlyList<IzsdValidationIssue> issues);

        await Assert.That(isValid).IsFalse();
        await Assert.That(issues.Count).IsEqualTo(1);
        await Assert.That(issues[0].Message).Contains("Invalid JSON");
    }

    [Test]
    public async Task Validate_rejects_bom_for_string_bytes_and_memory()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"person\",\"1.0.0\"]],[[\"person\",\"1.0.0\",[]]],[]]";
        byte[] bytes = [0xEF, 0xBB, 0xBF, .. System.Text.Encoding.UTF8.GetBytes(json)];
        bool stringValid = IzsdDocumentValidator.TryValidate("\uFEFF" + json, out IReadOnlyList<IzsdValidationIssue> stringIssues);
        bool bytesValid = IzsdDocumentValidator.TryValidate(bytes, out IReadOnlyList<IzsdValidationIssue> bytesIssues);
        bool memoryValid = IzsdDocumentValidator.TryValidate((ReadOnlyMemory<byte>)bytes, out IReadOnlyList<IzsdValidationIssue> memoryIssues);

        await Assert.That(stringValid).IsFalse();
        await Assert.That(bytesValid).IsFalse();
        await Assert.That(memoryValid).IsFalse();
        await Assert.That(stringIssues.Count).IsEqualTo(1);
        await Assert.That(bytesIssues.Count).IsEqualTo(1);
        await Assert.That(memoryIssues.Count).IsEqualTo(1);
        await Assert.That(stringIssues[0].Severity).IsEqualTo(IzsdValidationSeverity.Error);
        await Assert.That(bytesIssues[0].Severity).IsEqualTo(IzsdValidationSeverity.Error);
        await Assert.That(memoryIssues[0].Severity).IsEqualTo(IzsdValidationSeverity.Error);
    }

    [Test]
    public async Task TryValidate_returns_false_for_disposed_json_document_without_throwing()
    {
        System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse("[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"person\",\"1.0.0\"]],[[\"person\",\"1.0.0\",[]]],[]]");
        document.Dispose();

        bool isValid = IzsdDocumentValidator.TryValidate(document, out IReadOnlyList<IzsdValidationIssue> issues);

        await Assert.That(isValid).IsFalse();
        await Assert.That(issues.Count).IsEqualTo(1);
        await Assert.That(issues[0].Message).Contains("Validation failed");
    }

    [Test]
    public async Task TryValidate_returns_true_when_document_has_no_errors()
    {
        using System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse("[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"person\",\"1.0.0\"]],[[\"person\",\"1.0.0\",[]]],[]]");

        bool isValid = IzsdDocumentValidator.TryValidate(document, out IReadOnlyList<IzsdValidationIssue> issues);

        await Assert.That(isValid).IsTrue();
        await Assert.That(issues.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Validate_accepts_json_element()
    {
        using System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse("[\"OTHER\",\"1.0.0\",[\"array\",[\"ref\",\"person\",\"1.0.0\"]],[],[]]");

        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(document);

        await Assert.That(issues.Any(issue => issue.Severity == IzsdValidationSeverity.Error)).IsTrue();
    }

    [Test]
    public async Task TryValidate_returns_false_when_document_has_errors()
    {
        using System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse("[\"OTHER\",\"1.0.0\",[\"array\",[\"ref\",\"person\",\"1.0.0\"]],[],[]]");

        bool isValid = IzsdDocumentValidator.TryValidate(document, out IReadOnlyList<IzsdValidationIssue> issues);

        await Assert.That(isValid).IsFalse();
        await Assert.That(issues.Any(issue => issue.Severity == IzsdValidationSeverity.Error)).IsTrue();
    }

    [Test]
    public async Task TryValidate_returns_true_when_issues_are_warnings_only()
    {
        using System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse("[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"record\",\"1.0.0\"]],[[\"record\",\"1.0.0\",[[\"custom\",\"decimal128\"]]]],[[123]]]");

        bool isValid = IzsdDocumentValidator.TryValidate(document, out IReadOnlyList<IzsdValidationIssue> issues);

        await Assert.That(isValid).IsTrue();
        await Assert.That(issues.Count).IsEqualTo(1);
        await Assert.That(issues[0].Severity).IsEqualTo(IzsdValidationSeverity.Warning);
    }

    [Test]
    public async Task Validate_accepts_utf8_bytes()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"person\",\"1.0.0\"]],[[\"person\",\"1.0.0\",[]]],[]]";
        byte[] utf8Json = System.Text.Encoding.UTF8.GetBytes(json);

        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(utf8Json);

        await Assert.That(issues.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Validate_reports_invalid_utf8_json_as_an_error()
    {
        byte[] utf8Json = System.Text.Encoding.UTF8.GetBytes("[\"IZSD\",]");

        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(utf8Json);

        await Assert.That(issues.Count).IsEqualTo(1);
        await Assert.That(issues[0].Severity).IsEqualTo(IzsdValidationSeverity.Error);
        await Assert.That(issues[0].Message).Contains("Invalid JSON");
    }

    [Test]
    public async Task Validate_accepts_read_only_memory_utf8_json_slice()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"person\",\"1.0.0\"]],[[\"person\",\"1.0.0\",[]]],[]]";
        byte[] jsonBytes = System.Text.Encoding.UTF8.GetBytes($"prefix{json}suffix");
        ReadOnlyMemory<byte> utf8Json = new ReadOnlyMemory<byte>(jsonBytes, 6, jsonBytes.Length - 12);

        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(utf8Json);

        await Assert.That(issues.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Validate_reports_invalid_read_only_memory_utf8_json_as_an_error()
    {
        ReadOnlyMemory<byte> utf8Json = System.Text.Encoding.UTF8.GetBytes("[\"IZSD\",]");

        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(utf8Json);

        await Assert.That(issues.Count).IsEqualTo(1);
        await Assert.That(issues[0].Severity).IsEqualTo(IzsdValidationSeverity.Error);
        await Assert.That(issues[0].Message).Contains("Invalid JSON");
    }

    [Test]
    public async Task Validate_accepts_spec_example_with_nested_references_arrays_and_maps()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"person\",\"1.0.0\"]],[[\"person\",\"1.0.0\",[[\"id\",\"u32\"],[\"contacts\",[\"array\",[\"ref\",\"contact\",\"1.0.0\"]]],[\"scores\",[\"map\",\"u32\",\"str\"]]]],[\"contact\",\"1.0.0\",[[\"type\",\"str\"],[\"value\",\"str\"]]]],[[7,[[\"email\",\"sarah@example.com\"]],[[1,\"gold\"]]]]]";
        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(json);

        await Assert.That(issues.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Validate_reports_invalid_json_as_an_error()
    {
        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate("[\"IZSD\",]");

        await Assert.That(issues.Count).IsEqualTo(1);
        await Assert.That(issues[0].Severity).IsEqualTo(IzsdValidationSeverity.Error);
        await Assert.That(issues[0].Message).Contains("Invalid JSON");
    }

    [Test]
    public async Task Validate_requires_four_document_elements()
    {
        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate("[\"IZSD\", \"1.0.0\", [\"array\", [\"ref\", \"person\", \"1.0.0\"]], [], []]");

        await Assert.That(issues.Count).IsEqualTo(1);
        await Assert.That(issues[0].Message).Contains("Expected exactly 4");
    }

    [Test]
    public async Task Validate_rejects_wrong_format_identifier_and_invalid_version()
    {
        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate("[[\"OTHER\", \"01.0.0\"], [\"array\", [\"ref\", \"person\", \"1.0.0\"]], [], []]");

        IzsdValidationIssue[] errors = issues.Where(issue => issue.Severity == IzsdValidationSeverity.Error).ToArray();
        await Assert.That(errors.Length).IsEqualTo(3);
        await Assert.That(issues.Count).IsEqualTo(4);
        await Assert.That(errors.Any(issue => issue.Path == "$[0][0]")).IsTrue();
        await Assert.That(errors.Any(issue => issue.Path == "$[0][1]")).IsTrue();
        await Assert.That(errors.Any(issue => issue.Path == "$[1]")).IsTrue();
        await Assert.That(issues.Count(issue => issue.Severity == IzsdValidationSeverity.Warning)).IsEqualTo(1);
    }

    [Test]
    public async Task Validate_rejects_duplicate_schemas_and_missing_root_type()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"missing\",\"1.0.0\"]],[[\"known\",\"1.0.0\",[]],[\"known\",\"1.0.0\",[]]],[]]";

        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(json);

        await Assert.That(issues.Count).IsEqualTo(2);
        await Assert.That(issues.Any(issue => issue.Message.Contains("duplicated"))).IsTrue();
        await Assert.That(issues.Any(issue => issue.Message.Contains("not defined"))).IsTrue();
    }

    [Test]
    public async Task Validate_reports_undefined_schema_reference_even_when_there_are_no_records()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"person\",\"1.0.0\"]],[[\"person\",\"1.0.0\",[[\"detail\",[\"ref\",\"missing\",\"1.0.0\"]]]]],[]]";

        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(json);

        await Assert.That(issues.Count).IsEqualTo(1);
        await Assert.That(issues[0].Path).IsEqualTo("schema 'person' version '1.0.0', field 'detail'");
        await Assert.That(issues[0].Message).Contains("Referenced type 'missing'");
    }

    [Test]
    public async Task Validate_rejects_duplicate_field_names_within_a_schema()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"person\",\"1.0.0\"]],[[\"person\",\"1.0.0\",[[\"name\",\"str\"],[\"name\",\"str\"]]]],[]]";

        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(json);

        await Assert.That(issues.Count).IsEqualTo(1);
        await Assert.That(issues[0].Severity).IsEqualTo(IzsdValidationSeverity.Error);
        await Assert.That(issues[0].Path).IsEqualTo("schema 'person' version '1.0.0', field 'name'");
        await Assert.That(issues[0].Message).Contains("duplicated");
    }

    [Test]
    public async Task Validate_allows_same_field_name_in_different_schemas()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"person\",\"1.0.0\"]],[[\"person\",\"1.0.0\",[[\"name\",\"str\"]]],[\"contact\",\"1.0.0\",[[\"name\",\"str\"]]]],[]]";

        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(json);

        await Assert.That(issues.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Validate_rejects_non_scalar_map_key_type()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"record\",\"1.0.0\"]],[[\"record\",\"1.0.0\",[[\"lookup\",[\"map\",[\"array\",\"str\"],\"str\"]]]]],[]]";

        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(json);

        await Assert.That(issues.Count).IsEqualTo(1);
        await Assert.That(issues[0].Message).Contains("Map keys must use");
    }

    [Test]
    public async Task Validate_warns_for_draft_unknown_scalar_without_rejecting_document()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"record\",\"1.0.0\"]],[[\"record\",\"1.0.0\",[[\"custom\",\"decimal128\"]]]],[[123]]]";

        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(json);

        await Assert.That(issues.Count).IsEqualTo(1);
        await Assert.That(issues[0].Severity).IsEqualTo(IzsdValidationSeverity.Warning);
        await Assert.That(issues[0].Message).Contains("not defined by the current draft");
    }

    [Test]
    public async Task Validate_accepts_semantic_version_prerelease_and_build_metadata()
    {
        const string json = "[[\"IZSD\",\"1.2.3-rc.1+build.5\"],[\"array\",[\"ref\",\"record\",\"1.0.0\"]],[[\"record\",\"1.0.0\",[]]],[[]]]";

        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(json);

        await Assert.That(issues.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Validate_rejects_record_with_wrong_field_count_and_scalar_type()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"person\",\"1.0.0\"]],[[\"person\",\"1.0.0\",[[\"id\",\"u32\"],[\"name\",\"str\"]]]],[[\"not-an-integer\"]]]";

        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(json);

        await Assert.That(issues.Count).IsEqualTo(1);
        await Assert.That(issues[0].Message).Contains("Expected exactly 2");
    }

    [Test]
    public async Task Validate_checks_integer_range_and_non_nullable_values()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"record\",\"1.0.0\"]],[[\"record\",\"1.0.0\",[[\"count\",\"u8\"],[\"name\",\"str\"]]]],[[256,null]]]";

        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(json);

        await Assert.That(issues.Count).IsEqualTo(2);
        await Assert.That(issues.Any(issue => issue.Message.Contains("outside the range"))).IsTrue();
        await Assert.That(issues.Any(issue => issue.Message.Contains("Expected a string"))).IsTrue();
    }

    [Test]
    public async Task Validate_accepts_date_and_nullable_date_values()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"record\",\"1.0.0\"]],[[\"record\",\"1.0.0\",[[\"value\",\"date\"],[\"optionalValue\",\"date?\"]]]],[[\"2025-06-07\",null]]]";

        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(json);

        await Assert.That(issues.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Validate_rejects_non_date_and_invalid_calendar_date_values()
    {
        const string invalidFormat = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"record\",\"1.0.0\"]],[[\"record\",\"1.0.0\",[[\"value\",\"date\"]]]],[[\"2025-6-7\"]]]";
        const string invalidCalendarDate = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"record\",\"1.0.0\"]],[[\"record\",\"1.0.0\",[[\"value\",\"date\"]]]],[[\"2025-02-29\"]]]";

        IReadOnlyList<IzsdValidationIssue> formatIssues = IzsdDocumentValidator.Validate(invalidFormat);
        IReadOnlyList<IzsdValidationIssue> calendarIssues = IzsdDocumentValidator.Validate(invalidCalendarDate);

        await Assert.That(formatIssues.Count).IsEqualTo(1);
        await Assert.That(calendarIssues.Count).IsEqualTo(1);
        await Assert.That(formatIssues[0].Message).Contains("yyyy-MM-dd");
    }

    [Test]
    public async Task Validate_checks_time_format_range_and_nullability()
    {
        const string prefix = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"record\",\"1.0.0\"]],[[\"record\",\"1.0.0\",[[\"value\",\"time\"],[\"optional\",\"time?\"]]]],[[";
        const string suffix = ",null]]]";
        string[] valid = ["\"00:00:00\"", "\"23:59:59.9999999\"", "\"12:34:56.1\"", "\"12:34:56.123456\""];
        string[] invalid = ["null", "123", "\"24:00:00\"", "\"23:60:00\"", "\"23:59:60\"", "\"1:02:03\"", "\"12:34\"", "\"12:34:56.\"", "\"12:34:56.12345678\"", "\"12:34:56Z\"", "\"12:34:56+01:00\""];

        foreach (string value in valid)
        {
            await Assert.That(IzsdDocumentValidator.Validate(prefix + value + suffix).Count).IsEqualTo(0);
        }
        foreach (string value in invalid)
        {
            IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(prefix + value + suffix);
            await Assert.That(issues.Count).IsEqualTo(1);
            await Assert.That(issues[0].Severity).IsEqualTo(IzsdValidationSeverity.Error);
        }
    }

    [Test]
    public async Task Validate_checks_timespan_format_range_and_nullability()
    {
        const string prefix = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"record\",\"1.0.0\"]],[[\"record\",\"1.0.0\",[[\"value\",\"timespan\"],[\"optional\",\"timespan?\"]]]],[[";
        const string suffix = ",null]]]";
        string[] valid = ["\"00:00:00\"", "\"1.02:03:04.0000001\"", "\"-00:00:00.0000001\"", "\"10675199.02:48:05.4775807\"", "\"-10675199.02:48:05.4775808\""];
        string[] invalid = ["null", "123", "\"\"", "\"24:00:00\"", "\"00:60:00\"", "\"1:00:00\"", "\"00:00:00.1\"", "\"00:00:00.00000001\"", "\"0.00:00:00\"", "\"-00:00:00\"", "\"10675199.02:48:05.4775808\"", "\"-10675199.02:48:05.4775809\""];

        foreach (string value in valid)
        {
            await Assert.That(IzsdDocumentValidator.Validate(prefix + value + suffix).Count).IsEqualTo(0);
        }
        foreach (string value in invalid)
        {
            IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(prefix + value + suffix);
            await Assert.That(issues.Count).IsEqualTo(1);
            await Assert.That(issues[0].Severity).IsEqualTo(IzsdValidationSeverity.Error);
        }
    }

    [Test]
    public async Task Validate_checks_datedime_format_range_and_nullability()
    {
        const string prefix = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"record\",\"1.0.0\"]],[[\"record\",\"1.0.0\",[[\"value\",\"datedime\"],[\"optional\",\"datedime?\"]]]],[[";
        const string suffix = ",null]]]";
        string[] valid = ["\"0001-01-01T00:00:00\"", "\"9999-12-31T23:59:59.9999999\"", "\"2024-02-29T12:34:56.1Z\"", "\"2025-06-07T12:34:56+05:30\"", "\"2025-06-07T12:34:56.1234567-04:00\""];
        string[] invalid = ["null", "123", "\"2025-02-29T00:00:00\"", "\"2025-06-07T24:00:00\"", "\"2025-06-07T12:34\"", "\"2025-06-07 12:34:56\"", "\"2025-06-07T12:34:56.\"", "\"2025-06-07T12:34:56.12345678\"", "\"2025-06-07T12:34:56+15:00\"", "\"2025-06-07T12:34:56Zx\""];

        foreach (string value in valid)
        {
            await Assert.That(IzsdDocumentValidator.Validate(prefix + value + suffix).Count).IsEqualTo(0);
        }
        foreach (string value in invalid)
        {
            IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(prefix + value + suffix);
            await Assert.That(issues.Count).IsEqualTo(1);
            await Assert.That(issues[0].Severity).IsEqualTo(IzsdValidationSeverity.Error);
        }
    }

    [Test]
    public async Task Validate_accepts_datetimeoffset_and_nullable_datetimeoffset_values()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"record\",\"1.0.0\"]],[[\"record\",\"1.0.0\",[[\"timestamp\",\"datetimeoffset\"],[\"optionalTimestamp\",\"datetimeoffset?\"]]]],[[\"2025-06-07T08:09:10+05:30\",null]]]";

        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(json);

        await Assert.That(issues.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Validate_rejects_datetimeoffset_values_without_a_valid_explicit_offset()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"record\",\"1.0.0\"]],[[\"record\",\"1.0.0\",[[\"timestamp\",\"datetimeoffset\"]]]],[[\"2025-06-07T08:09:10\"]]]";

        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(json);

        await Assert.That(issues.Count).IsEqualTo(1);
        await Assert.That(issues[0].Message).Contains("explicit UTC offset");
    }

    [Test]
    public async Task Validate_accepts_decimal_and_nullable_decimal_values()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"record\",\"1.0.0\"]],[[\"record\",\"1.0.0\",[[\"amount\",\"decimal\"],[\"optionalAmount\",\"decimal?\"]]]],[[1234567890.1234567890123456789,null]]]";

        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(json);

        await Assert.That(issues.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Validate_rejects_non_numeric_and_out_of_range_decimal_values()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"record\",\"1.0.0\"]],[[\"record\",\"1.0.0\",[[\"amount\",\"decimal\"]]]],[[\"not-a-number\"]]]";
        const string outOfRangeJson = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"record\",\"1.0.0\"]],[[\"record\",\"1.0.0\",[[\"amount\",\"decimal\"]]]],[[1e1000]]]";

        IReadOnlyList<IzsdValidationIssue> invalidTypeIssues = IzsdDocumentValidator.Validate(json);
        IReadOnlyList<IzsdValidationIssue> outOfRangeIssues = IzsdDocumentValidator.Validate(outOfRangeJson);

        await Assert.That(invalidTypeIssues.Count).IsEqualTo(1);
        await Assert.That(invalidTypeIssues[0].Message).Contains("decimal number");
        await Assert.That(outOfRangeIssues.Count).IsEqualTo(1);
        await Assert.That(outOfRangeIssues[0].Message).Contains("decimal number");
    }

    [Test]
    public async Task Validate_accepts_guid_and_nullable_guid_values()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"record\",\"1.0.0\"]],[[\"record\",\"1.0.0\",[[\"id\",\"guid\"],[\"optionalId\",\"guid?\"]]]],[[\"d85b1407-351d-4694-9392-03acc5870eb1\",null]]]";

        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(json);

        await Assert.That(issues.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Validate_rejects_non_guid_values_for_guid_scalars()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"record\",\"1.0.0\"]],[[\"record\",\"1.0.0\",[[\"id\",\"guid\"]]]],[[\"not-a-guid\"]]]";

        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(json);

        await Assert.That(issues.Count).IsEqualTo(1);
        await Assert.That(issues[0].Message).Contains("GUID string");
    }

    [Test]
    public async Task Validate_accepts_nullable_scalar_null_and_empty_string()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"record\",\"1.0.0\"]],[[\"record\",\"1.0.0\",[[\"optional\",\"str?\"],[\"required\",\"str\"]]]],[[null,\"\"]]]";

        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(json);

        await Assert.That(issues.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Validate_accepts_nullable_array_null_and_array_values_without_warnings()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"record\",\"1.0.0\"]],[[\"record\",\"1.0.0\",[[\"options\",[\"array?\",\"str\"]]]]],[[null],[[\"option1\"]],[[]]]]";

        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(json);

        await Assert.That(issues.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Validate_rejects_invalid_values_inside_nullable_arrays()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"record\",\"1.0.0\"]],[[\"record\",\"1.0.0\",[[\"options\",[\"array?\",\"str\"]]]]],[[[42]],[42]]]";

        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(json);

        await Assert.That(issues.Count).IsEqualTo(2);
        await Assert.That(issues.All(issue => issue.Severity == IzsdValidationSeverity.Error)).IsTrue();
        await Assert.That(issues.Any(issue => issue.Message.Contains("Expected a string"))).IsTrue();
        await Assert.That(issues.Any(issue => issue.Message.Contains("Expected a JSON array"))).IsTrue();
    }

    [Test]
    public async Task Validate_checks_nested_array_and_reference_record_shape()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"root\",\"1.0.0\"]],[[\"root\",\"1.0.0\",[[\"items\",[\"array\",[\"ref\",\"item\",\"1.0.0\"]]]]], [\"item\",\"1.0.0\",[[\"value\",\"str\"]]]],[[[[42]]]]]";

        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(json);

        await Assert.That(issues.Count).IsEqualTo(1);
        await Assert.That(issues[0].Message).Contains("Expected a string");
    }

    [Test]
    public async Task Validate_accepts_nullable_map_null_and_map_values()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"record\",\"1.0.0\"]],[[\"record\",\"1.0.0\",[[\"scores\",[\"map?\",\"u32\",\"str\"]]]]],[[null],[[[1,\"gold\"]]],[[]]]]";

        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(json);

        await Assert.That(issues.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Validate_rejects_duplicate_map_keys_by_numeric_value()
    {
        const string json = "[[\"IZSD\",\"1.0.0\"],[\"array\",[\"ref\",\"record\",\"1.0.0\"]],[[\"record\",\"1.0.0\",[[\"scores\",[\"map\",\"u32\",\"str\"]]]]],[[[[1,\"first\"],[1,\"second\"]]]]]";

        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(json);

        await Assert.That(issues.Count).IsEqualTo(1);
        await Assert.That(issues[0].Message).Contains("Map keys must not be duplicated");
    }
}
