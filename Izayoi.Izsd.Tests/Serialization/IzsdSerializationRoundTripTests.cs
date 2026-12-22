namespace Izayoi.Izsd.Serialization.Tests;

using Izayoi.Izsd.Tests.TestModels;
using Izayoi.Izsd.Serialization;
using System.Text.Json;

public class IzsdSerializationRoundTripTests
{
    [Test]
    public async Task Serialize_round_trips_a_model_with_references_arrays_and_maps()
    {
        List<Person> people =
        [
            new Person()
            {
                Id = 123,
                Name = "Ingrid",
                Languages = ["sv", "en"],
                Contacts =
                [
                    new Contact { Type = "email", Value = "ingrid@example.com" },
                    new Contact { Type = "phone", Value = "(555) 123-4567" }
                ],
                Options = ["option1"],
                Scores = new Dictionary<uint, string>
                {
                    [1] = "gold",
                    [2] = "silver"
                },
                Status = RecordStatus.Active
            },
            new Person()
            {
                Id = 124,
                Name = "Zeke",
                Languages = ["en"],
                Contacts = [new Contact { Type = "phone", Value = "(555) 124-0000" }],
                Options = null,
                Status = RecordStatus.Draft
            },
            new Person()
            {
                Id = 125,
                Name = "Sarah",
                Languages = ["en", "ja"],
                Contacts = [new Contact { Type = "email", Value = "sarah@example.com" }],
                Options = ["option1", "option2"],
                Scores = new Dictionary<uint, string>
                {
                    [1] = "gold",
                    [2] = "silver"
                },
                Status = RecordStatus.Archived
            },
            new Person()
            {
                Id = 126,
                Name = "David",
                Options = null,
                Status = RecordStatus.Draft
            }
        ];

        string json = IzsdSerializer.Serialize(people, new IzsdSerializerOptions { WriteIndented = true });
        using JsonDocument document = JsonDocument.Parse(json);
        List<Person>? actual = IzsdDeserializer.Deserialize<List<Person>>(json);

        await Assert.That(document.RootElement[2][0][2][4][1][0].GetString()).IsEqualTo("array?");
        await Assert.That(actual).IsNotNull();
        await Assert.That(actual!.Count).IsEqualTo(4);
        await Assert.That(actual[0].Id).IsEqualTo(123u);
        await Assert.That(actual[0].Name).IsEqualTo("Ingrid");
        await Assert.That(actual[0].Languages[0]).IsEqualTo("sv");
        await Assert.That(actual[0].Languages[1]).IsEqualTo("en");
        await Assert.That(actual[0].Contacts[0].Type).IsEqualTo("email");
        await Assert.That(actual[0].Contacts[0].Value).IsEqualTo("ingrid@example.com");
        await Assert.That(actual[0].Options![0]).IsEqualTo("option1");
        await Assert.That(actual[0].Scores[2]).IsEqualTo("silver");
        await Assert.That(actual[0].Status).IsEqualTo(RecordStatus.Active);
        await Assert.That(actual[1].Id).IsEqualTo(124u);
        await Assert.That(actual[1].Name).IsEqualTo("Zeke");
        await Assert.That(actual[1].Options).IsNull();
        await Assert.That(actual[2].Id).IsEqualTo(125u);
        await Assert.That(actual[2].Name).IsEqualTo("Sarah");
        await Assert.That(actual[3].Id).IsEqualTo(126u);
        await Assert.That(actual[3].Name).IsEqualTo("David");
    }

    [Test]
    public async Task Serialize_round_trips_null_for_person_options()
    {
        List<Person> people = [new Person { Id = 1, Name = "Ingrid", Options = null }];

        string json = IzsdSerializer.Serialize(people);
        using JsonDocument document = JsonDocument.Parse(json);
        List<Person>? actual = IzsdDeserializer.Deserialize<List<Person>>(json);

        await Assert.That(document.RootElement[2][0][2][4][1][0].GetString()).IsEqualTo("array?");
        await Assert.That(document.RootElement[3][0][4].ValueKind).IsEqualTo(JsonValueKind.Null);
        await Assert.That(actual).IsNotNull();
        await Assert.That(actual![0].Options).IsNull();
    }

