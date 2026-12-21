using AwAUI;
using AwAUI.Desktop;
using AwAUI.Media.Desktop;
using AwAUI.Platform;
using AwAUI.UI;
using AwA.FluentUI;
using AwA.FluentUI.Gallery;

// An opt-in taskbar test has its own process identity; the normal Gallery is unchanged.
GalleryApplication.AcceptanceTaskbarCaption = TaskbarAcceptanceIdentity.FromArguments(args);

// Opt-in native fixtures for measuring components without changing the default Gallery.
GalleryApplication.ParityRating = args.Contains("--parity-rating");
GalleryApplication.ParityToggleButton = args.Contains("--parity-togglebutton");
GalleryApplication.ParityHyperlink = args.Contains("--parity-hyperlink");
GalleryApplication.ParityRepeat = args.Contains("--parity-repeat");
GalleryApplication.ParityButton = args.Contains("--parity-button") || args.Contains("--parity-button-disabled");
GalleryApplication.ParityComboEditableKeyboard = args.Contains("--parity-combo-editable-keyboard");
GalleryApplication.ParityComboEditable = args.Contains("--parity-combo-editable");
GalleryApplication.ParityComboSelectedPress = args.Contains("--parity-combo-selected-press");
GalleryApplication.ParityComboChevronQueue = args.Contains("--parity-combo-chevron-queue");
GalleryApplication.ParityCombo = args.Contains("--parity-combo") || args.Contains("--parity-combo-green");
GalleryApplication.ParityComboGreen = args.Contains("--parity-combo-green");
GalleryApplication.ParityDropDown = args.Contains("--parity-dropdown");
GalleryApplication.ParitySplit = args.Contains("--parity-split");
GalleryApplication.ParityFlyout = args.Contains("--parity-flyout");
GalleryApplication.ParityInfoBarLong = args.Contains("--parity-infobar-long");
GalleryApplication.ParityMenuBar = args.Contains("--parity-menubar");
GalleryApplication.ParitySplitView = args.Contains("--parity-splitview");
GalleryApplication.ParityBreadcrumb = args.Contains("--parity-breadcrumb");
GalleryApplication.ParityCalendarDate = args.Contains("--parity-calendar-date");
GalleryApplication.ParityTimePicker = args.Contains("--parity-timepicker");
GalleryApplication.ParityTeachingTipTargeted = args.Contains("--parity-teachingtip-targeted");
GalleryApplication.ParityTeachingTip = args.Contains("--parity-teachingtip") || GalleryApplication.ParityTeachingTipTargeted;
GalleryApplication.ParityFlipViewVertical = args.Contains("--parity-flipview-vertical");
GalleryApplication.ParityFlipView = args.Contains("--parity-flipview") || GalleryApplication.ParityFlipViewVertical;
GalleryApplication.ParityPivotEmail = args.Contains("--parity-pivot-email");
GalleryApplication.ParitySemanticZoom = args.Contains("--parity-semanticzoom");
GalleryApplication.ParityToggleSplitBullets = args.Contains("--parity-togglesplit-bullets");
GalleryApplication.ParitySwipeActions = args.Contains("--parity-swipe-actions");
GalleryApplication.ParitySwipeSurface = args.Contains("--parity-swipe-surface");
GalleryApplication.ParitySwipeCross = args.Contains("--parity-swipe-cross");
GalleryApplication.ParitySwipeRevealAppearance = args.Contains("--parity-swipe-reveal-appearance");
GalleryApplication.ParitySwipeReveal = args.Contains("--parity-swipe-reveal") || GalleryApplication.ParitySwipeRevealAppearance;
GalleryApplication.ParityContentDialog = args.Contains("--parity-contentdialog");
GalleryApplication.ParityAutoSuggestQuery = args.Contains("--parity-autosuggest-query");
GalleryApplication.ParityAutoSuggest = args.Contains("--parity-autosuggest") || GalleryApplication.ParityAutoSuggestQuery;
GalleryApplication.ParityPipsPagerVertical = args.Contains("--parity-pips-pager-vertical");
GalleryApplication.ParityPipsPager = args.Contains("--parity-pips-pager") || GalleryApplication.ParityPipsPagerVertical;
GalleryApplication.ParityInfoBadge = args.Contains("--parity-infobadge");
GalleryApplication.ParityInfoBar = args.Contains("--parity-infobar") || GalleryApplication.ParityInfoBarLong;
GalleryApplication.ParityInfoBarPanel = args.Contains("--parity-infobarpanel");
GalleryApplication.ParityToolTipPlacement = args.Contains("--parity-tooltip-placement");
GalleryApplication.ParityProgressRing = args.Contains("--parity-progress-ring");
GalleryApplication.ParityProgressBar = args.Contains("--parity-progress-bar");
GalleryApplication.ParityPasswordBox = args.Contains("--parity-passwordbox");
GalleryApplication.ParityTextBox = args.Contains("--parity-textbox");
GalleryApplication.ParityNumberBoxCompact = args.Contains("--parity-numberbox-compact");
GalleryApplication.ParityNumberBox = args.Contains("--parity-numberbox") || GalleryApplication.ParityNumberBoxCompact;
GalleryApplication.ParityTabView = args.Contains("--parity-tabview");
GalleryApplication.ParityExpanderUp = args.Contains("--parity-expander-up");
GalleryApplication.ParityExpander = args.Contains("--parity-expander") || GalleryApplication.ParityExpanderUp;
if (args.Contains("--parity-player-narrow-muted") || args.Contains("--parity-player-overlay-muted"))
{
    if (args is not [("--parity-player-narrow-muted" or "--parity-player-overlay-muted"), var sample] || !OperatingSystem.IsWindows() || !Path.IsPathFullyQualified(sample))
        return 2;
    using var sampleBytes = File.OpenRead(sample);
    const string expected = "E11F335F56D6DF371F10DFDBADA6BB55BBEB80324F0800096C2F4BAE439BDDFD";
    if (!string.Equals(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(sampleBytes)), expected, StringComparison.Ordinal))
        return 2;
    if (args[0] == "--parity-player-overlay-muted") GalleryApplication.ParityOverlayMutedPath = sample;
    else GalleryApplication.ParityNarrowMutedPath = sample;
}
GalleryApplication.ParityMediaPickerMuted = args.Contains("--parity-media-picker-muted");
GalleryApplication.ParityMediaPicker = args.Contains("--parity-media-picker") || GalleryApplication.ParityMediaPickerMuted;
GalleryApplication.ParityTreeViewMultiple = args.Contains("--parity-treeview-multiple");
GalleryApplication.ParityTreeViewChildSelected = args.Contains("--parity-treeview-child-selected");
GalleryApplication.ParityTreeViewSelected = args.Contains("--parity-treeview-selected") || GalleryApplication.ParityTreeViewChildSelected;
GalleryApplication.ParityTreeView = args.Contains("--parity-treeview") || GalleryApplication.ParityTreeViewSelected || GalleryApplication.ParityTreeViewMultiple;
GalleryApplication.ParityListViewMultiple = args.Contains("--parity-listview-multiple");
GalleryApplication.ParityListViewSelected = args.Contains("--parity-listview-selected");
GalleryApplication.ParityListView = args.Contains("--parity-listview") || GalleryApplication.ParityListViewSelected;
GalleryApplication.ParitySelectorBar = args.Contains("--parity-selectorbar");
GalleryApplication.ParityNavigationViewCompact = args.Contains("--parity-navigationview-compact");
GalleryApplication.ParityNavigationView = args.Contains("--parity-navigationview") || GalleryApplication.ParityNavigationViewCompact;
GalleryApplication.ParityButtonDisabled = args.Contains("--parity-button-disabled");
GalleryApplication.ParityDark = args.Contains("--parity-dark");
GalleryApplication.ParityCheckBox = args.Contains("--parity-checkbox") || args.Contains("--parity-checkbox-on") ||
    args.Contains("--parity-checkbox-mixed") || args.Contains("--parity-checkbox-tristate");
