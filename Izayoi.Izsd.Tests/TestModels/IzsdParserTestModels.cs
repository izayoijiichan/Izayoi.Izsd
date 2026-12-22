namespace Izayoi.Izsd.Tests.TestModels;

using Izayoi.Izsd.Serialization.Attributes;

[IzsdSchema("com.example.SimplePerson", "1.0.0")]
public sealed class SimplePerson
{
    public uint Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

[IzsdSchema("com.example.Person", "1.0.0")]
public sealed class Person
{
    public uint Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<string> Languages { get; set; } = [];
    public List<Contact> Contacts { get; set; } = [];
    public List<string>? Options { get; set; }
    public Dictionary<uint, string> Scores { get; set; } = [];
    public RecordStatus Status { get; set; }
}

[IzsdSchema("com.example.Contact", "1.0.0")]
public sealed class Contact
{
    public string Type { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}

public sealed class NamedRecord
{
    public string Name { get; set; } = string.Empty;
}

public sealed class AnnotatedRecord
{
    [IzsdProperty("display_name")]
    public string DisplayName { get; set; } = string.Empty;
}

[IzsdSchema("com.example.EnumRecord", "1.0.0")]
public sealed class EnumRecord
{
    public RecordStatus Status { get; set; }
    public RecordStatus? OptionalStatus { get; set; }
}

[IzsdSchema("com.example.NullableMapRecord", "1.0.0")]
public sealed class NullableMapRecord
{
    public Dictionary<uint, string>? Scores { get; set; }
}

[IzsdSchema("com.example.NullableReferenceRecord", "1.0.0")]
public sealed class NullableReferenceRecord
{
    public Contact? OptionalContact { get; set; }
}

[IzsdSchema("com.example.GuidRecord", "1.0.0")]
public sealed class GuidRecord
{
    public Guid Id { get; set; }
    public Guid? OptionalId { get; set; }
}

[IzsdSchema("com.example.DecimalRecord", "1.0.0")]
public sealed class DecimalRecord
{
    public decimal Amount { get; set; }
    public decimal? OptionalAmount { get; set; }
}

[IzsdSchema("com.example.DateTimeOffsetRecord", "1.0.0")]
public sealed class DateTimeOffsetRecord
{
    public DateTimeOffset Timestamp { get; set; }
    public DateTimeOffset? OptionalTimestamp { get; set; }
}

[IzsdSchema("com.example.DateRecord", "1.0.0")]
public sealed class DateRecord
{
    public DateOnly Value { get; set; }
    public DateOnly? OptionalValue { get; set; }
}

[IzsdSchema("com.example.DateTimeDateRecord", "1.0.0")]
public sealed class DateTimeDateRecord
{
    public DateTime Value { get; set; }
    public DateTime? OptionalValue { get; set; }
}

[IzsdSchema("com.example.TimeRecord", "1.0.0")]
public sealed class TimeRecord
{
    public TimeOnly Value { get; set; }
    public TimeOnly? OptionalValue { get; set; }
    public List<TimeOnly?> Values { get; set; } = [];
}

[IzsdSchema("com.example.DateTimeTimeRecord", "1.0.0")]
public sealed class DateTimeTimeRecord
{
    [IzsdTime]
    public DateTime Value { get; set; }
    [IzsdTime]
    public DateTime? OptionalValue { get; set; }
    [IzsdTime]
    public List<DateTime?> Values { get; set; } = [];
    public DateTime Date { get; set; }
    [IzsdTime]
    public Dictionary<string, DateTime?> TimesByName { get; set; } = [];
}

[IzsdSchema("com.example.UnmarkedTimeRecord", "1.0.0")]
public sealed class UnmarkedTimeRecord
{
    public DateTime Value { get; set; }
}

[IzsdSchema("com.example.InvalidTimeRecord", "1.0.0")]
public sealed class InvalidTimeRecord
{
    [IzsdTime]
    public string Value { get; set; } = string.Empty;
}

[IzsdSchema("com.example.ExplicitDateRecord", "1.0.0")]
public sealed class ExplicitDateRecord
{
    [IzsdDate]
    public DateTime Value { get; set; }
    [IzsdDate]
    public DateTime? OptionalValue { get; set; }
    [IzsdDate]
    public List<DateTime?>? Values { get; set; }
    [IzsdDate]
    public Dictionary<string, DateTime?> DatesByName { get; set; } = [];
    [IzsdTime]
    public DateTime Time { get; set; }
    public DateTime UnmarkedDate { get; set; }
}

[IzsdSchema("com.example.InvalidDateRecord", "1.0.0")]
public sealed class InvalidDateRecord
{
    [IzsdDate]
    public List<string> Values { get; set; } = [];
}

[IzsdSchema("com.example.ConflictingDateTimeRecord", "1.0.0")]
public sealed class ConflictingDateTimeRecord
{
    [IzsdDate]
    [IzsdTime]
    public DateTime Value { get; set; }
}

[IzsdSchema("com.example.FullDateTimeRecord", "1.0.0")]
public sealed class FullDateTimeRecord
{
    [IzsdDateTime]
    public DateTime Value { get; set; }
    [IzsdDateTime]
    public DateTime? OptionalValue { get; set; }
    [IzsdDateTime]
    public List<DateTime?> Values { get; set; } = [];
    [IzsdDateTime]
    public Dictionary<string, DateTime?> ValuesByName { get; set; } = [];
    [IzsdDate]
    public DateTime Date { get; set; }
    [IzsdTime]
    public DateTime Time { get; set; }
}

[IzsdSchema("com.example.SimpleFullDateTimeRecord", "1.0.0")]
public sealed class SimpleFullDateTimeRecord
{
    [IzsdDateTime]
    public DateTime Value { get; set; }
}

[IzsdSchema("com.example.TimeSpanRecord", "1.0.0")]
public sealed class TimeSpanRecord
{
    public TimeSpan Value { get; set; }
    public TimeSpan? OptionalValue { get; set; }
    public List<TimeSpan?> Values { get; set; } = [];
    public Dictionary<string, TimeSpan?> Durations { get; set; } = [];
}

[IzsdSchema("com.example.InvalidFullDateTimeRecord", "1.0.0")]
public sealed class InvalidFullDateTimeRecord
{
    [IzsdDateTime]
    public string Value { get; set; } = string.Empty;
}

[IzsdSchema("com.example.ConflictingFullDateTimeRecord", "1.0.0")]
public sealed class ConflictingFullDateTimeRecord
{
    [IzsdDateTime]
    [IzsdDate]
    public DateTime Value { get; set; }
}

[IzsdSchema("com.example.ConflictingFullTimeRecord", "1.0.0")]
public sealed class ConflictingFullTimeRecord
{
    [IzsdDateTime]
    [IzsdTime]
    public DateTime Value { get; set; }
}