    [Test]
    public async Task Serialize_round_trips_null_and_values_for_nullable_maps()
    {
        List<NullableMapRecord> records =
        [
            new NullableMapRecord { Scores = null },
            new NullableMapRecord { Scores = new Dictionary<uint, string> { [1] = "gold" } }
        ];

        string json = IzsdSerializer.Serialize(records);
        using JsonDocument document = JsonDocument.Parse(json);
        List<NullableMapRecord>? actual = IzsdDeserializer.Deserialize<List<NullableMapRecord>>(json);

        await Assert.That(document.RootElement[2][0][2][0][1][0].GetString()).IsEqualTo("map?");
        await Assert.That(document.RootElement[3][0][0].ValueKind).IsEqualTo(JsonValueKind.Null);
        await Assert.That(actual).IsNotNull();
        await Assert.That(actual![0].Scores).IsNull();
        await Assert.That(actual[1].Scores![1]).IsEqualTo("gold");
    }

    [Test]
    public async Task Serialize_round_trips_null_and_values_for_nullable_references()
    {
        List<NullableReferenceRecord> records =
        [
            new NullableReferenceRecord { OptionalContact = null },
            new NullableReferenceRecord
            {
                OptionalContact = new Contact { Type = "email", Value = "contact@example.com" }
            }
        ];

        string json = IzsdSerializer.Serialize(records);
        using JsonDocument document = JsonDocument.Parse(json);
        List<NullableReferenceRecord>? actual = IzsdDeserializer.Deserialize<List<NullableReferenceRecord>>(json);

        await Assert.That(document.RootElement[2][0][2][0][1][0].GetString()).IsEqualTo("ref?");
        await Assert.That(document.RootElement[3][0][0].ValueKind).IsEqualTo(JsonValueKind.Null);
        await Assert.That(actual).IsNotNull();
        await Assert.That(actual![0].OptionalContact).IsNull();
        await Assert.That(actual[1].OptionalContact).IsNotNull();
        await Assert.That(actual[1].OptionalContact!.Type).IsEqualTo("email");
        await Assert.That(actual[1].OptionalContact!.Value).IsEqualTo("contact@example.com");
    }

    [Test]
    public async Task Serialize_round_trips_timeonly_and_nullable_values()
    {
        TimeOnly value = new TimeOnly(12, 34, 56).Add(TimeSpan.FromTicks(1234567));
        TimeRecord[] records =
        [
            new TimeRecord { Value = value, OptionalValue = null, Values = [null, TimeOnly.MinValue, TimeOnly.MaxValue] },
            new TimeRecord { Value = TimeOnly.MinValue, OptionalValue = TimeOnly.MaxValue }
        ];

        string json = IzsdSerializer.Serialize(records);
        using JsonDocument document = JsonDocument.Parse(json);
        List<TimeRecord>? actual = IzsdDeserializer.Deserialize<List<TimeRecord>>(json);

        await Assert.That(document.RootElement[2][0][2][0][1].GetString()).IsEqualTo("time");
        await Assert.That(document.RootElement[2][0][2][1][1].GetString()).IsEqualTo("time?");
        await Assert.That(document.RootElement[2][0][2][2][1][1].GetString()).IsEqualTo("time?");
        await Assert.That(document.RootElement[3][0][0].GetString()).IsEqualTo("12:34:56.1234567");
        await Assert.That(document.RootElement[3][0][1].ValueKind).IsEqualTo(JsonValueKind.Null);
        await Assert.That(actual).IsNotNull();
        await Assert.That(actual![0].Value).IsEqualTo(value);
        await Assert.That(actual[0].OptionalValue).IsNull();
        await Assert.That(actual[0].Values[0]).IsNull();
        await Assert.That(actual[0].Values[1]).IsEqualTo(TimeOnly.MinValue);
        await Assert.That(actual[0].Values[2]).IsEqualTo(TimeOnly.MaxValue);
        await Assert.That(actual[1].OptionalValue).IsEqualTo(TimeOnly.MaxValue);
    }

