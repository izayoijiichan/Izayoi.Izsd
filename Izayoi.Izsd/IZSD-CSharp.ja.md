# C#でのIZSDスキーマ定義

このガイドでは、C#のクラスや構造体からIZSDスキーマを定義し、IZSD文書を読み書きする方法を説明する。IZSD文書の形式と型の詳細は[IZSD 1.0仕様](IZSD-SPEC.md)を参照する。

## スキーマの基本

モデルのクラスまたは構造体に`IzsdSchema`属性を付け、データ識別子とデータバージョンを指定する。公開インスタンスプロパティが、宣言順にスキーマのフィールドとなる。各プロパティの名前とCLR型から、フィールド名とIZSDフィールド型が決まる。

```csharp
using Izayoi.Izsd.Attributes;

[IzsdSchema("com.example.Person", "1.0.0")]
public class Person
{
    public uint Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? Age { get; set; }
}
```

このモデルは、次のフィールド順を持つスキーマに対応する。

```text
[
  ["com.example.Person", "1.0.0", [
    ["id", "u32"],
    ["name", "str"],
    ["age", "i32?"]
  ]]
]
```

`IzsdSchema`のバージョンを省略すると`1.0.0`になる。フィールドの追加・削除・並べ替えや型の変更など、スキーマを変更した場合はデータバージョンを更新する。

## プロパティとフィールド

公開インスタンスプロパティは、CLRの宣言順にスキーマへ追加される。公開getterのあるインデクサーは対象外となる。`[JsonIgnore]`で常に無視するプロパティも対象外となる。シリアライズではこの順序がスキーマのフィールド順とレコード値の順序を決めるため、プロパティ順を変更するとスキーマも変わる。一方、デシリアライズではスキーマのフィールド名に対応するプロパティへ値を割り当てるため、C#プロパティの宣言順は問わない。

既定ではC#プロパティ名がフィールド名になる。`IzsdProperty`属性で、フィールド名を明示できる。

```csharp
[IzsdSchema("com.example.Person", "1.0.0")]
public class Person
{
    [IzsdProperty("display_name")]
    public string DisplayName { get; set; } = string.Empty;
}
```

`IzsdProperty`を指定しない場合、フィールド名には`JsonPropertyName`、シリアライザーオプションの`PropertyNamingPolicy`、C#プロパティ名の順で適用される最初の名前を使う。既定の命名規則はcamelCaseである。デシリアライズ時はスキーマのフィールド名と属性・命名規則に基づいてプロパティを照合するため、プロパティの宣言順をスキーマの順に合わせる必要はない。

## 入れ子のモデル

別のモデルをプロパティとして使う場合、その型にも`IzsdSchema`を指定する。参照先スキーマはシリアライズ時に文書へ含まれる。

```csharp
[IzsdSchema("com.example.Person", "1.0.0")]
public class Person
{
    public string Name { get; set; } = string.Empty;
    public List<Contact> Contacts { get; set; } = [];
}

[IzsdSchema("com.example.Contact", "1.0.0")]
public class Contact
{
    public string Type { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}
```

## CLR型とIZSD型

主な対応は次のとおりである。

| C#型 | IZSD型 |
| --- | --- |
| `string`、`bool` | `str`、`bool` |
| `byte`、`sbyte`、`ushort`、`short`、`uint`、`int`、`ulong`、`long` | `u8`、`i8`、`u16`、`i16`、`u32`、`i32`、`u64`、`i64` |
| `float`、`double`、`decimal` | `f32`、`f64`、`decimal` |
| `Guid`、`DateTimeOffset`、`TimeSpan` | `guid`、`datetimeoffset`、`timespan` |
| `DateOnly`、`TimeOnly`（.NET 6以降） | `date`、`time` |
| `DateTime` | `date`、`time`、`datedime`のいずれか。設定と属性で決まる |
| `List<T>`や`T[]`などのコレクション | `array` |
| `Dictionary<TKey, TValue>` | `map` |
| 別の`IzsdSchema`付きモデル | `ref` |
| 列挙型 | 基底整数型。設定により`str` |

値型のnullable（例：`int?`）は、対応するIZSD型のnullableとなる（例：`i32?`）。Nullable Reference Typesを有効にすると、`string?`や`Contact?`などのnull許容もスキーマに反映される。Nullable Reference Typesを無効にした場合、参照型のnull許容をコンパイラーのメタデータから判別できない。nullを許容しない値型は`null`にできない。

配列の要素型やマップの値型にも、これらの型を指定できる。マップのキーはIZSDの制約に従い、整数型、文字列型、真偽値型に限られる。マップのキーはnullにできない。

列挙型は既定では基底整数型で表現する。`IzsdSerializerOptions.WriteEnumsAsStrings`を`true`にすると、定義済みの列挙名を文字列として表現する。読み書きで同じ設定を使い、実際の値表現に対応するスキーマ型を使用する。

## 日付と時刻

.NET 6以降では、IZSDの`date`と`time`にそれぞれ`DateOnly`と`TimeOnly`を使用できる。`DateTime`を使う場合は、`IzsdSerializerOptions.DateType`と`TimeType`で既定の解釈を選ぶ。`IzsdDate`、`IzsdTime`、`IzsdDateTime`属性をプロパティに指定すると、その`DateTime`値を日付、時刻、または日時として明示できる。これらの属性は配列要素やマップ値にも適用できる。属性を使う場合は、対応するオプションも`DateTime`に設定する。例えば、`IzsdDate`には`DateType`、`IzsdTime`には`TimeType`、`IzsdDateTime`には両方の設定が必要となる。netstandard2.1では日付と時刻のCLR表現に`DateTime`を使用する。

