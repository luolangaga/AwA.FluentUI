using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Chrome;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using NativeButton = global::Avalonia.Controls.Button;

namespace AwA.FluentUI.Avalonia;

internal static class AwAWindowChrome
{
    internal const double CaptionHeight = 48;
    private const double CaptionWidth = 46;

    internal static ControlTheme CreateTheme(FluentWindow owner, Func<Control?>? createSlot)
    {
        var theme = new ControlTheme(typeof(WindowDrawnDecorations));
        theme.Setters.Add(new Setter(WindowDrawnDecorations.DefaultTitleBarHeightProperty, CaptionHeight));
        // Keep the Windows border, shadows and non-client sizing; don't draw a second frame.
        theme.Setters.Add(new Setter(WindowDrawnDecorations.DefaultFrameThicknessProperty, new Thickness(0)));
        theme.Setters.Add(new Setter(WindowDrawnDecorations.DefaultShadowThicknessProperty, new Thickness(0)));
        theme.Setters.Add(new Setter(WindowDrawnDecorations.TemplateProperty, new ChromeTemplate(owner, createSlot)));
        return theme;
    }

    private sealed class ChromeTemplate(FluentWindow owner, Func<Control?>? createSlot) : IWindowDrawnDecorationsTemplate
    {
        public TemplateResult<WindowDrawnDecorationsContent> Build()
        {
            var scope = new NameScope();
            var bar = new Grid
            {
                Name = "PART_TitleBar",
                Height = CaptionHeight,
                VerticalAlignment = VerticalAlignment.Top,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                ClipToBounds = true,
                ColumnDefinitions = new ColumnDefinitions(createSlot is null ? "*,Auto,Auto" : "*,*,Auto"),
            };
            scope.Register(bar.Name, bar);
            WindowDecorationProperties.SetElementRole(bar, WindowDecorationsElementRole.TitleBar);
            bar.Bind(Panel.BackgroundProperty, bar.GetResourceObservable("SolidBackgroundFillColorSecondaryBrush",
                x => AsBrush(x) ?? Pick(bar, "#F3F3F3", "#202020")));

            var title = new TextBlock
            {
                Margin = new Thickness(12, 0, 12, 0),
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                TextWrapping = TextWrapping.NoWrap,
                FontSize = 13,
                FontWeight = FontWeight.SemiBold,
                IsHitTestVisible = false,
            };
            title.Bind(TextBlock.TextProperty, new Binding(nameof(Window.Title)) { Source = owner });
            title.Bind(TextBlock.ForegroundProperty, title.GetResourceObservable("TextFillColorPrimaryBrush",
                x => AsBrush(x) ?? Pick(title, "#1B1B1B", "#FFFFFF")));
            bar.Children.Add(title);

            if (createSlot?.Invoke() is { } content)
            {
                // Mark only the additional interactive slot HTCLIENT, not the filler around it.
                var slot = new Border
                {
                    Child = content,
                    Margin = new Thickness(8, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    ClipToBounds = true,
                    Background = Brushes.Transparent,
                };
                Grid.SetColumn(slot, 1);
                WindowDecorationProperties.SetElementRole(slot, WindowDecorationsElementRole.User);
                bar.Children.Add(slot);
            }

            var minimize = Caption(scope, "PART_MinimizeButton", "\uE921", WindowDecorationsElementRole.MinimizeButton);
            var maximize = Caption(scope, "PART_MaximizeButton", "\uE922", WindowDecorationsElementRole.MaximizeButton);
            var close = Caption(scope, "PART_CloseButton", "\uE8BB", WindowDecorationsElementRole.CloseButton);
            var captions = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Children = { minimize, maximize, close },
            };
            Grid.SetColumn(captions, 2);
            bar.Children.Add(captions);

            void SetMaxGlyph()
            {
                var maximized = owner.WindowState == WindowState.Maximized;
                maximize.Glyph.Text = maximized ? "\uE923" : "\uE922";
                var label = maximized ? "Restore" : "Maximize";
                AutomationProperties.SetName(maximize, label);
                ToolTip.SetTip(maximize, label);
            }

            void StateChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
            {
                if (args.Property == Window.WindowStateProperty)
                    SetMaxGlyph();
            }

            bar.AttachedToVisualTree += (_, _) =>
            {
                owner.PropertyChanged += StateChanged;
                SetMaxGlyph();
            };
            bar.DetachedFromVisualTree += (_, _) => owner.PropertyChanged -= StateChanged;
            ToolTip.SetTip(minimize, "Minimize");
            ToolTip.SetTip(close, "Close");

            // The native template parts own the command and accessibility paths. Roles only
            // supply non-client hit testing; no manual caption Click/drag handlers are added.
            scope.Complete();
            return new TemplateResult<WindowDrawnDecorationsContent>(
                new WindowDrawnDecorationsContent { Overlay = bar }, scope);
        }