GalleryApplication.ParityCheckBoxMixed = args.Contains("--parity-checkbox-mixed");
GalleryApplication.ParityCheckBoxThreeState = GalleryApplication.ParityCheckBoxMixed ||
    args.Contains("--parity-checkbox-tristate");
GalleryApplication.ParityCheckBoxOn = args.Contains("--parity-checkbox-on");
GalleryApplication.ParityRadio = args.Contains("--parity-radio-on") ? true
    : args.Contains("--parity-radio") ? false : null;
GalleryApplication.ParitySlider = args.Contains("--parity-slider-60") ? 60
    : args.Contains("--parity-slider") ? 40 : null;
GalleryApplication.ParityToggleMotion = args.Contains("--parity-toggle-motion") || args.Contains("--parity-toggle-motion-off");
GalleryApplication.ParityToggle = args.Contains("--parity-toggle-on") || args.Contains("--parity-toggle-motion-off") ? true
    : args.Contains("--parity-toggle-off") || GalleryApplication.ParityToggleMotion ? false : null;
return AwAppBuilder.Create()
    .UseGpuRenderer(!args.Contains("--software"))
    .ConfigureFonts(fonts =>
    {
        if (!OperatingSystem.IsWindows()) GalleryPlatformFonts.AddFallback(fonts);
    })
    .UseMedia()
    .ConfigureHost(host =>
    {
        // Windows 11 hides scrollbars until the pointer enters the surface.
        host.Pipeline.ScrollbarStyle = ScrollbarStyle.Overlay;
        host.UseFluentUI();
        if (GalleryApplication.ParityTimePicker || GalleryApplication.ParityBreadcrumb || GalleryApplication.ParitySplitView || GalleryApplication.ParityMenuBar || GalleryApplication.ParityCalendarDate || GalleryApplication.ParityContentDialog || GalleryApplication.ParityAutoSuggest || GalleryApplication.ParityPipsPager || GalleryApplication.ParityRating || GalleryApplication.ParityToggleButton || GalleryApplication.ParityHyperlink || GalleryApplication.ParityRepeat || GalleryApplication.ParityButton || GalleryApplication.ParityCheckBox || GalleryApplication.ParityComboEditable || GalleryApplication.ParityComboEditableKeyboard || GalleryApplication.ParityCombo || GalleryApplication.ParityComboSelectedPress || GalleryApplication.ParityComboChevronQueue || GalleryApplication.ParityDropDown || GalleryApplication.ParitySplit || GalleryApplication.ParityFlyout || GalleryApplication.ParityNavigationView || GalleryApplication.ParitySelectorBar || GalleryApplication.ParityListView || GalleryApplication.ParityListViewMultiple || GalleryApplication.ParityTreeView || GalleryApplication.ParityInfoBadge || GalleryApplication.ParityInfoBar || GalleryApplication.ParityToolTipPlacement || GalleryApplication.ParityProgressRing || GalleryApplication.ParityProgressBar || GalleryApplication.ParityExpander || GalleryApplication.ParityPasswordBox || GalleryApplication.ParityTextBox || GalleryApplication.ParityNumberBox || GalleryApplication.ParityTabView ||
            GalleryApplication.ParityRadio.HasValue || GalleryApplication.ParitySlider.HasValue ||
            GalleryApplication.ParityToggle.HasValue)
        {
            var dark = GalleryApplication.ParityDark;
            AwAUI.Themes.Fluent.FluentTheme.SetVariant(host.Root,
                dark ? AwAUI.Themes.Fluent.FluentThemeVariant.Dark : AwAUI.Themes.Fluent.FluentThemeVariant.Light);
            host.Root.RootElement.SetStyleOverride("--SystemAccentColorDark1", SystemAppearance.Light.ControlAccent(false));
            if (dark) host.Root.RootElement.SetStyleOverride("--SystemAccentColorLight2", SystemAppearance.Light.ControlAccent(true));
            host.Root.RootElement.SetStyleOverride("--aw-accent", SystemAppearance.Light.ControlAccent(dark));
            if (GalleryApplication.ParityHyperlink)
            {
                var palette = SystemAppearance.Current();
                host.Root.RootElement.SetStyleOverride("--SystemAccentColorDark2", palette.AccentDark2);
                host.Root.RootElement.SetStyleOverride("--SystemAccentColorLight3", palette.AccentLight3);
            }
        }
        // The gallery stylesheet is registered globally as well as scoped to the view: modal portals render
        // outside the view's subtree, so dialogs (for example the file browser) need the same rules.
        host.AddStyleSheet(GalleryStyles.Css, "gallery");
    })
    .Run<GalleryApplication>(args);