```csharp
[IzsdSchema("com.example.TemporalDateRecord", "1.0.0")]
public class TemporalDateRecord
{
    [IzsdDate]
    public DateTime Date { get; set; }

    [IzsdTime]
    public DateTime StartTime { get; set; }

    [IzsdDateTime]
    public DateTime Timestamp { get; set; }
}
```

IzsdDateTime属性を使うため、シリアライズ時には`DateType`と`TimeType`を`DateTime`に設定する。

```csharp
IzsdSerializerOptions options = new IzsdSerializerOptions
{
    DateType = IzsdDateType.DateTime,
    TimeType = IzsdTimeType.DateTime
};

string document = IzsdSerializer.Serialize(new TemporalDateRecord(), options);
```

## シリアライズとデシリアライズ

単一モデルは単一レコードとして、コレクションは複数レコードとしてシリアライズされる。デシリアライズ時も、文書のルート型に合わせてモデルまたはコレクションを指定する。

```csharp
using Izayoi.Izsd.Serialization;

Person person = new Person
{
    Id = 123,
    Name = "Ingrid",
    Age = 18
};

string singleDocument = IzsdSerializer.Serialize(person);
Person? restoredPerson = IzsdDeserializer.Deserialize<Person>(singleDocument);

List<Person> people = new List<Person> { person };
string collectionDocument = IzsdSerializer.Serialize(people);
List<Person>? restoredPeople = IzsdDeserializer.Deserialize<List<Person>>(collectionDocument);
```

## IzsdSerializerOptions

`IzsdSerializerOptions`はシリアライズ時の設定をまとめるクラスである。次のすべてのプロパティを指定できる。

| プロパティ | 型 | 既定値 | 説明 |
| --- | --- | --- | --- |
| `Version` | `string` | `"1.0.0"` | 出力するIZSDファイルフォーマットのバージョン。 |
| `PropertyNamingPolicy` | `JsonNamingPolicy?` | `JsonNamingPolicy.CamelCase` | 明示的な属性で名前を指定していない場合に適用するJSON命名規則。既定ではC#プロパティ名をcamelCaseに変換する。 |
| `WriteIndented` | `bool` | `false` | 出力JSONをインデントして整形するかどうか。 |
| `WriteEnumsAsStrings` | `bool` | `false` | 列挙値を基底整数値ではなく、定義済みの名前で出力するかどうか。 |
| `DateType` | `IzsdDateType` | .NET 6以降では`DateOnly`、それ以外では`DateTime` | IZSDの日付型を表すCLR型。 |
| `TimeType` | `IzsdTimeType` | .NET 6以降では`TimeOnly`、それ以外では`DateTime` | IZSDの時刻型を表すCLR型。 |

すべての設定を明示する例を次に示す。日付・時刻の既定CLR型は対象フレームワークに合わせて指定する。

```csharp
using System.Text.Json;
using Izayoi.Izsd.Serialization;

IzsdSerializerOptions options = new IzsdSerializerOptions
{
    Version = "1.0.0",
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    WriteIndented = true,
    WriteEnumsAsStrings = true,
#if NET6_0_OR_GREATER
    DateType = IzsdDateType.DateOnly,
    TimeType = IzsdTimeType.TimeOnly
#else
    DateType = IzsdDateType.DateTime,
    TimeType = IzsdTimeType.DateTime
#endif
};

string document = IzsdSerializer.Serialize(person, options);
```

`IzsdDate`、`IzsdTime`、`IzsdDateTime`属性で`DateTime`の型を明示する場合は、該当する`DateType`または`TimeType`も`DateTime`に設定する。`IzsdDateTime`では両方を`DateTime`に設定する。

## IzsdDeserializerOptions

`IzsdDeserializerOptions`はデシリアライズ時の設定をまとめるクラスである。読み込みAPIの文字列、UTF-8バイト列、メモリ、ストリームの各入力で使用できる。

| プロパティ | 型 | 既定値 | 説明 |
| --- | --- | --- | --- |
| `PropertyNameCaseInsensitive` | `bool` | `true` | IZSDフィールド名をCLRプロパティ名と照合するとき、大文字と小文字を区別しないかどうか。 |
| `PropertyNamingPolicy` | `JsonNamingPolicy?` | `null` | CLRプロパティ名に適用する命名規則。スキーマのフィールド名との照合と、読み込むCLRプロパティの対応に使用する。 |
| `MaxDepth` | `int` | `0`（既定の最大深度を使用） | 入力文書と変換後の値に許可する最大深度。`0`は標準の既定値を使用する。 |

例えば、命名規則と最大深度を指定する場合は次のように設定する。

```csharp
using System.Text.Json;
using Izayoi.Izsd.Serialization;

IzsdDeserializerOptions options = new IzsdDeserializerOptions
{
    PropertyNameCaseInsensitive = true,
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    MaxDepth = 128
};

Person? restored = IzsdDeserializer.Deserialize<Person>(document, options);
```

`IzsdSerializerOptions`はシリアライズ時に使用し、デシリアライズ時は`IzsdDeserializerOptions`を使用する。