    [Test]
    public async Task Serialize_round_trips_datetime_date_and_time_in_the_same_model()
    {
        DateTime value = new DateTime(2025, 6, 7, 12, 34, 56, DateTimeKind.Utc).AddTicks(1234567);
        DateTime maximum = DateTime.MinValue.AddDays(1).AddTicks(-1);
        DateTimeTimeRecord[] records =
        [
            new DateTimeTimeRecord { Value = value, OptionalValue = null, Values = [null, DateTime.MinValue, DateTime.MaxValue], Date = value, TimesByName = new() { ["start"] = value, ["missing"] = null } },
            new DateTimeTimeRecord { Value = DateTime.MinValue, OptionalValue = DateTime.MaxValue }
        ];
        IzsdSerializerOptions options = new() { DateType = IzsdDateType.DateTime, TimeType = IzsdTimeType.DateTime };

        string json = IzsdSerializer.Serialize(records, options);
        using JsonDocument document = JsonDocument.Parse(json);
        List<DateTimeTimeRecord>? actual = IzsdDeserializer.Deserialize<List<DateTimeTimeRecord>>(json);

        await Assert.That(document.RootElement[2][0][2][0][1].GetString()).IsEqualTo("time");
        await Assert.That(document.RootElement[2][0][2][1][1].GetString()).IsEqualTo("time?");
        await Assert.That(document.RootElement[2][0][2][2][1][1].GetString()).IsEqualTo("time?");
        await Assert.That(document.RootElement[2][0][2][3][1].GetString()).IsEqualTo("date");
        await Assert.That(document.RootElement[2][0][2][4][1][2].GetString()).IsEqualTo("time?");
        await Assert.That(document.RootElement[3][0][0].GetString()).IsEqualTo("12:34:56.1234567");
        await Assert.That(document.RootElement[3][0][3].GetString()).IsEqualTo("2025-06-07");
        await Assert.That(actual).IsNotNull();
        await Assert.That(actual![0].Value).IsEqualTo(DateTime.MinValue.Add(value.TimeOfDay));
        await Assert.That(actual[0].Value.Kind).IsEqualTo(DateTimeKind.Unspecified);
        await Assert.That(actual[0].Date).IsEqualTo(value.Date);
        await Assert.That(actual[0].OptionalValue).IsNull();
        await Assert.That(actual[0].Values[0]).IsNull();
        await Assert.That(actual[0].Values[1]).IsEqualTo(DateTime.MinValue);
        await Assert.That(actual[0].Values[2]).IsEqualTo(maximum);
        await Assert.That(actual[0].TimesByName["start"]).IsEqualTo(DateTime.MinValue.Add(value.TimeOfDay));
        await Assert.That(actual[0].TimesByName["missing"]).IsNull();
        await Assert.That(actual[1].OptionalValue).IsEqualTo(maximum);
    }

    [Test]
    public async Task Serialize_maps_unmarked_datetime_to_time_when_date_uses_dateonly()
    {
        IzsdSerializerOptions options = new() { TimeType = IzsdTimeType.DateTime };
        string json = IzsdSerializer.Serialize(new UnmarkedTimeRecord { Value = DateTime.MaxValue }, options);
        using JsonDocument document = JsonDocument.Parse(json);
        UnmarkedTimeRecord? actual = IzsdDeserializer.Deserialize<UnmarkedTimeRecord>(json);

        await Assert.That(document.RootElement[2][0][2][0][1].GetString()).IsEqualTo("time");
        await Assert.That(actual!.Value).IsEqualTo(DateTime.MinValue.AddDays(1).AddTicks(-1));
    }

    [Test]
    public async Task Serialize_rejects_invalid_time_attributes()
    {
        IzsdSerializerOptions options = new() { TimeType = IzsdTimeType.DateTime };
        IzsdFormatException wrongType = Assert.Throws<IzsdFormatException>(() => IzsdSerializer.Serialize(new InvalidTimeRecord(), options));
        IzsdFormatException wrongOption = Assert.Throws<IzsdFormatException>(() => IzsdSerializer.Serialize(new DateTimeTimeRecord()));
        await Assert.That(wrongType.Message).Contains("must contain DateTime");
        await Assert.That(wrongOption.Message).Contains("requires TimeType");
    }

    [Test]
    public async Task Deserialize_accepts_time_strings_with_variable_fractional_precision()
    {
        foreach (string time in new[] { "00:00:00", "12:34:56.1", "12:34:56.123456", "23:59:59.9999999" })
        {
            string json = $"[[\"IZSD\",\"1.0.0\"],[\"ref\",\"com.example.TimeRecord\",\"1.0.0\"],[[\"com.example.TimeRecord\",\"1.0.0\",[[\"Value\",\"time\"],[\"OptionalValue\",\"time?\"],[\"Values\",[\"array\",\"time?\"]]]]], [\"{time}\",null,[]]]";
            TimeRecord? timeOnly = IzsdDeserializer.Deserialize<TimeRecord>(json);
            DateTimeTimeRecord? dateTime = IzsdDeserializer.Deserialize<DateTimeTimeRecord>(json.Replace("com.example.TimeRecord", "com.example.DateTimeTimeRecord"));
            await Assert.That(timeOnly).IsNotNull();
            await Assert.That(dateTime).IsNotNull();
            await Assert.That(dateTime!.Value).IsEqualTo(DateTime.MinValue.Add(timeOnly!.Value.ToTimeSpan()));
            await Assert.That(dateTime.Value.Kind).IsEqualTo(DateTimeKind.Unspecified);
        }
    }