        object? ITemplate.Build() => Build();
    }

    private static CaptionButton Caption(INameScope scope, string name, string glyph, WindowDecorationsElementRole role)
    {
        var button = new CaptionButton(glyph, role)
        {
            Name = name,
            Width = CaptionWidth,
            Height = CaptionHeight,
            MinWidth = 0,
            Padding = new Thickness(0),
            CornerRadius = new CornerRadius(0),
            BorderThickness = new Thickness(1),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
        };
        scope.Register(name, button);
        return button;
    }

    private sealed class CaptionButton : NativeButton
    {
        private static readonly ControlTheme PaintTheme = CreatePaintTheme();
        private readonly WindowDecorationsElementRole _role;
        private bool _ready;
        internal TextBlock Glyph { get; }

        internal CaptionButton(string glyph, WindowDecorationsElementRole role)
        {
            _role = role;
            Theme = PaintTheme;
            Glyph = new TextBlock
            {
                Text = glyph,
                FontSize = 10,
                FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
                IsHitTestVisible = false,
            };
            AutomationProperties.SetIsControlElementOverride(Glyph, false);
            Glyph.Bind(TextBlock.ForegroundProperty, new Binding(nameof(Foreground)) { Source = this });
            Content = Glyph;
            ActualThemeVariantChanged += (_, _) => Repaint();
            AttachedToVisualTree += (_, _) => Repaint();
            _ready = true;
            Repaint();
        }

        private void Repaint()
        {
            var isClose = _role == WindowDecorationsElementRole.CloseButton;
            // A disabled Maximize/Minimize button must not advertise native Snap or caption commands.
            WindowDecorationProperties.SetElementRole(this, IsEffectivelyEnabled
                ? _role : WindowDecorationsElementRole.User);
            Background = !IsEffectivelyEnabled ? Brushes.Transparent
                : IsPressed ? isClose ? Brush.Parse("#A5261A") : Pick(this, "#06000000", "#0AFFFFFF")
                : IsPointerOver ? isClose ? Brush.Parse("#C42B1C") : Pick(this, "#0A000000", "#0FFFFFFF")
                : Brushes.Transparent;
            Foreground = !IsEffectivelyEnabled
                ? Lookup(this, "TextFillColorDisabledBrush", "#616161", "#9B9B9B")
                : isClose && (IsPointerOver || IsPressed) ? Brushes.White
                : Lookup(this, "TextFillColorPrimaryBrush", "#1B1B1B", "#FFFFFF");
            BorderBrush = IsFocused
                ? Lookup(this, "AccentFillColorDefaultBrush", "#0067C0", "#4CC2FF")
                : Brushes.Transparent;
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (_ready && (change.Property == IsPointerOverProperty || change.Property == IsPressedProperty
                || change.Property == IsEffectivelyEnabledProperty || change.Property == IsFocusedProperty))
                Repaint();
        }

        private static ControlTheme CreatePaintTheme()
        {
            var theme = new ControlTheme(typeof(NativeButton));
            theme.Setters.Add(new Setter(TemplateProperty, new FuncControlTemplate<NativeButton>((_, scope) =>
            {
                var presenter = new ContentPresenter { Name = "PART_ContentPresenter" };
                presenter.Bind(ContentPresenter.ContentProperty, new TemplateBinding(ContentProperty));
                presenter.Bind(ContentPresenter.ForegroundProperty, new TemplateBinding(ForegroundProperty));
                presenter.Bind(ContentPresenter.BackgroundProperty, new TemplateBinding(BackgroundProperty));
                presenter.Bind(ContentPresenter.BorderBrushProperty, new TemplateBinding(BorderBrushProperty));
                presenter.Bind(ContentPresenter.BorderThicknessProperty, new TemplateBinding(BorderThicknessProperty));
                presenter.Bind(ContentPresenter.HorizontalContentAlignmentProperty, new TemplateBinding(HorizontalContentAlignmentProperty));
                presenter.Bind(ContentPresenter.VerticalContentAlignmentProperty, new TemplateBinding(VerticalContentAlignmentProperty));
                scope.Register(presenter.Name, presenter);
                return presenter;
            })));
            return theme;
        }
    }

    private static IBrush Lookup(Control control, string key, string light, string dark) =>
        AsBrush(control.FindResource(control.ActualThemeVariant, key)) ?? Pick(control, light, dark);

    private static IBrush? AsBrush(object? value) => value switch
    {
        IBrush brush => brush,
        Color color => new SolidColorBrush(color),
        _ => null,
    };

    private static IBrush Pick(Control control, string light, string dark)
    {
        for (var variant = control.ActualThemeVariant; variant is not null; variant = variant.InheritVariant)
            if (variant == ThemeVariant.Dark)
                return Brush.Parse(dark);
        return Brush.Parse(light);
    }
}
