namespace Izayoi.Izsd.App;

using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using Izayoi.Izsd.Conversion;
using Izayoi.Izsd.Validation;
using System.Text;
using System.Text.Json;

public partial class MainWindow : Window
{
    private string? _filePath;
    private bool _isDirty;
    private bool _isLoading;

    public MainWindow()
    {
        InitializeComponent();
        ApplyLocalization();
        ConfigureConverterFileDrop();
        Editor.TextChanged += Editor_TextChanged;
        IzsdInput.TextChanged += ConverterInput_TextChanged;
        JsonOutput.TextChanged += ConverterInput_TextChanged;
        UpdateConverterCharacterCounts();
        UpdateTitle();
    }

    private void ApplyLocalization()
    {
        NewButton.Content = AppStrings.New;
        OpenButton.Content = AppStrings.Open;
        SaveButton.Content = AppStrings.Save;
        SaveAsButton.Content = AppStrings.SaveAs;
        ValidateButton.Content = AppStrings.Validate;
        FormatButton.Content = AppStrings.FormatJson;
        Editor.PlaceholderText = AppStrings.EditorPlaceholder;
        DocumentTab.Header = AppStrings.DocumentTab;
        ConverterTab.Header = AppStrings.ConverterTab;
        ToolTip.SetTip(LeftArrowButton, AppStrings.ToIzsd);
        ToolTip.SetTip(RightArrowButton, AppStrings.ToJson);
        IzsdPaneTitle.Text = AppStrings.IzsdPaneTitle;
        JsonPaneTitle.Text = AppStrings.JsonPaneTitle;
        IzsdIndentButton.Content = AppStrings.Indent;
        IzsdUnindentButton.Content = AppStrings.RemoveIndent;
        JsonIndentButton.Content = AppStrings.Indent;
        JsonUnindentButton.Content = AppStrings.RemoveIndent;
        IzsdInput.PlaceholderText = AppStrings.IzsdConverterPlaceholder;
        JsonOutput.PlaceholderText = AppStrings.JsonConverterPlaceholder;
        TypeLossWarningText.Text = AppStrings.TypeLossMessage;
        IzsdCharacterCount.Text = AppStrings.CharacterCount(0);
        JsonCharacterCount.Text = AppStrings.CharacterCount(0);
        ConverterStatusText.Text = AppStrings.ConverterReadyStatus;
        StatusText.Text = AppStrings.ReadyStatus;
    }

    private void ConfigureConverterFileDrop()
    {
        DragDrop.SetAllowDrop(Editor, true);
        DragDrop.AddDragOverHandler(Editor, Editor_DragOver);
        DragDrop.AddDropHandler(Editor, Editor_Drop);
        DragDrop.SetAllowDrop(IzsdInput, true);
        DragDrop.AddDragOverHandler(IzsdInput, IzsdInput_DragOver);
        DragDrop.AddDropHandler(IzsdInput, IzsdInput_Drop);
        DragDrop.SetAllowDrop(JsonOutput, true);
        DragDrop.AddDragOverHandler(JsonOutput, JsonOutput_DragOver);
        DragDrop.AddDropHandler(JsonOutput, JsonOutput_Drop);
    }

    private static IStorageFile? GetDroppedFile(DragEventArgs e, params string[] extensions)
    {
        IStorageItem[]? items = e.DataTransfer.TryGetFiles();
        if (items is not { Length: 1 } || items[0] is not IStorageFile file
            || !extensions.Contains(Path.GetExtension(file.Name), StringComparer.OrdinalIgnoreCase))
        {
            return null;
        }

        return file;
    }

    private void Editor_DragOver(object? sender, DragEventArgs e) =>
        SetDragEffect(e, ".izsd", ".json");

    private async void Editor_Drop(object? sender, DragEventArgs e) =>
        await LoadDroppedEditorFileAsync(e);

