using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using global::Avalonia.Controls;
using global::Avalonia.Platform.Storage;
using global::Avalonia.Threading;

namespace AwA.FluentUI.Avalonia;

/// <summary>
/// Awaits native save-file and folder pickers supplied by an Avalonia top level.
/// These helpers do not open file streams or resolve local paths.
/// </summary>
public static class FluentSaveAndFolderPicker
{

    /// <summary>
    /// Prompts for a file destination with an optional suggested name and typed filters.
    /// Returns null on dismissal; the caller owns any returned storage file.
    /// </summary>
    public static Task<IStorageFile?> SaveFileAsync(
        TopLevel owner,
        string? suggestedFileName = null,
        string? title = null,
        IReadOnlyList<FilePickerFileType>? fileTypeChoices = null,
        string? defaultExtension = null) =>
        SaveFileAsync(owner, new FilePickerSaveOptions
        {
            Title = title,
            SuggestedFileName = suggestedFileName,
            FileTypeChoices = fileTypeChoices,
            DefaultExtension = defaultExtension,
            ShowOverwritePrompt = true,
        });

    /// <summary>
    /// Prompts for a file destination using the native picker options.
    /// The platform decides which optional hints it can honor.
    /// </summary>
    public static Task<IStorageFile?> SaveFileAsync(TopLevel owner, FilePickerSaveOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return RunAsync(
            owner,
            static provider => provider.CanSave,
            "saving a file",
            provider => provider.SaveFilePickerAsync(options));
    }

    /// <summary>
    /// Prompts for one folder. Returns null on dismissal; the caller owns any returned storage folder.
    /// </summary>
    public static async Task<IStorageFolder?> OpenFolderAsync(
        TopLevel owner,
        string? title = null,
        IStorageFolder? suggestedStartLocation = null)
    {
        var folders = await OpenFoldersAsync(owner, new FolderPickerOpenOptions
        {
            Title = title,
            SuggestedStartLocation = suggestedStartLocation,
            AllowMultiple = false,
        });

        for (var index = 1; index < folders.Count; index++)
            folders[index].Dispose();

        return folders.Count == 0 ? null : folders[0];
    }

    /// <summary>
    /// Prompts for folders with native picker options. Dismissal returns an empty list,
    /// and the caller owns any returned storage folders.
    /// </summary>
    public static Task<IReadOnlyList<IStorageFolder>> OpenFoldersAsync(
        TopLevel owner,
        FolderPickerOpenOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return RunAsync(
            owner,
            static provider => provider.CanPickFolder,
            "picking folders",
            provider => provider.OpenFolderPickerAsync(options));
    }

    private static async Task<TResult> RunAsync<TResult>(
        TopLevel owner,
        Func<IStorageProvider, bool> isSupported,
        string description,
        Func<IStorageProvider, Task<TResult>> pickAsync)
    {
        ArgumentNullException.ThrowIfNull(owner);
        Dispatcher.UIThread.VerifyAccess();

        if (!owner.IsVisible)
            throw new InvalidOperationException("Show the picker owner before opening a dialog.");

        var provider = owner.StorageProvider;
        if (!isSupported(provider))
            throw new NotSupportedException($"This top level does not support {description}.");

        using var lease = PickerOwnerGate.Enter(owner);
        return await pickAsync(provider);
    }
}
