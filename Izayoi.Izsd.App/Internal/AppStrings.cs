namespace Izayoi.Izsd.App;

using System.Globalization;
using System.Resources;

internal static class AppStrings
{
    private static readonly ResourceManager ResourceManager = new(
        "Izayoi.Izsd.App.Resources.AppStrings",
        typeof(AppStrings).Assembly);

    public static string ApplicationTitle => GetString(nameof(ApplicationTitle));
    public static string ApplicationDescription => GetString(nameof(ApplicationDescription));
    public static string New => GetString(nameof(New));
    public static string Open => GetString(nameof(Open));
    public static string Save => GetString(nameof(Save));
    public static string SaveAs => GetString(nameof(SaveAs));
    public static string Validate => GetString(nameof(Validate));
    public static string FormatJson => GetString(nameof(FormatJson));
    public static string EditorPlaceholder => GetString(nameof(EditorPlaceholder));
    public static string EditorDropFileTypeFailure => GetString(nameof(EditorDropFileTypeFailure));
    public static string ReadyStatus => GetString(nameof(ReadyStatus));
    public static string Unsaved => GetString(nameof(Unsaved));
    public static string NewDocument => GetString(nameof(NewDocument));
    public static string OpenDialogTitle => GetString(nameof(OpenDialogTitle));
    public static string SaveDialogTitle => GetString(nameof(SaveDialogTitle));
    public static string FileTypeDescription => GetString(nameof(FileTypeDescription));
    public static string DefaultFileName => GetString(nameof(DefaultFileName));
    public static string SaveSuccess => GetString(nameof(SaveSuccess));
    public static string ReadBomFailure => GetString(nameof(ReadBomFailure));
    public static string SaveBomFailure => GetString(nameof(SaveBomFailure));
    public static string ValidationSuccess => GetString(nameof(ValidationSuccess));
    public static string DocumentTab => GetString(nameof(DocumentTab));
    public static string ConverterTab => GetString(nameof(ConverterTab));
    public static string ToJson => GetString(nameof(ToJson));
    public static string ToIzsd => GetString(nameof(ToIzsd));
    public static string IzsdPaneTitle => GetString(nameof(IzsdPaneTitle));
    public static string JsonPaneTitle => GetString(nameof(JsonPaneTitle));
    public static string Indent => GetString(nameof(Indent));
    public static string RemoveIndent => GetString(nameof(RemoveIndent));
    public static string IzsdConverterPlaceholder => GetString(nameof(IzsdConverterPlaceholder));
    public static string JsonConverterPlaceholder => GetString(nameof(JsonConverterPlaceholder));
    public static string ConverterReadyStatus => GetString(nameof(ConverterReadyStatus));
    public static string DropBomFailure => GetString(nameof(DropBomFailure));
    public static string CharacterCount(int count) => Format(nameof(CharacterCount), count);
    public static string TypeLossMessage => GetString(nameof(TypeLossMessage));
    public static string IzsdToJsonSuccess => GetString(nameof(IzsdToJsonSuccess));
    public static string JsonToIzsdSuccess => GetString(nameof(JsonToIzsdSuccess));
    public static string UnsavedChangesTitle => GetString(nameof(UnsavedChangesTitle));
    public static string SaveButton => GetString(nameof(SaveButton));
    public static string DiscardButton => GetString(nameof(DiscardButton));
    public static string CancelButton => GetString(nameof(CancelButton));
    public static string SaveChangesPrompt => GetString(nameof(SaveChangesPrompt));

    public static string ReadFailure(string error) => Format(nameof(ReadFailure), error);
    public static string ReadPermissionFailure(string error) => Format(nameof(ReadPermissionFailure), error);
    public static string ReadEncodingFailure(string error) => Format(nameof(ReadEncodingFailure), error);
    public static string FormatFailure(string error) => Format(nameof(FormatFailure), error);
    public static string ConversionFailure(string error) => Format(nameof(ConversionFailure), error);
    public static string DropFileTypeFailure(string extension) => Format(nameof(DropFileTypeFailure), extension);
    public static string DroppedFileSuccess(string name) => Format(nameof(DroppedFileSuccess), name);
    public static string DropReadFailure(string error) => Format(nameof(DropReadFailure), error);
    public static string DropReadPermissionFailure(string error) => Format(nameof(DropReadPermissionFailure), error);
    public static string DropReadEncodingFailure(string error) => Format(nameof(DropReadEncodingFailure), error);
    public static string SaveFailure(string error) => Format(nameof(SaveFailure), error);
    public static string SavePermissionFailure(string error) => Format(nameof(SavePermissionFailure), error);
    public static string SaveEncodingFailure(string error) => Format(nameof(SaveEncodingFailure), error);
    public static string ValidationSummary(int errors, int warnings) => Format(nameof(ValidationSummary), errors, warnings);
    public static string MoreValidationIssues(int count) => Format(nameof(MoreValidationIssues), count);
    public static string UnsavedPath(string name) => Format("UnsavedPathFormat", name, Unsaved);

    private static string GetString(string name) => ResourceManager.GetString(name, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"Missing localization resource '{name}'.");

    private static string Format(string name, params object[] arguments) => string.Format(
        CultureInfo.CurrentCulture,
        GetString(name),
        arguments);
}