    [Test]
    public async Task Serialize_round_trips_explicit_date_attributes_with_datetime()
    {
        DateTime value = new(2025, 6, 7, 12, 34, 56, DateTimeKind.Utc);
        ExplicitDateRecord[] records =
        [
            new ExplicitDateRecord { Value = value, OptionalValue = null, Values = [null, value, DateTime.MaxValue], DatesByName = new() { ["date"] = value, ["missing"] = null }, Time = value, UnmarkedDate = value },
            new ExplicitDateRecord { Value = DateTime.MinValue, OptionalValue = DateTime.MaxValue, Values = null }
        ];
        IzsdSerializerOptions options = new() { DateType = IzsdDateType.DateTime, TimeType = IzsdTimeType.DateTime };

        string json = IzsdSerializer.Serialize(records, options);
        using JsonDocument document = JsonDocument.Parse(json);
        List<ExplicitDateRecord>? actual = IzsdDeserializer.Deserialize<List<ExplicitDateRecord>>(json);

        await Assert.That(document.RootElement[2][0][2][0][1].GetString()).IsEqualTo("date");
        await Assert.That(document.RootElement[2][0][2][1][1].GetString()).IsEqualTo("date?");
        await Assert.That(document.RootElement[2][0][2][2][1][0].GetString()).IsEqualTo("array?");
        await Assert.That(document.RootElement[2][0][2][2][1][1].GetString()).IsEqualTo("date?");
        await Assert.That(document.RootElement[2][0][2][3][1][2].GetString()).IsEqualTo("date?");
        await Assert.That(document.RootElement[2][0][2][4][1].GetString()).IsEqualTo("time");
        await Assert.That(document.RootElement[2][0][2][5][1].GetString()).IsEqualTo("date");
        await Assert.That(document.RootElement[3][0][0].GetString()).IsEqualTo("2025-06-07");
        await Assert.That(document.RootElement[3][0][1].ValueKind).IsEqualTo(JsonValueKind.Null);
        await Assert.That(actual).IsNotNull();
        await Assert.That(actual![0].Value).IsEqualTo(value.Date);
        await Assert.That(actual[0].Value.Kind).IsEqualTo(DateTimeKind.Unspecified);
        await Assert.That(actual[0].OptionalValue).IsNull();
        await Assert.That(actual[0].Values![0]).IsNull();
        await Assert.That(actual[0].Values![1]).IsEqualTo(value.Date);
        await Assert.That(actual[0].Values![2]).IsEqualTo(DateTime.MaxValue.Date);
        await Assert.That(actual[0].DatesByName["date"]).IsEqualTo(value.Date);
        await Assert.That(actual[0].DatesByName["missing"]).IsNull();
        await Assert.That(actual[0].Time).IsEqualTo(DateTime.MinValue.Add(value.TimeOfDay));
        await Assert.That(actual[0].UnmarkedDate).IsEqualTo(value.Date);
        await Assert.That(actual[1].OptionalValue).IsEqualTo(DateTime.MaxValue.Date);
        await Assert.That(actual[1].Values).IsNull();
    }

    [Test]
    public async Task Serialize_rejects_invalid_date_attributes()
    {
        IzsdSerializerOptions options = new() { DateType = IzsdDateType.DateTime, TimeType = IzsdTimeType.DateTime };
        IzsdFormatException wrongType = Assert.Throws<IzsdFormatException>(() => IzsdSerializer.Serialize(new InvalidDateRecord(), options));
        IzsdFormatException wrongOption = Assert.Throws<IzsdFormatException>(() => IzsdSerializer.Serialize(new ExplicitDateRecord()));
        IzsdFormatException conflicting = Assert.Throws<IzsdFormatException>(() => IzsdSerializer.Serialize(new ConflictingDateTimeRecord(), options));
        await Assert.That(wrongType.Message).Contains("must contain DateTime");
        await Assert.That(wrongType.Message).Contains("IzsdDateAttribute");
        await Assert.That(wrongOption.Message).Contains("requires DateType");
        await Assert.That(conflicting.Message).Contains("cannot use both");
    }