namespace AwA.FluentUI.Gallery
{
    /// <summary>Writes the snap layout hit-test result so the behaviour can be verified without a mouse.</summary>
    internal static class SnapDiagnostics
    {
        public static void Write(bool nativeFrame)
        {
            if (!OperatingSystem.IsWindows()) return;
            try
            {
                var window = AwA.FluentUI.WindowSnapLayouts.CurrentProcessWindow();
                int width = AwA.FluentUI.WindowSnapLayouts.ClientWidth(window);
                double scale = AwA.FluentUI.WindowSnapLayouts.ScaleFor(window);
                var rect = AwA.FluentUI.WindowSnapLayouts.ComputeMaximizeRect(width, 48, scale);
                int hit = AwA.FluentUI.WindowSnapLayouts.HitTest(window, (rect.Left + rect.Right) / 2, rect.Bottom / 2);
                // AwAUI forwards native caption button messages back to the declared controls.
                int minHit = AwA.FluentUI.WindowSnapLayouts.HitTest(window, rect.Left - 46, rect.Bottom / 2);
                int closeHit = AwA.FluentUI.WindowSnapLayouts.HitTest(window, rect.Right + 46, rect.Bottom / 2);
                var text = $"hwnd=0x{window:X} styles={AwA.FluentUI.WindowSnapLayouts.DescribeStyles(window)} clientWidth={width} scale={scale:0.##} backdrop={AwA.FluentUI.WindowSnapLayouts.HasBackdrop(window)} " +
                    $"maxRect=[{rect.Left},{rect.Top},{rect.Right},{rect.Bottom}] hitTest={hit} " +
                    $"expected={AwA.FluentUI.WindowSnapLayouts.MaxButtonHitTest} attached={AwA.FluentUI.WindowSnapLayouts.IsAttached} " +
                    $"minimizeHit={minHit} closeHit={closeHit} frame={(nativeFrame ? "native" : "legacy")} " +
                    AwA.FluentUI.WindowSnapLayouts.DescribeClientArea(window) +
                    $" msgs={AwA.FluentUI.WindowSnapLayouts.MessageCount} nccalc={AwA.FluentUI.WindowSnapLayouts.NcCalcCount}";
                System.IO.File.WriteAllText(System.IO.Path.Combine(AppContext.BaseDirectory, "snap-diagnostics.txt"), text);
            }
            catch (Exception ex)
            {
                try { System.IO.File.WriteAllText(System.IO.Path.Combine(AppContext.BaseDirectory, "snap-diagnostics.txt"), "error: " + ex); }
                catch { }
            }
        }
    }

    public sealed class GalleryApplication : Application
    {
        internal static string? AcceptanceTaskbarCaption { get; set; }
        internal static bool ParityRating { get; set; }
    internal static bool ParityToggleButton { get; set; }
        internal static bool ParityHyperlink { get; set; }
        internal static bool ParityRepeat { get; set; }
    internal static bool ParityButton { get; set; }
        internal static bool ParityComboEditableKeyboard { get; set; }
        internal static bool ParityComboEditable { get; set; }
        internal static bool ParityComboSelectedPress { get; set; }
        internal static bool ParityComboChevronQueue { get; set; }
    internal static bool ParityCombo { get; set; }
        internal static bool ParityComboGreen { get; set; }
        internal static bool ParityDropDown { get; set; }
        internal static bool ParitySplit { get; set; }
        internal static bool ParityFlyout { get; set; }
        internal static bool ParityListView { get; set; }
    internal static bool ParityInfoBarLong { get; set; }
    internal static bool ParityMenuBar { get; set; }
        internal static bool ParitySplitView { get; set; }
        internal static bool ParityBreadcrumb { get; set; }
    internal static bool ParityCalendarDate { get; set; }
        internal static bool ParityTimePicker { get; set; }
        internal static bool ParityTeachingTip { get; set; }
        internal static bool ParityTeachingTipTargeted { get; set; }
        internal static bool ParityFlipView { get; set; }
        internal static bool ParitySemanticZoom { get; set; }
    internal static bool ParityPivotEmail { get; set; }
    internal static bool ParityToggleSplitBullets { get; set; }
    internal static bool ParitySwipeActions { get; set; }
    internal static bool ParitySwipeSurface { get; set; }
    internal static bool ParitySwipeCross { get; set; }
    internal static bool ParitySwipeRevealAppearance { get; set; }
    internal static bool ParitySwipeReveal { get; set; }
        internal static bool ParityFlipViewVertical { get; set; }
    internal static bool ParityContentDialog { get; set; }
    internal static bool ParityAutoSuggest { get; set; }
    internal static bool ParityAutoSuggestQuery { get; set; }
    internal static bool ParityPipsPager { get; set; }
    internal static bool ParityPipsPagerVertical { get; set; }
    internal static bool ParityInfoBadge { get; set; }
    internal static bool ParityInfoBar { get; set; }
    internal static bool ParityInfoBarPanel { get; set; }
    internal static bool ParityToolTipPlacement { get; set; }
    internal static bool ParityProgressRing { get; set; }
    internal static bool ParityProgressBar { get; set; }
    internal static bool ParityExpander { get; set; }
    internal static bool ParityPasswordBox { get; set; }
    internal static bool ParityTextBox { get; set; }
    internal static bool ParityNumberBoxCompact { get; set; }
    internal static bool ParityNumberBox { get; set; }
    internal static bool ParityTabView { get; set; }
    internal static bool ParityExpanderUp { get; set; }
    internal static bool ParityMediaPicker { get; set; }
    internal static string? ParityNarrowMutedPath { get; set; }
    internal static string? ParityOverlayMutedPath { get; set; }
    internal static bool ParityMediaPickerMuted { get; set; }
    internal static bool ParityTreeView { get; set; }
    internal static bool ParityTreeViewSelected { get; set; }
    internal static bool ParityTreeViewMultiple { get; set; }
    internal static bool ParityTreeViewChildSelected { get; set; }
    internal static bool ParityListViewMultiple { get; set; }
    internal static bool ParityListViewSelected { get; set; }
    internal static bool ParitySelectorBar { get; set; }
    internal static bool ParityNavigationView { get; set; }
        internal static bool ParityNavigationViewCompact { get; set; }
        internal static bool ParityButtonDisabled { get; set; }
        internal static bool ParityDark { get; set; }
        internal static bool ParityCheckBox { get; set; }
        internal static bool ParityCheckBoxMixed { get; set; }
        internal static bool ParityCheckBoxThreeState { get; set; }
        internal static bool ParityCheckBoxOn { get; set; }
        internal static bool? ParityRadio { get; set; }
        internal static double? ParitySlider { get; set; }
        internal static bool? ParityToggle { get; set; }
        internal static bool ParityToggleMotion { get; set; }

        sealed class ToggleMotionFixture(bool startOn) : Component
        {
            readonly State<bool> _on = new(startOn);
            readonly CancellationTokenSource _lifetime = new();

