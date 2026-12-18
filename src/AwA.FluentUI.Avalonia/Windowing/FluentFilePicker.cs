using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using global::Avalonia.Controls;
using global::Avalonia.Platform.Storage;
using global::Avalonia.Threading;

namespace AwA.FluentUI.Avalonia;

/// <summary>Opens file pickers using the storage provider of the calling window or top level.</summary>
public static class FluentFilePicker
{
    // Native modal dialogs may pump the UI loop. Guard double invocations on the same owner
    // without holding a process-wide owner reference or using the foreground window.

    /// <summary>
    /// Awaits a single-file picker from the Avalonia UI thread. Returns <see langword="null"/>
    /// when the user cancels. The caller owns any returned storage item.
    /// </summary>
    public static async Task<IStorageFile?> OpenFileAsync(
        TopLevel owner,
        string? title = null,
        IReadOnlyList<FilePickerFileType>? fileTypeFilter = null)
    {
        var files = await OpenFilesAsync(owner, new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            FileTypeFilter = fileTypeFilter,
        });

        if (files.Count == 0)
            return null;

        for (var index = 1; index < files.Count; index++)
            files[index].Dispose();

        return files[0];
    }

    /// <summary>
    /// Awaits a file picker owned by a displayed Avalonia top level. Cancellation by the
    /// user yields an empty list; an unsupported picker raises <see cref="NotSupportedException"/>.
    /// The caller owns the returned storage items. This method does not open or read them.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The caller is not on the Avalonia UI thread, the owner is not displayed, or a picker is already open on the owner.
    /// </exception>
    public static async Task<IReadOnlyList<IStorageFile>> OpenFilesAsync(
        TopLevel owner,
        FilePickerOpenOptions options)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(options);
        Dispatcher.UIThread.VerifyAccess();

        if (!owner.IsVisible)
            throw new InvalidOperationException("Show the file picker owner before opening a dialog.");

        var provider = owner.StorageProvider;
        if (!provider.CanOpen)
            throw new NotSupportedException("This top level does not support opening a file picker.");

        using var lease = PickerOwnerGate.Enter(owner);
        return await provider.OpenFilePickerAsync(options);
    }
}