    [Test]
    public async Task Serialize_round_trips_timespan_and_nullable_values()
    {
        TimeSpan value = new TimeSpan(1, 2, 3, 4).Add(TimeSpan.FromTicks(1));
        TimeSpanRecord[] records =
        [
            new TimeSpanRecord { Value = value, OptionalValue = null, Values = [null, TimeSpan.Zero, TimeSpan.MinValue, TimeSpan.MaxValue, TimeSpan.FromTicks(-1)], Durations = new() { ["negative"] = -value, ["missing"] = null } },
            new TimeSpanRecord { Value = TimeSpan.MinValue, OptionalValue = TimeSpan.MaxValue }
        ];

        string json = IzsdSerializer.Serialize(records);
        using JsonDocument document = JsonDocument.Parse(json);
        List<TimeSpanRecord>? actual = IzsdDeserializer.Deserialize<List<TimeSpanRecord>>(json);

        await Assert.That(document.RootElement[2][0][2][0][1].GetString()).IsEqualTo("timespan");
        await Assert.That(document.RootElement[2][0][2][1][1].GetString()).IsEqualTo("timespan?");
        await Assert.That(document.RootElement[2][0][2][2][1][1].GetString()).IsEqualTo("timespan?");
        await Assert.That(document.RootElement[2][0][2][3][1][2].GetString()).IsEqualTo("timespan?");
        await Assert.That(document.RootElement[3][0][0].GetString()).IsEqualTo("1.02:03:04.0000001");
        await Assert.That(document.RootElement[3][0][1].ValueKind).IsEqualTo(JsonValueKind.Null);
        await Assert.That(document.RootElement[3][0][2][2].GetString()).IsEqualTo("-10675199.02:48:05.4775808");
        await Assert.That(document.RootElement[3][0][2][3].GetString()).IsEqualTo("10675199.02:48:05.4775807");
        await Assert.That(actual).IsNotNull();
        await Assert.That(actual![0].Value).IsEqualTo(value);
        await Assert.That(actual[0].OptionalValue).IsNull();
        await Assert.That(actual[0].Values[0]).IsNull();
        await Assert.That(actual[0].Values[1]).IsEqualTo(TimeSpan.Zero);
        await Assert.That(actual[0].Values[2]).IsEqualTo(TimeSpan.MinValue);
        await Assert.That(actual[0].Values[3]).IsEqualTo(TimeSpan.MaxValue);
        await Assert.That(actual[0].Values[4]).IsEqualTo(TimeSpan.FromTicks(-1));
        await Assert.That(actual[0].Durations["negative"]).IsEqualTo(-value);
        await Assert.That(actual[0].Durations["missing"]).IsNull();
        await Assert.That(actual[1].Value).IsEqualTo(TimeSpan.MinValue);
        await Assert.That(actual[1].OptionalValue).IsEqualTo(TimeSpan.MaxValue);
    }

    [Test]
    public async Task Serialize_round_trips_full_datetime_with_date_and_time_fields()
    {
        DateTime utc = new DateTime(2025, 6, 7, 12, 34, 56, DateTimeKind.Utc).AddTicks(1234567);
        DateTime local = new DateTime(2025, 6, 8, 12, 34, 56, DateTimeKind.Local).AddTicks(1);
        FullDateTimeRecord[] records =
        [
            new FullDateTimeRecord { Value = utc, OptionalValue = null, Values = [null, DateTime.MinValue, DateTime.MaxValue, local], ValuesByName = new() { ["utc"] = utc, ["missing"] = null }, Date = utc, Time = utc },
            new FullDateTimeRecord { Value = local, OptionalValue = utc }
        ];
        IzsdSerializerOptions options = new() { DateType = IzsdDateType.DateTime, TimeType = IzsdTimeType.DateTime };

        string json = IzsdSerializer.Serialize(records, options);
        using JsonDocument document = JsonDocument.Parse(json);
        List<FullDateTimeRecord>? actual = IzsdDeserializer.Deserialize<List<FullDateTimeRecord>>(json);

        await Assert.That(document.RootElement[2][0][2][0][1].GetString()).IsEqualTo("datedime");
        await Assert.That(document.RootElement[2][0][2][1][1].GetString()).IsEqualTo("datedime?");
        await Assert.That(document.RootElement[2][0][2][2][1][1].GetString()).IsEqualTo("datedime?");
        await Assert.That(document.RootElement[2][0][2][3][1][2].GetString()).IsEqualTo("datedime?");
        await Assert.That(document.RootElement[2][0][2][4][1].GetString()).IsEqualTo("date");
        await Assert.That(document.RootElement[2][0][2][5][1].GetString()).IsEqualTo("time");
        await Assert.That(document.RootElement[3][0][0].GetString()).IsEqualTo("2025-06-07T12:34:56.1234567Z");
        await Assert.That(actual).IsNotNull();
        await Assert.That(actual![0].Value).IsEqualTo(utc);
        await Assert.That(actual[0].Value.Kind).IsEqualTo(DateTimeKind.Utc);
        await Assert.That(actual[0].OptionalValue).IsNull();
        await Assert.That(actual[0].Values[0]).IsNull();
        await Assert.That(actual[0].Values[1]).IsEqualTo(DateTime.MinValue);
        await Assert.That(actual[0].Values[1]!.Value.Kind).IsEqualTo(DateTimeKind.Unspecified);
        await Assert.That(actual[0].Values[2]).IsEqualTo(DateTime.MaxValue);
        await Assert.That(actual[0].Values[3]).IsEqualTo(local);
        await Assert.That(actual[0].Values[3]!.Value.Kind).IsEqualTo(DateTimeKind.Local);
        await Assert.That(actual[0].ValuesByName["utc"]).IsEqualTo(utc);
        await Assert.That(actual[0].ValuesByName["missing"]).IsNull();
        await Assert.That(actual[0].Date).IsEqualTo(utc.Date);
        await Assert.That(actual[0].Time).IsEqualTo(DateTime.MinValue.Add(utc.TimeOfDay));
        await Assert.That(actual[1].Value).IsEqualTo(local);
        await Assert.That(actual[1].Value.Kind).IsEqualTo(DateTimeKind.Local);
        await Assert.That(actual[1].OptionalValue).IsEqualTo(utc);
    }