            protected override Node Build() => new ToggleSwitch { IsOn = _on.Value };

            protected override void OnMount()
            {
                var dispatcher = Root?.Host?.Dispatcher;
                if (dispatcher is null) return;
                var token = _lifetime.Token;
                _ = StartAsync();
                async Task StartAsync()
                {
                    try { await Task.Delay(2500, token).ConfigureAwait(false); }
                    catch (OperationCanceledException) { return; }
                    dispatcher.Post(() =>
                    {
                        if (token.IsCancellationRequested || !IsMounted) return;
                        long before = System.Diagnostics.Stopwatch.GetTimestamp();
                        _on.Value = !startOn;
                        long after = System.Diagnostics.Stopwatch.GetTimestamp();
                        string marker = FormattableString.Invariant(
                            $"{{\"counterFrequency\":{System.Diagnostics.Stopwatch.Frequency},\"requestStart\":{before},\"requestReturn\":{after},\"operation\":\"AwA state change\"}}");
                        // Write after dispatch: filesystem I/O must not hold up the UI render.
                        _ = Task.Run(() => System.IO.File.WriteAllText(
                            System.IO.Path.Combine(AppContext.BaseDirectory, $"toggle-motion-{Environment.ProcessId}.json"), marker));
                    });
                }
            }

            protected override void OnUnmount()
            {
                _lifetime.Cancel();
                _lifetime.Dispose();
            }
        }

        static string ParityCardBackground => ParityDark ? "#202020" : "#f3f3f3";

        static Window CreateToggleFixture(bool isOn)
        {
            // The official sample's light card background and control label are controlled inputs.
            var window = new Window(new WindowOptions
            {
                Title = "AwA parity - ToggleSwitch",
                Size = new Size(360, 200),
                Decorations = WindowDecorations.None,
            });
            window.Content = new Div
            {
                Style = $"box-sizing:border-box;width:100%;height:100%;padding:48px;background-color:{ParityCardBackground}",
                Children = [ParityToggleMotion ? new ToggleMotionFixture(isOn) : new ToggleSwitch { DefaultIsOn = isOn }],
            };
            return window;
        }

        static Window CreateControlFixture(Node control, int top = 48, int height = 200, int width = 360, double horizontalPadding = 48)
        {
            // Use the actual library control, not the packaged WinUI visual.
            var window = new Window(new WindowOptions
            {
                Title = "AwA.FluentUI Gallery",
                Size = new Size(width, height),
                Decorations = WindowDecorations.None,
            });
            window.Content = new Div
            {
                Style = FormattableString.Invariant($"box-sizing:border-box;width:100%;height:100%;padding:{top}px {horizontalPadding}px 0;background-color:{ParityCardBackground};display:flex;align-items:flex-start"),
                Children = [control],
            };
            return window;
        }

        static Window CreateButtonFixture() => CreateControlFixture(new AwA.FluentUI.Button("Standard XAML button")
        {
            Style = "width:165.5px",
            AriaLabel = "Standard XAML",
            IsEnabled = !ParityButtonDisabled,
        });

        static Window CreateCheckBoxFixture() => CreateControlFixture(new AwA.FluentUI.CheckBox(
            ParityCheckBoxThreeState ? "Three-state" : "Two-state")
        {
            IsThreeState = ParityCheckBoxThreeState,
            DefaultIsChecked = ParityCheckBoxMixed ? null : ParityCheckBoxOn,
        });