    private async Task LoadDroppedEditorFileAsync(DragEventArgs e)
    {
        e.Handled = true;
        IStorageFile? file = GetDroppedFile(e, ".izsd", ".json");
        if (file is null)
        {
            StatusText.Text = AppStrings.EditorDropFileTypeFailure;
            return;
        }
        if (!await ConfirmContinueAsync())
        {
            return;
        }

        try
        {
            await using Stream stream = await file.OpenReadAsync();
            using StreamReader reader = new StreamReader(stream, new UTF8Encoding(false, true), detectEncodingFromByteOrderMarks: false);
            string text = await reader.ReadToEndAsync();
            if (text.Length > 0 && text[0] == '\uFEFF')
            {
                StatusText.Text = AppStrings.ReadBomFailure;
                return;
            }

            SetEditorText(text);
            _filePath = file.Path.LocalPath;
            _isDirty = false;
            UpdateTitle();
            ValidateDocument();
        }
        catch (IOException exception)
        {
            StatusText.Text = AppStrings.ReadFailure(exception.Message);
        }
        catch (UnauthorizedAccessException exception)
        {
            StatusText.Text = AppStrings.ReadPermissionFailure(exception.Message);
        }
        catch (DecoderFallbackException exception)
        {
            StatusText.Text = AppStrings.ReadEncodingFailure(exception.Message);
        }
    }

    private void IzsdInput_DragOver(object? sender, DragEventArgs e) =>
        SetDragEffect(e, ".izsd");

    private void JsonOutput_DragOver(object? sender, DragEventArgs e) =>
        SetDragEffect(e, ".json");

    private static void SetDragEffect(DragEventArgs e, params string[] extensions)
    {
        e.DragEffects = GetDroppedFile(e, extensions) is null ? DragDropEffects.None : DragDropEffects.Copy;
        e.Handled = true;
    }

    private async void IzsdInput_Drop(object? sender, DragEventArgs e) =>
        await LoadDroppedFileAsync(e, ".izsd", IzsdInput);

    private async void JsonOutput_Drop(object? sender, DragEventArgs e) =>
        await LoadDroppedFileAsync(e, ".json", JsonOutput);

    private async Task LoadDroppedFileAsync(DragEventArgs e, string extension, TextBox target)
    {
        e.Handled = true;
        IStorageFile? file = GetDroppedFile(e, extension);
        if (file is null)
        {
            ConverterStatusText.Text = AppStrings.DropFileTypeFailure(extension);
            return;
        }

        try
        {
            await using Stream stream = await file.OpenReadAsync();
            using StreamReader reader = new StreamReader(stream, new UTF8Encoding(false, true), detectEncodingFromByteOrderMarks: false);
            string text = await reader.ReadToEndAsync();
            if (text.Length > 0 && text[0] == '\uFEFF')
            {
                ConverterStatusText.Text = AppStrings.DropBomFailure;
                return;
            }

            target.Text = text;
            ConverterStatusText.Text = AppStrings.DroppedFileSuccess(file.Name);
        }
        catch (IOException exception)
        {
            ConverterStatusText.Text = AppStrings.DropReadFailure(exception.Message);
        }
        catch (UnauthorizedAccessException exception)
        {
            ConverterStatusText.Text = AppStrings.DropReadPermissionFailure(exception.Message);
        }
        catch (DecoderFallbackException exception)
        {
            ConverterStatusText.Text = AppStrings.DropReadEncodingFailure(exception.Message);
        }
    }

    private void ConverterInput_TextChanged(object? sender, TextChangedEventArgs e) =>
        UpdateConverterCharacterCounts();

    private void UpdateConverterCharacterCounts()
    {
        int izsdCount = (IzsdInput.Text ?? string.Empty).Length;
        int jsonCount = (JsonOutput.Text ?? string.Empty).Length;
        IzsdCharacterCount.Text = AppStrings.CharacterCount(izsdCount);
        JsonCharacterCount.Text = AppStrings.CharacterCount(jsonCount);

        int total = izsdCount + jsonCount;
        int izsdPercent = total == 0 ? 0 : (int)Math.Round(izsdCount * 100d / total, MidpointRounding.AwayFromZero);
        int jsonPercent = total == 0 ? 0 : 100 - izsdPercent;
        CharacterRatioBar.ColumnDefinitions[0].Width = new GridLength(izsdCount, GridUnitType.Star);
        CharacterRatioBar.ColumnDefinitions[1].Width = new GridLength(jsonCount, GridUnitType.Star);
        IzsdRatioText.Text = $"{izsdPercent}%";
        JsonRatioText.Text = $"{jsonPercent}%";
    }

    private void Editor_TextChanged(object? sender, TextChangedEventArgs e)
    {
        if (!_isLoading)
        {
            _isDirty = true;
            UpdateTitle();
        }
    }