    [Test]
    public async Task Full_datetime_attribute_works_with_default_options_and_explicit_offsets()
    {
        DateTime value = new DateTime(2025, 6, 7, 12, 34, 56, DateTimeKind.Unspecified).AddTicks(1234567);
        string json = IzsdSerializer.Serialize(new SimpleFullDateTimeRecord { Value = value });
        using JsonDocument document = JsonDocument.Parse(json);
        SimpleFullDateTimeRecord? roundTrip = IzsdDeserializer.Deserialize<SimpleFullDateTimeRecord>(json);
        string offsetJson = json.Replace("2025-06-07T12:34:56.1234567", "2025-06-07T12:34:56.1234567+05:30");
        SimpleFullDateTimeRecord? offsetValue = IzsdDeserializer.Deserialize<SimpleFullDateTimeRecord>(offsetJson);

        await Assert.That(document.RootElement[2][0][2][0][1].GetString()).IsEqualTo("datedime");
        await Assert.That(roundTrip!.Value).IsEqualTo(value);
        await Assert.That(roundTrip.Value.Kind).IsEqualTo(DateTimeKind.Unspecified);
        await Assert.That(offsetValue!.Value.Kind).IsEqualTo(DateTimeKind.Local);
        await Assert.That(offsetValue.Value.ToUniversalTime()).IsEqualTo(new DateTimeOffset(value, TimeSpan.FromMinutes(330)).UtcDateTime);
    }

    [Test]
    public async Task Serialize_rejects_invalid_full_datetime_attributes()
    {
        IzsdFormatException wrongType = Assert.Throws<IzsdFormatException>(() => IzsdSerializer.Serialize(new InvalidFullDateTimeRecord()));
        IzsdFormatException conflictingDate = Assert.Throws<IzsdFormatException>(() => IzsdSerializer.Serialize(new ConflictingFullDateTimeRecord()));
        IzsdFormatException conflictingTime = Assert.Throws<IzsdFormatException>(() => IzsdSerializer.Serialize(new ConflictingFullTimeRecord()));
        await Assert.That(wrongType.Message).Contains("must contain DateTime");
        await Assert.That(conflictingDate.Message).Contains("cannot combine");
        await Assert.That(conflictingTime.Message).Contains("cannot combine");
    }

    [Test]
    public async Task Serialize_round_trips_date_and_nullable_date_values()
    {
        DateOnly value = new(2025, 6, 7);
        DateRecord[] records =
        [
            new DateRecord { Value = value, OptionalValue = null },
            new DateRecord { Value = DateOnly.MinValue, OptionalValue = DateOnly.MaxValue }
        ];

        string json = IzsdSerializer.Serialize(records);
        using JsonDocument document = JsonDocument.Parse(json);
        List<DateRecord>? actual = IzsdDeserializer.Deserialize<List<DateRecord>>(json);

        await Assert.That(document.RootElement[2][0][2][0][1].GetString()).IsEqualTo("date");
        await Assert.That(document.RootElement[2][0][2][1][1].GetString()).IsEqualTo("date?");
        await Assert.That(document.RootElement[3][0][0].GetString()).IsEqualTo("2025-06-07");
        await Assert.That(document.RootElement[3][0][1].ValueKind).IsEqualTo(JsonValueKind.Null);
        await Assert.That(actual).IsNotNull();
        await Assert.That(actual![0].Value).IsEqualTo(value);
        await Assert.That(actual[0].OptionalValue).IsNull();
        await Assert.That(actual[1].Value).IsEqualTo(DateOnly.MinValue);
        await Assert.That(actual[1].OptionalValue).IsEqualTo(DateOnly.MaxValue);
    }