        public override void OnFrameworkInitializationCompleted()
        {
            if (Lifetime is not DesktopApplicationLifetime desktop) return;
            if (ParityRating)
            {
                desktop.MainWindow = CreateControlFixture(new RatingAcceptanceFixture(), top: 32, height: 170, width: 360, horizontalPadding: 32);
                return;
            }
            if (ParityRepeat)
            {
                desktop.MainWindow = CreateControlFixture(new RepeatAcceptanceFixture());
                return;
            }
            if (ParityHyperlink)
            {
                desktop.MainWindow = CreateControlFixture(new HyperlinkAcceptanceFixture());
                return;
            }
            if (ParityToggleButton)
            {
                desktop.MainWindow = CreateControlFixture(new ToggleButtonAcceptanceFixture(), top: 32, height: 170, width: 300, horizontalPadding: 32);
                return;
            }
            if (ParityButton)
            {
                desktop.MainWindow = CreateButtonFixture();
                return;
            }
            if (ParityCheckBox)
            {
                desktop.MainWindow = CreateCheckBoxFixture();
                return;
            }
            if (ParityRadio is bool selected)
            {
                desktop.MainWindow = CreateControlFixture(new AwA.FluentUI.RadioButton("Option 1")
                {
                    DefaultIsChecked = selected,
                });
                return;
            }
            if (ParityProgressBar)
            {
                desktop.MainWindow = CreateControlFixture(new ProgressBarAcceptanceFixture(), top: 28, height: 255, width: 520, horizontalPadding: 28);
                return;
            }
            if (ParityExpander)
            {
                desktop.MainWindow = CreateControlFixture(new ExpanderAcceptanceFixture(ParityExpanderUp), top: 32, height: 220, width: 345, horizontalPadding: 32);
                return;
            }
            if (ParityPasswordBox)
            {
                desktop.MainWindow = CreateControlFixture(new AwA.FluentUI.PasswordBox
                {
                    Header = "Password",
                    PlaceholderText = "Enter your password",
                    AriaLabel = "Empty PasswordBox fixture",
                    Style = "width:300px;",
                }, top: 32, height: 190, width: 390, horizontalPadding: 32);
                return;
            }
            if (ParityTextBox)
            {
                desktop.MainWindow = CreateControlFixture(new AwA.FluentUI.TextBox
                {
                    Header = "Enter your name:",
                    PlaceholderText = "Name",
                    AriaLabel = "Captioned TextBox fixture",
                    Style = "width:105px;",
                }, top: 32, height: 190, width: 320, horizontalPadding: 32);
                return;
            }
            if (ParityNumberBox)
            {
                desktop.MainWindow = CreateControlFixture(new NumberBoxAcceptanceFixture(ParityNumberBoxCompact), top: 32, height: 190, width: 320, horizontalPadding: 32);
                return;
            }
            if (ParityTabView)
            {
                desktop.MainWindow = CreateControlFixture(new TabViewAcceptanceFixture(), top: 26, height: 300, width: 1121, horizontalPadding: 28);
                return;
            }
            if (ParityBreadcrumb)
            {
                desktop.MainWindow = CreateControlFixture(new BreadcrumbAcceptanceFixture(), 48, 200, 460, 40);
                return;
            }
            if (ParitySplitView)
            {
                desktop.MainWindow = CreateControlFixture(new SplitViewAcceptanceFixture(), 30, 390, 520, 30);
                return;
            }
            if (ParityMenuBar)
            {
                desktop.MainWindow = CreateControlFixture(new AwA.FluentUI.MenuBar(
                    new AwA.FluentUI.MenuBarItem("File", new AwA.FluentUI.MenuFlyoutItem("New"), new AwA.FluentUI.MenuFlyoutItem("Open"),
                        new AwA.FluentUI.MenuFlyoutItem("Save"), new AwA.FluentUI.MenuFlyoutItem("Exit")),
                    new AwA.FluentUI.MenuBarItem("Edit", new AwA.FluentUI.MenuFlyoutItem("Undo"), new AwA.FluentUI.MenuFlyoutItem("Cut"),
                        new AwA.FluentUI.MenuFlyoutItem("Copy"), new AwA.FluentUI.MenuFlyoutItem("Paste")),
                    new AwA.FluentUI.MenuBarItem("Help", new AwA.FluentUI.MenuFlyoutItem("About"))),
                    top: 43, height: 300, width: 415, horizontalPadding: 40);
                return;
            }
            if (ParityCalendarDate)
            {
                desktop.MainWindow = CreateControlFixture(new AwA.FluentUI.CalendarDatePicker
                {
                    Header = "Calendar",
                    AriaLabel = "Calendar",
                    PlaceholderText = "Pick a date",
                    Culture = System.Globalization.CultureInfo.GetCultureInfo("en-US"),
                    Style = "width:111px;",
                }, top: 45, height: 550, width: 600, horizontalPadding: 214);
                return;
            }
            if (ParitySwipeCross)
            {
                desktop.MainWindow = CreateControlFixture(new SwipeCrossAcceptanceFixture(), top: 32, height: 235, width: 580, horizontalPadding: 40);
                return;
            }
            if (ParitySwipeReveal)
            {
                desktop.MainWindow = CreateControlFixture(new SwipeRevealAcceptanceFixture(contrastDiagnostic: !ParitySwipeRevealAppearance), top: 32, height: 235, width: 580, horizontalPadding: 40);
                return;
            }
            if (ParitySwipeSurface)
            {
                desktop.MainWindow = CreateControlFixture(SwipeRevealAcceptanceFixture.CreateSurface(), top: 32, height: 160, width: 580, horizontalPadding: 40);
                return;
            }
            if (ParitySwipeActions)
            {
                desktop.MainWindow = CreateControlFixture(new SwipeAcceptanceFixture(), top: 35, height: 280, width: 500, horizontalPadding: 32);
                return;
            }
            if (ParityToggleSplitBullets)
            {
                desktop.MainWindow = CreateControlFixture(new AwA.FluentUI.ToggleSplitButton
                {
                    AriaLabel = "Bullets", DropDownAriaLabel = "Bullet alternatives",
                    Content = new AwA.FluentUI.SymbolIcon(AwA.FluentUI.Symbol.List) { Size = 20 },
                    Items = [new AwAUI.Controls.MenuItem { Header = "Bulleted list" },
                        new AwAUI.Controls.MenuItem { Header = "Roman numerals list" }],
                }, top: 35, height: 180, width: 300, horizontalPadding: 25);
                return;
            }
            if (ParityPivotEmail)
            {
                static AwA.FluentUI.PivotItem Email(string header, string content) =>
                    new(header, new Div
                    {
                        Style = "min-height:306px;", Role = Role.Group, AriaLabel = content,
                        Children = [new Text(content)],
                    });

                desktop.MainWindow = CreateControlFixture(new Div
                {
                    Style = "width:997px;height:400px;", Role = Role.Group, AriaLabel = "Pivot email diagnostic",
                    Children =
                    [
                        new AwA.FluentUI.Pivot(Email("All", "all emails go here."),
                            Email("Unread", "unread emails go here."), Email("Flagged", "flagged emails go here."),
                            Email("Urgent", "urgent emails go here.")) { Title = new Text("EMAIL") },
                    ],
                }, top: 36, height: 490, width: 1085, horizontalPadding: 44);
                return;
            }
            if (ParitySemanticZoom)
            {
                desktop.MainWindow = CreateControlFixture(new AwA.FluentUI.SemanticZoom
                {
                    AriaLabel = "SemanticZoom diagnostic", Style = "width:400px;height:210px",
                    ZoomedInView = new Div
                    {
                        Style = "display:flex;flex-direction:column;gap:8px;",
                        Children =
                        [
                            new AwA.FluentUI.TextBox { AriaLabel = "SemanticZoom retained filter", PlaceholderText = "Filter details" },
                            new AwA.FluentUI.GridView(new[] { "Options", "Settings", "Appearance" }) { Columns = 2 }
                        ]
                    },
                    ZoomedOutView = new AwA.FluentUI.GridView(new[] { "Categories", "Search" }) { Columns = 2 },
                }, top: 36, height: 290, width: 470, horizontalPadding: 32);
                return;
            }
            if (ParityFlipView)
            {
                desktop.MainWindow = CreateControlFixture(new AwA.FluentUI.FlipView
                {
                    AriaLabel = ParityFlipViewVertical ? "Vertical FlipView diagnostic" : "Horizontal FlipView diagnostic",
                    Orientation = ParityFlipViewVertical ? AwAUI.Controls.Primitives.Orientation.Vertical : AwAUI.Controls.Primitives.Orientation.Horizontal,
                    ItemsSource = new[] { "Page one", "Page two", "Page three" },
                    Style = "width:400px;height:270px;",
                }, top: 36, height: 340, width: 480, horizontalPadding: 32);
                return;
            }
            if (ParityTeachingTip)
            {
                desktop.MainWindow = CreateControlFixture(new AwA.FluentUI.TeachingTip
                {
                    Trigger = "Show TeachingTip", Title = "This is the title", Subtitle = "And this is the subtitle",
                    IconSource = ParityTeachingTipTargeted ? new AwA.FluentUI.SymbolIcon(AwA.FluentUI.Symbol.Refresh) : null,
                    Style = ParityTeachingTipTargeted ? "width:224px" : "",
                    ActionButtonContent = ParityTeachingTipTargeted ? null : "Action button", CloseButtonContent = ParityTeachingTipTargeted ? null : "Close button",
                    IsLightDismissEnabled = !ParityTeachingTipTargeted, IsTailVisible = ParityTeachingTipTargeted,
                }, top: 130, height: 320, width: 480);
                return;
            }
            if (ParityTimePicker)
            {
                desktop.MainWindow = CreateControlFixture(new AwA.FluentUI.TimePicker
                {
                    Header = "Arrival time", MinuteIncrement = 15,
                    Culture = System.Globalization.CultureInfo.GetCultureInfo("en-US"),
                }, top: 48, height: 550);
                return;
            }
            if (ParityContentDialog)
            {
                desktop.MainWindow = CreateControlFixture(new AwA.FluentUI.ContentDialog
                {
                    Trigger = "Show dialog",
                    Title = "Save your work?", PrimaryButtonText = "Save", SecondaryButtonText = "Don't Save",
                    CloseButtonText = "Cancel", DefaultButton = AwA.FluentUI.ContentDialogButton.Primary,
                    Content = new AwAUI.UI.Div
                    {
                        Style = "display:flex;flex-direction:column;",
                        Children =
                        [
                            new AwAUI.UI.Text("Lorem ipsum dolor sit amet, adipisicing elit."),
                            new AwA.FluentUI.CheckBox("Upload your content to the cloud."),
                        ],
                    },
                }, top: 40, height: 470, width: 680, horizontalPadding: 36);
                return;
            }
            if (ParityAutoSuggest)
            {
                desktop.MainWindow = CreateControlFixture(new AutoSuggestAcceptanceFixture(ParityAutoSuggestQuery), top: 32, height: 252, width: 390, horizontalPadding: 28);
                return;
            }
            if (ParityPipsPager)
            {
                desktop.MainWindow = CreateControlFixture(new AwA.FluentUI.PipsPager
                {
                    NumberOfPages = 10, MaxVisiblePips = 5,
                    AriaLabel = ParityPipsPagerVertical ? "Vertical pips pager fixture" : "Pips pager fixture",
                    Orientation = ParityPipsPagerVertical ? AwAUI.Controls.Primitives.Orientation.Vertical : AwAUI.Controls.Primitives.Orientation.Horizontal,
                    PreviousButtonVisibility = AwA.FluentUI.PagerButtonVisibility.HiddenOnEdge,
                    NextButtonVisibility = AwA.FluentUI.PagerButtonVisibility.Visible,
                    Style = "width:max-content;",
                }, top: 32, height: ParityPipsPagerVertical ? 185 : 152, width: 340, horizontalPadding: 38);
                return;
            }
            if (ParityInfoBadge)
            {
                desktop.MainWindow = CreateControlFixture(new InfoBadgeAcceptanceFixture(), top: 32, height: 175, width: 340, horizontalPadding: 38);
                return;
            }
            if (ParityInfoBarPanel)
            {
                desktop.MainWindow = CreateControlFixture(new AwA.FluentUI.InfoBarPanel
                {
                    AriaLabel = "Panel access diagnostic", Title = "Sync completed", Message = "Uploaded three files",
                    ActionButton = new AwA.FluentUI.Button("History"), Style = "width:510px;",
                }, top: 35, height: 220, width: 580, horizontalPadding: 28);
                return;
            }
            if (ParityInfoBar)
            {
                desktop.MainWindow = CreateControlFixture(new InfoBarAcceptanceFixture(ParityInfoBarLong), top: 35, height: 240, width: ParityInfoBarLong ? 904 : 760, horizontalPadding: 28);
                return;
            }
            if (ParityToolTipPlacement)
            {
                desktop.MainWindow = CreateControlFixture(new ToolTipPlacementAcceptanceFixture(),
                    top: 25, height: 310, width: 620, horizontalPadding: 28);
                return;
            }
            if (ParityProgressRing)
            {
                desktop.MainWindow = CreateControlFixture(new ProgressRingAcceptanceFixture(), top: 28, height: 295, width: 480, horizontalPadding: 28);
                return;
            }
            if (ParityOverlayMutedPath is { } overlaySample)
            {
                var controller = new AwAUI.Media.MediaController { IsMuted = true, Volume = 0 };
                var fixture = CreateControlFixture(new OriginalMediaOverlayAcceptanceFixture(controller, overlaySample),
                    top: 24, height: 465, width: 790, horizontalPadding: 28);
                fixture.Closed += _ => controller.Dispose();
                desktop.MainWindow = fixture;
                return;
            }
            if (ParityNarrowMutedPath is { } samplePath)
            {
                var controller = new AwAUI.Media.MediaController { IsMuted = true, Volume = 0 };
                var player = new MediaPlayerElement
                {
                    Controller = controller, Source = AwAUI.Media.MediaSource.FromFile(samplePath),
                    AutoPlay = true, Height = 156, AreTransportControlsEnabled = true,
                    TransportControls = new MediaTransportControls
                    {
                        ShowAndHideAutomatically = false, IsVolumeEnabled = false, IsStopButtonVisible = true,
                        IsRepeatButtonVisible = true, IsPlaybackRateButtonVisible = true,
                        IsPreviousTrackButtonVisible = true, IsNextTrackButtonVisible = true,
                        IsSkipBackwardButtonVisible = true, IsFastRewindButtonVisible = true,
                        IsSkipForwardButtonVisible = true, IsFastForwardButtonVisible = true,
                    },
                };
                var fixture = CreateControlFixture(new Div
                {
                    Role = Role.Group, AriaLabel = "Narrow muted playback diagnostic",
                    Style = "width:168px;height:156px;", Children = [player],
                }, top: 12, height: 195, width: 216, horizontalPadding: 24);
                fixture.Closed += _ => controller.Dispose();
                desktop.MainWindow = fixture;
                return;
            }
            if (ParityMediaPicker)
            {
                desktop.MainWindow = CreateControlFixture(new MediaExamples.PlayerDemo { MuteAcceptance = ParityMediaPickerMuted }, top: 24, height: 540, width: 820, horizontalPadding: 26);
                return;
            }
            if (ParityTreeView)
            {
                desktop.MainWindow = CreateControlFixture(new AwA.FluentUI.TreeView
                {
                    AriaLabel = ParityTreeViewMultiple ? "Multiple TreeView" : "Basic TreeView", Style = "width:345px;",
                    SelectionMode = ParityTreeViewMultiple ? AwA.FluentUI.TreeViewSelectionMode.Multiple : AwA.FluentUI.TreeViewSelectionMode.Single,
                    DefaultExpandedKeys = ["work", "personal", "remodel"],
                    DefaultSelectedKey = ParityTreeViewChildSelected ? "spec" : ParityTreeViewSelected ? "personal" : null,
                    ItemsSource =
                    [
                        new("work", "Work Documents", [new("spec", "XYZ Functional Spec"), new("schedule", "Feature Schedule")]),
                        new("personal", "Personal Documents",
                        [
                            new("remodel", "Home Remodel",
                            [
                                new("contact", "Contractor Contact Info"), new("paint", "Paint Color Scheme"),
                            ]),
                        ]),
                    ],
                }, top: 24, height: 380, width: 424, horizontalPadding: 26);
                return;
            }
            if (ParityListViewMultiple)
            {
                var contacts = new (string Name, string Company)[]
                {
                    ("Kendall Collins", "Adatum Corporation"), ("Henry Ross", "Adventure Works Cycles"),
                    ("Vance DeLeon", "Alpine Ski House"), ("Victoria Burke", "Bellows College"),
                };
                desktop.MainWindow = CreateControlFixture(new AwA.FluentUI.ListView(contacts)
                {
                    AriaLabel = "Multiple ListView", Style = "width:400px;height:400px;border:1px solid var(--ControlStrongStrokeColorDefaultBrush)",
                    SelectionMode = AwA.FluentUI.ListViewSelectionMode.Multiple, ItemHeight = 50,
                    ItemTemplate = value =>
                    {
                        var (name, company) = ((string, string))value!;
                        return new Div
                        {
                            Style = "display:flex;flex-direction:row;align-items:center;gap:18px;height:46px",
                            Children =
                            [
                                new Div { Style = "width:32px;height:32px;border-radius:16px;background:#828282" },
                                new Div
                                {
                                    Style = "display:flex;flex-direction:column;line-height:19px",
                                    Children =
                                    [
                                        new Div { Style = "font-weight:600", Children = [new Text(name)] },
                                        new Div { Children = [new Text(company)] },
                                    ],
                                },
                            ],
                        };
                    },
                }, top: 24, height: 452, width: 474, horizontalPadding: 26);
                return;
            }
            if (ParityListView)
            {
                // The official Gallery's Basic ListView shows plain text names.
                desktop.MainWindow = CreateControlFixture(new AwA.FluentUI.ListView(new[]
                {
                    "Kendall Collins", "Henry Ross", "Vance DeLeon", "Victoria Burke", "Amber Rodriguez",
                    "Amari Rivera", "Jessie Irwin", "Ken Diaz", "Drew Fox", "Mel Owens", "Kris Jansen",
                })
                {
                    AriaLabel = "Basic ListView", DefaultSelectedIndex = ParityListViewSelected ? 0 : -1, Style = "width:350px;height:400px;border:1px solid var(--ControlStrongStrokeColorDefaultBrush)",
                }, top: 24, height: 452, width: 424, horizontalPadding: 26);
                return;
            }
            if (ParitySelectorBar)
            {
                desktop.MainWindow = CreateControlFixture(new AwA.FluentUI.SelectorBar(
                    new AwA.FluentUI.SelectorBarItem("Recent", "\uE823"),
                    new AwA.FluentUI.SelectorBarItem("Shared", "\uE72D"),
                    new AwA.FluentUI.SelectorBarItem("Favorites", "\uE734")),
                    top: 32, height: 230, width: 440, horizontalPadding: 24);
                return;
            }
            if (ParityNavigationView)
            {
                // Match the first NavigationView control sample, not GalleryView's own sidebar.
                var navigation = new AwA.FluentUI.NavigationView(
                    new AwA.FluentUI.NavigationViewItem("Menu Item1", "\uE768", new Text("Sample Page 1")),
                    new AwA.FluentUI.NavigationViewItem("Menu Item2", "\uE74E", new Text("Sample Page 2")),
                    new AwA.FluentUI.NavigationViewItem("Menu Item3", "\uE72C", new Text("Sample Page 3")),
                    new AwA.FluentUI.NavigationViewItem("Menu Item4", "\uE896", new Text("Sample Page 4")))
                {
                    PaneDisplayMode = AwA.FluentUI.NavigationViewPaneDisplayMode.Auto,
                    IsBackButtonVisible = true, IsBackEnabled = false,
                    Header = new Text("This is Header Text"),
                    Style = ParityNavigationViewCompact ? "width:728px;height:460px" : "width:582px;height:460px",
                };
                navigation.SettingsItem.Content = "Settings";
                desktop.MainWindow = CreateControlFixture(navigation, top: 16, height: 488, width: ParityNavigationViewCompact ? 788 : 642, horizontalPadding: 20);
                return;
            }
            if (ParityFlyout)
            {
                // Matched content; the confirmation in this fixture is a no-op.
                desktop.MainWindow = CreateControlFixture(new AwA.FluentUI.Flyout
                {
                    Trigger = "Empty cart",
                    Children = [new Div
                    {
                        Style = "display:flex;flex-direction:column;align-items:flex-start;gap:12px",
                        Children = [
                            new Div
                            {
                                Style = "font-family:Segoe UI Variable, Segoe UI, sans-serif;font-size:14px;font-weight:600;line-height:19px;white-space:nowrap;letter-spacing:.2px",
                                Children = [new Text("All items will be removed. Do you want to continue?")],
                            },
                            new AwA.FluentUI.Button("Yes, empty my cart"),
                        ],
                    }],
                }, top: 285, height: 502, width: 642, horizontalPadding: 30);
                return;
            }
            if (ParitySplit)
            {
                desktop.MainWindow = CreateControlFixture(new AwA.FluentUI.SplitButton("Choose color")
                {
                    AriaLabel = "Font color with text",
                    DropDownAriaLabel = "Choose color menu",
                    Style = "--fw-split-min-height:29px;--fw-split-primary-padding:4px 5px 4px 4.5px",
                    Items = [
                        new AwAUI.Controls.MenuItem { Header = "Red" },
                        new AwAUI.Controls.MenuItem { Header = "Green" },
                        new AwAUI.Controls.MenuItem { Header = "Blue" },
                    ],
                }, top: 140, height: 320);
                return;
            }
            if (ParityDropDown)
            {
                desktop.MainWindow = CreateControlFixture(new AwA.FluentUI.DropDownButton("Email")
                {
                    AriaLabel = "Email",
                    Items = [
                        new AwAUI.Controls.MenuFlyoutItem { Content = "Send" },
                        new AwAUI.Controls.MenuFlyoutItem { Content = "Reply" },
                        new AwAUI.Controls.MenuFlyoutItem { Content = "Reply All" },
                    ],
                }, top: 140, height: 320);
                return;
            }
            if (ParityComboEditableKeyboard)
            {
                desktop.MainWindow = CreateControlFixture(new EditableComboKeyboardAcceptanceFixture(),
                    top: 615, height: 740, width: 620, horizontalPadding: 28);
                return;
            }
            if (ParityComboEditable)
            {
                desktop.MainWindow = CreateControlFixture(new AwA.FluentUI.ComboBox("8", "9", "10", "11", "12", "14", "16", "18", "20", "24", "28", "36", "48", "72")
                {
                    Header = "Font Size", AriaLabel = "Font Size fixture", IsEditable = true,
                    DefaultSelectedIndex = 2, Style = "width:200px",
                }, top: 615, height: 740, width: 300, horizontalPadding: 28);
                return;
            }
            if (ParityComboSelectedPress)
            {
                desktop.MainWindow = CreateControlFixture(new ComboSelectedPressAcceptanceFixture(),
                    top: 145, height: 390, width: 460, horizontalPadding: 30);
                return;
            }
            if (ParityComboChevronQueue)
            {
                desktop.MainWindow = CreateControlFixture(new ComboChevronQueueAcceptanceFixture(),
                    top: 70, height: 230, width: 420, horizontalPadding: 40);
                return;
            }
            if (ParityCombo)
            {
                desktop.MainWindow = CreateControlFixture(new AwA.FluentUI.ComboBox("Blue", "Green", "Red", "Yellow")
                {
                    Header = "Colors",
                    AriaLabel = "Colors",
                    PlaceholderText = "Pick a color",
                    DefaultSelectedIndex = ParityComboGreen ? 1 : -1,
                    Style = "width:200px",
                }, top: 267, height: 502);
                return;
            }
            if (ParitySlider is double sliderValue)
            {
                desktop.MainWindow = CreateControlFixture(new AwA.FluentUI.Slider
                {
                    AriaLabel = "Simple example",
                    Style = "width:200px",
                    DefaultValue = sliderValue,
                }, top: 48, height: 550);
                return;
            }
            if (ParityToggle is bool isOn)
            {
                desktop.MainWindow = CreateToggleFixture(isOn);
                return;
            }
            static AwAUI.Platform.WindowBackdrop ToPlatformBackdrop(GalleryMaterial material) => material switch
            {
                GalleryMaterial.Mica => AwAUI.Platform.WindowBackdrop.Mica,
                GalleryMaterial.MicaAlt => AwAUI.Platform.WindowBackdrop.MicaAlt,
                GalleryMaterial.Acrylic => AwAUI.Platform.WindowBackdrop.Acrylic,
                _ => AwAUI.Platform.WindowBackdrop.None
            };

            string[] launchArguments = Environment.GetCommandLineArgs();
            bool systemCaptionInput = false;
#if AWAUI_GALLERY_APPWINDOW
            systemCaptionInput = OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621) &&
                !launchArguments.Contains("--software");
            if (systemCaptionInput) NativeGalleryFrame.InitializeThread();
#endif
            bool windows = OperatingSystem.IsWindows();
            bool nativeFrame = !windows || systemCaptionInput || launchArguments.Contains("--native-window");
            var view = new GalleryView
            {
                UsePlatformChrome = nativeFrame,
                SystemCaptionInput = systemCaptionInput,
                ShowWindowCaptionButtons = windows
            };
            var preferencesPath = GalleryPreferencesStore.DesktopPath;
            // Fixture only: installed Gallery capture viewport at 192 DPI. Do not touch normal preferences.
            bool paritySettings = launchArguments.Contains("--parity-shell-settings");
            bool parityShell = paritySettings || launchArguments.Contains("--parity-shell-compact");
            var preferences = parityShell ? GalleryPreferences.Default : GalleryPreferencesStore.Read(preferencesPath);
            bool allowMaterials = OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621) &&
                !Environment.GetCommandLineArgs().Contains("--software");
            var window = new Window(new WindowOptions
            {
                Title = AcceptanceTaskbarCaption ?? "AwA.FluentUI Gallery",
                // Start with an alpha-capable swapchain so switching back from Solid is supported.
                TransparentBackground = allowMaterials,
                Backdrop = allowMaterials ? ToPlatformBackdrop(preferences.Material) : AwAUI.Platform.WindowBackdrop.None,
                Size = parityShell ? new Size(840, 501) : new Size(1280, 860),
                // Below ~900px the 320px navigation pane and the card grid stop being usable.
                MinWidth = 440,
                MinHeight = 400,
                // Windows owns the extended frame, resizing, drag and Snap. The app supplies title content.
                Decorations = !windows || systemCaptionInput ? WindowDecorations.System :
                    nativeFrame ? WindowDecorations.ExtendClientArea : WindowDecorations.None,
                // 无边框窗口也要参与 Windows 11 的贴靠布局（悬停最大化按钮的布局选择器）。
#if AWAUI_LOCAL_SNAP_LAYOUTS
                // The pinned NuGet release lacks this option; FluentWindowShell handles its hit-testing.
                EnableSnapLayouts = true,
#endif
            }) { Content = view };
            view.ConfigureSettings(preferences,
                allowMaterials ? material =>
                {
                    var desired = ToPlatformBackdrop(material);
                    window.Backdrop = desired;
                    if (window.Backdrop == desired) return true;
                    window.Backdrop = AwAUI.Platform.WindowBackdrop.None;
                    return false;
                } : null,
                parityShell ? null : next => GalleryPreferencesStore.Save(preferencesPath,
                    allowMaterials ? next : next with { Material = preferences.Material }));
            if (paritySettings) view.OpenSettingsForParityCapture();
#if AWAUI_GALLERY_APPWINDOW
            if (systemCaptionInput) window.Opened += NativeGalleryFrame.Attach;
#endif
            window.Opened += _ => view.RefreshWindowMaterial();
            window.Activated += _ => view.RefreshAppearance();
            // Diagnostic: confirm the borderless window reports its maximize button to Windows, which is
            // what makes the snap layout flyout actually snap. Written next to the app for inspection.
            if (windows)
            {
                window.Opened += _ => Task.Delay(800).ContinueWith(_ => SnapDiagnostics.Write(nativeFrame));
                window.Opened += _ => Task.Delay(4000).ContinueWith(_ =>
                    MemoryReport.Write(System.IO.Path.Combine(AppContext.BaseDirectory, "memory-report.txt")));
            }
            desktop.MainWindow = window;
        }
    }
}
