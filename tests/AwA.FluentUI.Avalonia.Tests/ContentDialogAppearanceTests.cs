using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Windows.Input;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Media;
using global::Avalonia.Platform;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class ContentDialogAppearanceTests
{
    [AvaloniaFact]
    public async Task SavePlateUsesAwASectionsAndNativeOwnerModalAt192Dpi()
    {
        AwATheme.Install(Application.Current!);
        var owner = MakeOwner(680, 470, ThemeVariant.Light);
        owner.SetRenderScaling(2);
        Flush(owner);
        try
        {
            var dialog = new ContentDialog
            {
                Title = "Save changes",
                Content = new StackPanel
                {
                    Width = 270,
                    Children =
                    {
                        new TextBlock { Text = "Your changes will be saved.", LineHeight = 19, FontSize = 14 },
                        new CheckBox("Do not ask again") { ReduceMotion = true },
                    },
                },
                PrimaryButtonText = "Save",
                SecondaryButtonText = "Do not save",
                CloseButtonText = "Cancel",
                DefaultButton = ContentDialogButton.Primary,
            };

            var completion = dialog.ShowDialogAsync(owner);
            var modal = Assert.Single(owner.OwnedWindows);
            modal.SetRenderScaling(2);
            Flush(modal);
            Assert.Equal(WindowDecorations.None, modal.WindowDecorations);
            Assert.Equal(2, modal.RenderScaling);
            Assert.Equal(owner.ClientSize, modal.ClientSize);
            var plate = Part<Border>(modal, "PART_AwAContentDialogPlate");
            var body = Part<Border>(modal, "PART_AwAContentDialogBody");
            var footer = Part<Border>(modal, "PART_AwAContentDialogFooter");
            Assert.Equal(new CornerRadius(8), plate.CornerRadius);
            Assert.Equal(new Thickness(1), plate.BorderThickness);
            Assert.Equal(320, plate.Bounds.Width, 0.5);
            Assert.InRange(plate.Bounds.Height, 219, 223);
            Assert.Equal(modal.ClientSize.Width / 2, plate.Bounds.Center.X, 0.5);
            Assert.Equal(modal.ClientSize.Height / 2, plate.Bounds.Center.Y, 0.5);
            Assert.Equal(new Thickness(24), footer.Padding);
            Assert.Equal(new Thickness(0, 1, 0, 0), footer.BorderThickness);
            var buttonRow = Part<Grid>(modal, "PART_AwAContentDialogActions");
            Assert.Equal(8, buttonRow.ColumnSpacing);
            var buttons = buttonRow.Children.OfType<Button>().ToArray();
            Assert.Equal(3, buttons.Length);
            Assert.All(buttons, action => Assert.Equal(buttons[0].Bounds.Width, action.Bounds.Width, 0.5));
            Assert.Equal(new[] { true, false, false }, buttons.Select(action => action.IsAccent));
            Assert.Same(buttons[0], modal.FocusManager.GetFocusedElement());
            Assert.Equal(Colors.White, PixelAt(modal, body, new Point(10, 20)));
            Assert.Equal(Color.FromRgb(243, 243, 243), PixelAt(modal, footer, new Point(10, 16)));

            Invoke(buttons[^1]);
            Assert.Equal(ContentDialogResult.None, await completion);
            Assert.False(dialog.IsOpen);
        }
        finally { owner.Close(); }
    }

    [AvaloniaFact]
    public async Task ExplicitAndFullHeightDialogStayInsideTheResizedDarkOwner()
    {
        AwATheme.Install(Application.Current!);
        var owner = MakeOwner(420, 320, ThemeVariant.Dark);
        try
        {
            var dialog = new ContentDialog { Title = "Settings", Content = "Dark", CloseButtonText = "Done", Width = 500, FullSizeDesired = true };
            var completion = dialog.ShowDialogAsync(owner);
            var modal = Assert.Single(owner.OwnedWindows);
            Flush(modal);
            var plate = Part<Border>(modal, "PART_AwAContentDialogPlate");
            var body = Part<Border>(modal, "PART_AwAContentDialogBody");
            var footer = Part<Border>(modal, "PART_AwAContentDialogFooter");
            Assert.Equal(new Size(388, 288), plate.Bounds.Size);
            Assert.Equal(Color.FromArgb(13, 255, 255, 255), Assert.IsAssignableFrom<ISolidColorBrush>(body.Background).Color);
            Assert.Equal(Color.FromRgb(32, 32, 32), Assert.IsAssignableFrom<ISolidColorBrush>(footer.Background).Color);
            var action = Part<Button>(modal, "PART_CloseButton");
            var grid = Part<Grid>(modal, "PART_AwAContentDialogActions");
            Assert.Equal((grid.Bounds.Width - 8) / 2, action.Bounds.Width, 0.5);

            owner.Width = 340;
            owner.Height = 280;
            Flush(owner);
            Flush(modal);
            Assert.Equal(owner.ClientSize, modal.ClientSize);
            Assert.Equal(new Size(308, 248), plate.Bounds.Size);

            dialog.Hide();
            Assert.Equal(ContentDialogResult.None, await completion);
        }
        finally { owner.Close(); }
    }

    [AvaloniaFact]
    public async Task NativeActionsRespectBothCancellationHooksAndRestoreOwnerFocus()
    {
        AwATheme.Install(Application.Current!);
        var oldFocus = new global::Avalonia.Controls.TextBox { Text = "Owner input" };
        var owner = MakeOwner(580, 430, ThemeVariant.Light, oldFocus);
        try
        {
            Assert.True(oldFocus.Focus());
            var command = new SaveCommand();
            bool blockClick = true, blockClosing = true;
            var reusable = new global::Avalonia.Controls.TextBox { Text = "Dialog input" };
            var dialog = new ContentDialog
            {
                Title = "Edit", Content = reusable, PrimaryButtonText = "Save", CloseButtonText = "Cancel",
                DefaultButton = ContentDialogButton.Primary, PrimaryButtonCommand = command, PrimaryButtonCommandParameter = "edit-4"
            };
            dialog.PrimaryButtonClick += (_, e) => e.Cancel = blockClick;
            dialog.Closing += (_, e) => e.Cancel = blockClosing;
            var completion = dialog.ShowDialogAsync(owner);
            var modal = Assert.Single(owner.OwnedWindows);
            Flush(modal);
            var primary = Part<Button>(modal, "PART_PrimaryButton");
            Invoke(primary);
            Flush(modal);
            Assert.True(dialog.IsOpen);
            Assert.Equal(0, command.Calls);
            blockClick = false;
            Invoke(primary);
            Flush(modal);
            Assert.True(dialog.IsOpen);
            Assert.Equal(0, command.Calls);
            blockClosing = false;
            Invoke(primary);
            Assert.Equal(ContentDialogResult.Primary, await completion);
            Flush(owner);
            Assert.Equal(1, command.Calls);
            Assert.Equal("edit-4", command.Parameter);
            Assert.Same(oldFocus, owner.FocusManager.GetFocusedElement());

            using var token = new CancellationTokenSource();
            var later = dialog.ShowDialogAsync(owner, token.Token);
            Assert.Single(owner.OwnedWindows);
            blockClosing = true;
            token.Cancel();
            global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => { await later; });
            Assert.False(dialog.IsOpen);
        }
        finally { owner.Close(); }
    }

    private static Window MakeOwner(double width, double height, ThemeVariant variant, Control? content = null)
    {
        var owner = new Window { Width = width, Height = height, RequestedThemeVariant = variant, Content = content };
        owner.Show();
        Flush(owner);
        return owner;
    }

    private static T Part<T>(Control root, string name) where T : Control =>
        Assert.Single(root.GetVisualDescendants().OfType<T>(), node => node.Name == name);

    private static void Invoke(Control target) =>
        Assert.IsAssignableFrom<IInvokeProvider>(ControlAutomationPeer.CreatePeerForElement(target)).Invoke();

    private static Color PixelAt(Window root, Control relative, Point coordinate)
    {
        using var frame = root.CaptureRenderedFrame();
        Assert.NotNull(frame);
        using var pixels = frame.Lock();
        var point = relative.TranslatePoint(coordinate, root)!.Value;
        var x = (int)Math.Floor(point.X * root.RenderScaling);
        var y = (int)Math.Floor(point.Y * root.RenderScaling);
        var data = new byte[4];
        Marshal.Copy(IntPtr.Add(pixels.Address, y * pixels.RowBytes + x * 4), data, 0, 4);
        return pixels.Format == PixelFormat.Bgra8888 ? Color.FromRgb(data[2], data[1], data[0]) : Color.FromRgb(data[0], data[1], data[2]);
    }

    private static void Flush(Window window)
    {
        window.UpdateLayout();
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
    }

    private sealed class SaveCommand : ICommand
    {
        public int Calls { get; private set; }
        public object? Parameter { get; private set; }
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) { Calls++; Parameter = parameter; }
    }
}