    #if NET6_0_OR_GREATER
    [Test]
    public async Task Serialize_round_trips_dates_as_datetime_when_selected()
    {
        DateTime value = new(2025, 6, 7, 0, 0, 0, DateTimeKind.Unspecified);
        DateTimeDateRecord[] records =
        [
            new DateTimeDateRecord { Value = value, OptionalValue = null },
            new DateTimeDateRecord { Value = DateTime.MinValue, OptionalValue = DateTime.MaxValue }
        ];
        IzsdSerializerOptions serializerOptions = new() { DateType = IzsdDateType.DateTime };

        string json = IzsdSerializer.Serialize(records, serializerOptions);
        using JsonDocument document = JsonDocument.Parse(json);
        List<DateTimeDateRecord>? actual = IzsdDeserializer.Deserialize<List<DateTimeDateRecord>>(json);

        await Assert.That(document.RootElement[2][0][2][0][1].GetString()).IsEqualTo("date");
        await Assert.That(document.RootElement[2][0][2][1][1].GetString()).IsEqualTo("date?");
        await Assert.That(document.RootElement[3][0][0].GetString()).IsEqualTo("2025-06-07");
        await Assert.That(document.RootElement[3][0][1].ValueKind).IsEqualTo(JsonValueKind.Null);
        await Assert.That(actual).IsNotNull();
        await Assert.That(actual![0].Value).IsEqualTo(value);
        await Assert.That(actual[0].OptionalValue).IsNull();
        await Assert.That(actual[1].Value).IsEqualTo(DateTime.MinValue);
        await Assert.That(actual[1].OptionalValue).IsEqualTo(DateTime.MaxValue.Date);
        await Assert.That(actual[1].Value.Kind).IsEqualTo(DateTimeKind.Unspecified);
    }
#endif

    [Test]
    public async Task Serialize_round_trips_datetimeoffset_and_nullable_datetimeoffset_values()
    {
        DateTimeOffset value = new(2025, 6, 7, 8, 9, 10, TimeSpan.FromHours(5.5));
        DateTimeOffsetRecord[] records =
        [
            new DateTimeOffsetRecord { Timestamp = value, OptionalTimestamp = null },
            new DateTimeOffsetRecord { Timestamp = value, OptionalTimestamp = value }
        ];

        string json = IzsdSerializer.Serialize(records);
        using JsonDocument document = JsonDocument.Parse(json);
        List<DateTimeOffsetRecord>? actual = IzsdDeserializer.Deserialize<List<DateTimeOffsetRecord>>(json);

        await Assert.That(document.RootElement[2][0][2][0][1].GetString()).IsEqualTo("datetimeoffset");
        await Assert.That(document.RootElement[2][0][2][1][1].GetString()).IsEqualTo("datetimeoffset?");
        await Assert.That(document.RootElement[3][0][0].GetString()).IsEqualTo("2025-06-07T08:09:10+05:30");
        await Assert.That(document.RootElement[3][0][1].ValueKind).IsEqualTo(JsonValueKind.Null);
        await Assert.That(actual).IsNotNull();
        await Assert.That(actual![0].Timestamp).IsEqualTo(value);
        await Assert.That(actual[0].Timestamp.Offset).IsEqualTo(value.Offset);
        await Assert.That(actual[0].OptionalTimestamp).IsNull();
        await Assert.That(actual[1].OptionalTimestamp).IsEqualTo(value);
        await Assert.That(actual[1].OptionalTimestamp!.Value.Offset).IsEqualTo(value.Offset);
    }

    [Test]
    public async Task Serialize_round_trips_decimal_and_nullable_decimal_values()
    {
        DecimalRecord[] records =
        [
            new DecimalRecord { Amount = 1234567890.123456789m, OptionalAmount = null },
            new DecimalRecord { Amount = decimal.MaxValue, OptionalAmount = -0.0000000000000000000000000001m }
        ];

        string json = IzsdSerializer.Serialize(records);
        using JsonDocument document = JsonDocument.Parse(json);
        List<DecimalRecord>? actual = IzsdDeserializer.Deserialize<List<DecimalRecord>>(json);

        await Assert.That(document.RootElement[2][0][2][0][1].GetString()).IsEqualTo("decimal");
        await Assert.That(document.RootElement[2][0][2][1][1].GetString()).IsEqualTo("decimal?");
        await Assert.That(document.RootElement[3][0][0].GetDecimal()).IsEqualTo(records[0].Amount);
        await Assert.That(document.RootElement[3][0][1].ValueKind).IsEqualTo(JsonValueKind.Null);
        await Assert.That(document.RootElement[3][1][0].GetDecimal()).IsEqualTo(records[1].Amount);
        await Assert.That(document.RootElement[3][1][1].GetDecimal()).IsEqualTo(records[1].OptionalAmount!.Value);
        await Assert.That(actual).IsNotNull();
        await Assert.That(actual![0].Amount).IsEqualTo(records[0].Amount);
        await Assert.That(actual[0].OptionalAmount).IsNull();
        await Assert.That(actual[1].Amount).IsEqualTo(records[1].Amount);
        await Assert.That(actual[1].OptionalAmount).IsEqualTo(records[1].OptionalAmount);
    }

