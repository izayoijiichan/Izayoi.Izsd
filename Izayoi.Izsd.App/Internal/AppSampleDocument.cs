namespace Izayoi.Izsd.App;

internal static class AppSampleDocument
{
    public const string Value = """
        [
          ["IZSD", "1.0.0"],
          ["array", ["ref", "com.example.Person", "1.0.0"]],
          [
            ["com.example.Person", "1.0.0", [
              ["id", "u32"],
              ["name", "str"],
              ["languages", ["array", "str"]],
              ["contacts", ["array", ["ref", "com.example.Contact", "1.0.0"]]],
              ["options", ["array?", "str"]],
              ["scores", ["map", "u32", "str"]],
              ["status", "str"]
            ]],
            ["com.example.Contact", "1.0.0", [
              ["type", "str"],
              ["value", "str"]
            ]]
          ],
          [
            [123, "Ingrid", ["sv", "en"], [["email", "ingrid@example.com"], ["phone", "(555) 123-4567"]], ["option1"], [[1, "gold"], [2, "silver"]], "Active"],
            [124, "Zeke", ["en"], [["phone", "(555) 124-0000"]], null, [], "Draft"],
            [125, "Sarah", ["en", "ja"], [["email", "sarah@example.com"]], ["option1", "option2"], [[1, "gold"], [2, "silver"]], "Archived"],
            [126, "David", [], [], null, [], "Draft"]
          ]
        ]
        """;
}