    private async void New_Click(object? sender, RoutedEventArgs e)
    {
        if (!await ConfirmContinueAsync())
        {
            return;
        }

        _filePath = null;
        SetEditorText(AppSampleDocument.Value);
        _isDirty = false;
        UpdateTitle();
        ValidateDocument();
    }

    private async void Open_Click(object? sender, RoutedEventArgs e)
    {
        if (!await ConfirmContinueAsync())
        {
            return;
        }

        IReadOnlyList<IStorageFile> files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = AppStrings.OpenDialogTitle,
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType(AppStrings.FileTypeDescription) { Patterns = ["*.izsd", "*.json"] }
            ]
        });

        if (files.Count == 0)
        {
            return;
        }

        try
        {
            await using Stream stream = await files[0].OpenReadAsync();
            using StreamReader reader = new StreamReader(stream, new UTF8Encoding(false, true), detectEncodingFromByteOrderMarks: false);
            string text = await reader.ReadToEndAsync();
            if (text.Length > 0 && text[0] == '\uFEFF')
            {
                StatusText.Text = AppStrings.ReadBomFailure;
                return;
            }
            SetEditorText(text);
            _filePath = files[0].Path.LocalPath;
            _isDirty = false;
            UpdateTitle();
            ValidateDocument();
        }
        catch (IOException exception)
        {
            StatusText.Text = AppStrings.ReadFailure(exception.Message);
        }
        catch (UnauthorizedAccessException exception)
        {
            StatusText.Text = AppStrings.ReadPermissionFailure(exception.Message);
        }
        catch (DecoderFallbackException exception)
        {
            StatusText.Text = AppStrings.ReadEncodingFailure(exception.Message);
        }
    }

    private async void Save_Click(object? sender, RoutedEventArgs e) => await SaveDocumentAsync();

    private async void SaveAs_Click(object? sender, RoutedEventArgs e) => await SaveDocumentAsync(forcePicker: true);

    private void Validate_Click(object? sender, RoutedEventArgs e) => ValidateDocument();

    private void Format_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(Editor.Text ?? string.Empty);
            string formatted = JsonSerializer.Serialize(document.RootElement, new JsonSerializerOptions { WriteIndented = true });
            SetEditorText(formatted + Environment.NewLine);
            _isDirty = true;
            UpdateTitle();
            ValidateDocument();
        }
        catch (JsonException exception)
        {
            StatusText.Text = AppStrings.FormatFailure(exception.Message);
        }
    }

    private void IzsdIndent_Click(object? sender, RoutedEventArgs e) =>
        FormatConverterDocument(IzsdInput, indented: true);

    private void IzsdUnindent_Click(object? sender, RoutedEventArgs e) =>
        FormatConverterDocument(IzsdInput, indented: false);

    private void JsonIndent_Click(object? sender, RoutedEventArgs e) =>
        FormatConverterDocument(JsonOutput, indented: true);

    private void JsonUnindent_Click(object? sender, RoutedEventArgs e) =>
        FormatConverterDocument(JsonOutput, indented: false);

    private void FormatConverterDocument(TextBox textBox, bool indented)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(textBox.Text ?? string.Empty);
            textBox.Text = JsonSerializer.Serialize(document.RootElement, new JsonSerializerOptions { WriteIndented = indented });
        }
        catch (JsonException exception)
        {
            ConverterStatusText.Text = AppStrings.FormatFailure(exception.Message);
        }
    }

    private void ToJson_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            string converted = IzsdConverter.ToJson(IzsdInput.Text ?? string.Empty);
            JsonOutput.Text = converted;
            ConverterStatusText.Text = AppStrings.IzsdToJsonSuccess;
        }
        catch (FormatException exception)
        {
            ConverterStatusText.Text = AppStrings.ConversionFailure(exception.Message);
        }
        catch (JsonException exception)
        {
            ConverterStatusText.Text = AppStrings.ConversionFailure(exception.Message);
        }
    }

    private void ToIzsd_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            IzsdInput.Text = IzsdConverter.ToIzsd(JsonOutput.Text ?? string.Empty);
            ConverterStatusText.Text = AppStrings.JsonToIzsdSuccess;
        }
        catch (FormatException exception)
        {
            ConverterStatusText.Text = AppStrings.ConversionFailure(exception.Message);
        }
        catch (JsonException exception)
        {
            ConverterStatusText.Text = AppStrings.ConversionFailure(exception.Message);
        }
    }

    private async Task<bool> SaveDocumentAsync(bool forcePicker = false)
    {
        string? path = _filePath;
        if (forcePicker || path is null)
        {
            IStorageFile? file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = AppStrings.SaveDialogTitle,
                SuggestedFileName = path is null ? AppStrings.DefaultFileName : Path.GetFileName(path),
                DefaultExtension = "izd",
                FileTypeChoices =
                [
                    new FilePickerFileType(AppStrings.FileTypeDescription) { Patterns = ["*.izsd", "*.json"] }
                ]
            });

            if (file is null)
            {
                return false;
            }
            path = file.Path.LocalPath;
        }

        try
        {
            string text = Editor.Text ?? string.Empty;
            if (text.Length > 0 && text[0] == '\uFEFF')
            {
                StatusText.Text = AppStrings.SaveBomFailure;
                return false;
            }
            byte[] content = new UTF8Encoding(false, true).GetBytes(text);
            await File.WriteAllBytesAsync(path, content);
            _filePath = path;
            _isDirty = false;
            UpdateTitle();
            StatusText.Text = AppStrings.SaveSuccess;
            return true;
        }
        catch (IOException exception)
        {
            StatusText.Text = AppStrings.SaveFailure(exception.Message);
        }
        catch (UnauthorizedAccessException exception)
        {
            StatusText.Text = AppStrings.SavePermissionFailure(exception.Message);
        }
        catch (EncoderFallbackException exception)
        {
            StatusText.Text = AppStrings.SaveEncodingFailure(exception.Message);
        }

        return false;
    }

    private void ValidateDocument()
    {
        IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(Editor.Text ?? string.Empty);
        int errors = issues.Count(issue => issue.Severity == IzsdValidationSeverity.Error);
        int warnings = issues.Count - errors;

        if (issues.Count == 0)
        {
            StatusText.Text = AppStrings.ValidationSuccess;
            return;
        }

        string summary = AppStrings.ValidationSummary(errors, warnings);
        string details = string.Join(" | ", issues.Take(4).Select(issue => issue.ToString()));
        if (issues.Count > 4)
        {
            details += $" | {AppStrings.MoreValidationIssues(issues.Count - 4)}";
        }
        StatusText.Text = $"{summary} — {details}";
    }

    private async Task<bool> ConfirmContinueAsync()
    {
        if (!_isDirty)
        {
            return true;
        }

        Window dialog = new()
        {
            Title = AppStrings.UnsavedChangesTitle,
            Width = 420,
            Height = 190,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        Button saveButton = new() { Content = AppStrings.SaveButton };
        Button discardButton = new() { Content = AppStrings.DiscardButton };
        Button cancelButton = new() { Content = AppStrings.CancelButton };
        saveButton.Click += async (_, _) =>
        {
            if (await SaveDocumentAsync())
            {
                dialog.Close(true);
            }
        };
        discardButton.Click += (_, _) => dialog.Close(true);
        cancelButton.Click += (_, _) => dialog.Close(false);
        dialog.Content = new StackPanel
        {
            Margin = new Avalonia.Thickness(20),
            Spacing = 18,
            Children =
            {
                new TextBlock
                {
                    Text = AppStrings.SaveChangesPrompt,
                    TextWrapping = Avalonia.Media.TextWrapping.Wrap
                },
                new StackPanel
                {
                    Orientation = Avalonia.Layout.Orientation.Horizontal,
                    HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
                    Spacing = 8,
                    Children = { saveButton, discardButton, cancelButton }
                }
            }
        };
        return await dialog.ShowDialog<bool>(this);
    }

    private void SetEditorText(string text)
    {
        _isLoading = true;
        Editor.Text = text;
        _isLoading = false;
    }

    private void UpdateTitle()
    {
        string name = _filePath is null ? AppStrings.NewDocument : Path.GetFileName(_filePath);
        PathText.Text = _isDirty ? AppStrings.UnsavedPath(name) : name;
        string marker = _isDirty ? "*" : string.Empty;
        Title = $"{marker}{name} - {AppStrings.ApplicationTitle}";
    }
}