    [Test]
    public async Task Serialize_round_trips_guid_and_nullable_guid_values()
    {
        Guid guid = Guid.Parse("d85b1407-351d-4694-9392-03acc5870eb1");
        GuidRecord model = new()
        {
            Id = guid,
            OptionalId = guid
        };

        string json = IzsdSerializer.Serialize(model);
        using JsonDocument document = JsonDocument.Parse(json);
        GuidRecord? actual = IzsdDeserializer.Deserialize<GuidRecord>(json);

        await Assert.That(document.RootElement[2][0][2][0][1].GetString()).IsEqualTo("guid");
        await Assert.That(document.RootElement[2][0][2][1][1].GetString()).IsEqualTo("guid?");
        await Assert.That(document.RootElement[3][0].GetString()).IsEqualTo("d85b1407-351d-4694-9392-03acc5870eb1");
        await Assert.That(document.RootElement[3][1].GetString()).IsEqualTo("d85b1407-351d-4694-9392-03acc5870eb1");
        await Assert.That(actual).IsNotNull();
        await Assert.That(actual!.Id).IsEqualTo(model.Id);
        await Assert.That(actual.OptionalId).IsEqualTo(model.OptionalId);
    }

    [Test]
    public async Task Serialize_round_trips_enum_and_nullable_enum_as_underlying_integer_types()
    {
        EnumRecord model = new EnumRecord
        {
            Status = RecordStatus.Active,
            OptionalStatus = RecordStatus.Archived
        };

        string json = IzsdSerializer.Serialize(model);
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;

        await Assert.That(root[2][0][2][0][1].GetString()).IsEqualTo("u8");
        await Assert.That(root[2][0][2][1][1].GetString()).IsEqualTo("u8?");
        await Assert.That(root[3][0].GetByte()).IsEqualTo((byte)RecordStatus.Active);
        await Assert.That(root[3][1].GetByte()).IsEqualTo((byte)RecordStatus.Archived);

        EnumRecord? actual = IzsdDeserializer.Deserialize<EnumRecord>(json);

        await Assert.That(actual).IsNotNull();
        await Assert.That(actual!.Status).IsEqualTo(RecordStatus.Active);
        await Assert.That(actual.OptionalStatus).IsEqualTo(RecordStatus.Archived);
    }

    [Test]
    public async Task Serialize_writes_enum_names_when_write_enums_as_strings_is_enabled()
    {
        EnumRecord model = new EnumRecord
        {
            Status = RecordStatus.Active,
            OptionalStatus = RecordStatus.Archived
        };

        string json = IzsdSerializer.Serialize(model, new IzsdSerializerOptions
        {
            WriteEnumsAsStrings = true
        });
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;

        await Assert.That(root[2][0][2][0][1].GetString()).IsEqualTo("str");
        await Assert.That(root[2][0][2][1][1].GetString()).IsEqualTo("str?");
        await Assert.That(root[3][0].GetString()).IsEqualTo("Active");
        await Assert.That(root[3][1].GetString()).IsEqualTo("Archived");

        EnumRecord? actual = IzsdDeserializer.Deserialize<EnumRecord>(json);

        await Assert.That(actual).IsNotNull();
        await Assert.That(actual!.Status).IsEqualTo(RecordStatus.Active);
        await Assert.That(actual.OptionalStatus).IsEqualTo(RecordStatus.Archived);
    }

    [Test]
    public async Task Deserialize_round_trips_null_for_nullable_enum()
    {
        EnumRecord model = new EnumRecord
        {
            Status = RecordStatus.Draft,
            OptionalStatus = null
        };

        string json = IzsdSerializer.Serialize(model);
        EnumRecord? actual = IzsdDeserializer.Deserialize<EnumRecord>(json);

        await Assert.That(actual).IsNotNull();
        await Assert.That(actual!.Status).IsEqualTo(RecordStatus.Draft);
        await Assert.That(actual.OptionalStatus).IsNull();
    }
}
