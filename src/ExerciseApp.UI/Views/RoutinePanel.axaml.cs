using System.Text;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using ExerciseApp.Core.Models;
using ExerciseApp.Core.Services;
using ExerciseApp.ViewModels;

namespace ExerciseApp.Views;

public partial class RoutinePanel : UserControl
{
    public RoutinePanel() => InitializeComponent();

    private TopLevel? Host => TopLevel.GetTopLevel(this);

    private void OnSaveClick(object? sender, RoutedEventArgs e) => SaveButton.Flyout?.Hide();

    private MainViewModel? Vm => DataContext as MainViewModel;

    private async void OnCopyClick(object? sender, RoutedEventArgs e)
    {
        if (Vm is not { Plan: { } plan } vm) return;
        if (Host?.Clipboard is { } clipboard)
        {
            await clipboard.SetTextAsync(RoutineExporter.Export(plan, ExportFormat.Text));
            vm.Status = "Routine copied to the clipboard.";
        }
    }

    private async void OnExportClick(object? sender, RoutedEventArgs e)
    {
        if (Vm is not { Plan: { } plan } vm) return;
        if (sender is not MenuItem { Tag: string tag } || !Enum.TryParse<ExportFormat>(tag, out var format)) return;

        try
        {
            var ext = RoutineExporter.Extension(format);
            var file = await Host!.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Export routine",
                SuggestedFileName = RoutineExporter.SuggestedFileName(plan) + ext,
                DefaultExtension = ext.TrimStart('.'),
                ShowOverwritePrompt = true,
                FileTypeChoices = [new FilePickerFileType(format.ToString()) { Patterns = [$"*{ext}"] }],
            });
            if (file is null) return; // cancelled

            await using var stream = await file.OpenWriteAsync();
            stream.SetLength(0);
            await using var writer = new StreamWriter(stream, new UTF8Encoding(false));
            await writer.WriteAsync(RoutineExporter.Export(plan, format));
            vm.Status = $"Saved to {file.TryGetLocalPath() ?? file.Name}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            vm.Status = $"Couldn't save the file: {ex.Message}";
        }
    }

    /// <summary>Opens a print-friendly page in the default browser, where Print → Save as PDF works.</summary>
    private async void OnPrintClick(object? sender, RoutedEventArgs e)
    {
        if (Vm is not { Plan: { } plan } vm) return;
        try
        {
            var dir = Directory.CreateTempSubdirectory("musclefocus-").FullName;
            var path = Path.Combine(dir, RoutineExporter.SuggestedFileName(plan) + ".html");
            await File.WriteAllTextAsync(path, RoutineExporter.Export(plan, ExportFormat.Html), new UTF8Encoding(false));

            var item = await Host!.StorageProvider.TryGetFileFromPathAsync(path);
            if (item is not null && await Host!.Launcher.LaunchFileAsync(item))
                vm.Status = "Opened in your browser. Use Print and choose Save as PDF.";
            else
                vm.Status = $"Couldn't open a browser. The page was saved to {path}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            vm.Status = $"Couldn't create the print view: {ex.Message}";
        }
    }
}
