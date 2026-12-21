# AwA.FluentUI exported API

Generated from the original `AwA.FluentUI` assembly, source build **0.1.0-preview.2**.
**329 exported types**. Search for the exact type heading.
This source inventory is not a statement of package publication or platform support.
Declared public members only. See the base type for inherited members; check source for semantic defaults, nullable reference annotations, and generic constraints.
Regenerate or validate with [catalog maintenance](catalog-maintenance.md).

## `AwA.FluentUI.AcrylicBrush`

Class; base: `AwA.FluentUI.FluentBrush`.

- `AcrylicBrush()`
- `AwA.FluentUI.AcrylicKind Kind { get; set; }`
- `double BlurAmount { get; set; }`
- `double TintOpacity { get; set; }`
- `string FallbackColor { get; set; }`
- `string TintColor { get; set; }`
- `string ToCss()`

## `AwA.FluentUI.AcrylicKind`

Enum.

- `Background = 0`
- `InApp = 1`
- `BackgroundAcrylic = 2`

## `AwA.FluentUI.ActivityFeedLayout`

Class; base: `AwA.FluentUI.CollectionLayout`.

- `ActivityFeedLayout()`
- `double ColumnSpacing { get; init; }`
- `double MinItemHeight { get; init; }`
- `double RowSpacing { get; init; }`
- `AwAUI.UI.Node Arrange(AwAUI.UI.NodeList items)`

## `AwA.FluentUI.AdaptiveGrid`

Abstract class; base: `AwA.FluentUI.LayoutControl`.

- `double ItemHeight { get; set; }`
- `double ItemWidth { get; set; }`
- `double Spacing { get; set; }`
- `int MaximumRowsOrColumns { get; set; }`

## `AwA.FluentUI.AlignmentExtensions`

Static class.

- `static string ToCss(this AwA.FluentUI.HorizontalAlignment value)`
- `static string ToCss(this AwA.FluentUI.VerticalAlignment value)`
- `static void Apply<T>(this AwA.FluentUI.Style style, T control)`

## `AwA.FluentUI.AnimatedIcon`

Class; base: `AwA.FluentUI.AnimatedVisualPlayer`.

- `AnimatedIcon(AwA.FluentUI.AnimatedVisualSource source = AwA.FluentUI.AnimatedVisualSource.AnimatedSettingsVisualSource)`
- `AwA.FluentUI.IconSource FallbackIconSource { get; set; }`
- `string CurrentState { get; }`
- `string State { get; set; }`
- `void SetState(string next)`

## `AwA.FluentUI.AnimatedVisual`

Class.

- `System.Collections.Generic.IReadOnlyDictionary<string, double> Markers { get; }`
- `System.TimeSpan Duration { get; }`
- `int FrameCount { get; }`
- `AwAUI.Svg.SvgDocument Frame(double progress)`
- `static AwA.FluentUI.AnimatedVisual Load(AwA.FluentUI.AnimatedVisualSource source)`
- `string FrameMarkup(double progress)`

## `AwA.FluentUI.AnimatedVisualPlayer`

Class; base: `AwAUI.Controls.Control`.

- `AnimatedVisualPlayer()`
- `AwA.FluentUI.AnimatedVisualSource Source { get; set; }`
- `System.Action Completed { get; set; }`
- `bool AutoPlay { get; set; }`
- `bool IsLooping { get; set; }`
- `bool IsPlaying { get; }`
- `double PlaybackRate { get; set; }`
- `double Progress { get; }`
- `float Size { get; set; }`
- `void Pause()`
- `void Play(double from = 0, double to = 1, bool loop = false)`
- `void Resume()`
- `void SetProgress(double progress)`
- `void Stop()`

## `AwA.FluentUI.AnimatedVisualSource`

Enum.

- `AnimatedAcceptVisualSource = 0`
- `AnimatedBackVisualSource = 1`
- `AnimatedCopyVisualSource = 2`
- `AnimatedChevronDownSmallVisualSource = 3`
- `AnimatedChevronRightDownSmallVisualSource = 4`
- `AnimatedChevronUpDownSmallVisualSource = 5`
- `AnimatedFindVisualSource = 6`
- `AnimatedGlobalNavigationButtonVisualSource = 7`
- `AnimatedSettingsVisualSource = 8`
- `LottieLogo1 = 9`

## `AwA.FluentUI.AnnotatedScrollBar`

Class; base: `AwA.FluentUI.ScrollBar`.

- `AnnotatedScrollBar()`
- `System.Action<AwA.FluentUI.ScrollAnnotation> DetailLabelRequested { get; set; }`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.ScrollAnnotation> Labels { get; set; }`

## `AwA.FluentUI.AppBarButton`

Class; base: `AwAUI.UI.Component`.

- `AppBarButton(string label = "", string icon = null, System.Action click = null)`
- `AwA.FluentUI.CommandBarLabelPosition LabelPosition { get; set; }`
- `AwAUI.UI.Node Content { get; set; }`
- `System.Action Click { get; set; }`
- `System.Windows.Input.ICommand Command { get; set; }`
- `bool IsEnabled { get; set; }`
- `bool? IsCompact { get; set; }`
- `int DynamicOverflowOrder { get; set; }`
- `object CommandParameter { get; set; }`
- `string Icon { get; set; }`
- `string KeyboardAcceleratorTextOverride { get; set; }`
- `string Label { get; set; }`
- `void Invoke()`

## `AwA.FluentUI.AppBarClosedDisplayMode`

Enum.

- `Compact = 0`
- `Minimal = 1`
- `Hidden = 2`

## `AwA.FluentUI.AppBarSeparator`

Class; base: `AwA.FluentUI.AppBarButton`.

- `AppBarSeparator()`

## `AwA.FluentUI.AppBarToggleButton`

Class; base: `AwA.FluentUI.AppBarButton`.

- `AppBarToggleButton(string label = "", string icon = null, System.Action<bool> changed = null)`
- `System.Action<bool> IsCheckedChanged { get; set; }`
- `bool IsChecked { get; set; }`

## `AwA.FluentUI.AreaSeries`

Class; base: `AwA.FluentUI.ChartSeries`.

- `AreaSeries()`

## `AwA.FluentUI.AutoSuggestBox`

Class; base: `AwA.FluentUI.EditorField`.

- `AutoSuggestBox()`
- `System.Action<System.Exception> ItemsSourceError { get; set; }`
- `System.Action<bool> IsSuggestionListOpenChanged { get; set; }`
- `System.Action<object> SuggestionChosen { get; set; }`
- `System.Action<string> QuerySubmitted { get; set; }`
- `System.Action<string> TextChanged { get; set; }`
- `System.Collections.Generic.IReadOnlyList<object> ItemsSource { get; set; }`
- `System.Func<object, AwAUI.UI.Node> ItemTemplate { get; set; }`
- `System.Func<object, string, bool> ItemFilter { get; set; }`
- `System.Func<object, string> ItemText { get; set; }`
- `System.Func<string, System.Threading.CancellationToken, System.Threading.Tasks.Task<System.Collections.Generic.IEnumerable<object>>> ItemsSourceProvider { get; set; }`
- `System.TimeSpan Debounce { get; set; }`
- `bool ShowDeleteButton { get; set; }`
- `bool? IsSuggestionListOpen { get; set; }`
- `double MaxSuggestionListHeight { get; set; }`
- `int MinimumPrefixLength { get; set; }`
- `string DefaultText { get; set; }`
- `string QueryIcon { get; set; }`
- `string Text { get; set; }`

## `AwA.FluentUI.BackdropKind`

Enum.

- `Mica = 0`
- `MicaAlt = 1`
- `Acrylic = 2`
- `Solid = 3`

## `AwA.FluentUI.BarSeries`

Class; base: `AwA.FluentUI.ChartSeries`.

- `BarSeries()`
- `AwA.FluentUI.ChartOrientation Orientation { get; set; }`

## `AwA.FluentUI.BitmapIcon`

Class; base: `AwA.FluentUI.ImageIcon`.

- `BitmapIcon(AwAUI.UI.ImageSource source = null)`
- `bool ShowAsMonochrome { get; set; }`

## `AwA.FluentUI.BitmapIconSource`

Class; base: `AwA.FluentUI.IconSource`.

- `BitmapIconSource(AwAUI.UI.ImageSource Source)`
- `AwAUI.UI.ImageSource Source { get; init; }`
- `AwA.FluentUI.BitmapIconSource <Clone>$()`
- `AwA.FluentUI.IconElement Create()`
- `bool Equals(AwA.FluentUI.BitmapIconSource other)`
- `bool Equals(AwA.FluentUI.IconSource other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.BitmapIconSource left, AwA.FluentUI.BitmapIconSource right)`
- `static bool op_Inequality(AwA.FluentUI.BitmapIconSource left, AwA.FluentUI.BitmapIconSource right)`
- `string ToString()`
- `void Deconstruct(out AwAUI.UI.ImageSource Source)`

## `AwA.FluentUI.BitmapImage`

Class.

- `BitmapImage(string UriSource)`
- `bool AutoPlay { get; init; }`
- `int? DecodePixelHeight { get; init; }`
- `int? DecodePixelWidth { get; init; }`
- `string DecodePixelType { get; init; }`
- `string UriSource { get; init; }`
- `AwA.FluentUI.BitmapImage <Clone>$()`
- `bool Equals(AwA.FluentUI.BitmapImage other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static AwAUI.UI.ImageSource op_Implicit(AwA.FluentUI.BitmapImage value)`
- `static bool op_Equality(AwA.FluentUI.BitmapImage left, AwA.FluentUI.BitmapImage right)`
- `static bool op_Inequality(AwA.FluentUI.BitmapImage left, AwA.FluentUI.BitmapImage right)`
- `string ToString()`
- `void Deconstruct(out string UriSource)`

## `AwA.FluentUI.Bold`

Class; base: `AwA.FluentUI.Span`.

- `Bold()`
- `Bold(string text)`

## `AwA.FluentUI.Border`

Class; base: `AwA.FluentUI.LayoutControl`.

- `Border(AwAUI.UI.Node child = null)`
- `AwAUI.UI.Node Child { get; set; }`

## `AwA.FluentUI.BreadcrumbBar`

Class; base: `AwAUI.UI.Component`.

- `BreadcrumbBar(params AwA.FluentUI.BreadcrumbBarItem[] items)`
- `System.Action<int> ItemClicked { get; set; }`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.BreadcrumbBarItem> Items { get; set; }`
- `System.Collections.Generic.IReadOnlyList<object> ItemsPanel { get; set; }`
- `System.Collections.IEnumerable ItemsSource { get; set; }`
- `System.Func<object, AwAUI.UI.Node> HeaderTemplate { get; set; }`
- `System.Func<object, AwAUI.UI.Node> ItemTemplate { get; set; }`
- `System.Func<object, AwAUI.UI.Node> LeftHeaderTemplate { get; set; }`
- `System.Func<object, AwAUI.UI.Node> RightHeaderTemplate { get; set; }`
- `System.Func<object, AwAUI.UI.Node> TitleTemplate { get; set; }`
- `bool IsHeaderItemsCarouselEnabled { get; set; }`
- `int MaxVisibleItems { get; set; }`
- `string HeaderFocusVisualPlacement { get; set; }`
- `void Invoke(int index)`

## `AwA.FluentUI.BreadcrumbBarItem`

Class.

- `BreadcrumbBarItem(string content = "", System.Action click = null)`
- `System.Action Click { get; set; }`
- `System.Func<object, AwAUI.UI.Node> ContentTemplate { get; set; }`
- `object Tag { get; set; }`
- `string Content { get; set; }`

## `AwA.FluentUI.BrushMappingMode`

Enum.

- `RelativeToBoundingBox = 0`
- `Absolute = 1`

## `AwA.FluentUI.Button`

Class; base: `AwA.FluentUI.FluentButtonBase`.

- `Button()`
- `Button(AwAUI.UI.Node content)`
- `Button(string content, System.Action<AwAUI.UI.PointerEvent> onClick = null)`
- `bool IsAccent { get; set; }`
- `bool IsSubtle { get; set; }`
- `bool IsThreeState { get; set; }`
- `object Flyout { get; set; }`

## `AwA.FluentUI.CalendarDatePicker`

Class; base: `AwA.FluentUI.PickerField`.

- `CalendarDatePicker()`
- `System.Action<System.DateTime?> DateChanged { get; set; }`
- `System.DateTime MaxDate { get; set; }`
- `System.DateTime MinDate { get; set; }`
- `System.DateTime? Date { get; set; }`
- `System.DateTime? DefaultDate { get; set; }`
- `System.DayOfWeek FirstDayOfWeek { get; set; }`
- `System.Func<System.DateTime, bool> IsBlackout { get; set; }`
- `bool IsOutOfScopeEnabled { get; set; }`
- `bool IsTodayHighlighted { get; set; }`
- `string DateFormat { get; set; }`

## `AwA.FluentUI.CalendarView`

Class; base: `AwAUI.Controls.Control`.

- `CalendarView()`
- `AwA.FluentUI.CalendarViewDisplayMode DisplayMode { get; set; }`
- `AwA.FluentUI.CalendarViewSelectionMode SelectionMode { get; set; }`
- `System.Action<AwA.FluentUI.CalendarViewDisplayMode> DisplayModeChanged { get; set; }`
- `System.Action<System.Collections.Generic.IReadOnlyList<System.DateTime>> SelectedDatesChanged { get; set; }`
- `System.Action<System.DateTime> DisplayDateChanged { get; set; }`
- `System.Collections.Generic.IReadOnlyList<System.DateTime> DefaultSelectedDates { get; set; }`
- `System.Collections.Generic.IReadOnlyList<System.DateTime> SelectedDates { get; set; }`
- `System.DateTime MaxDate { get; set; }`
- `System.DateTime MinDate { get; set; }`
- `System.DateTime? DisplayDate { get; set; }`
- `System.DayOfWeek FirstDayOfWeek { get; set; }`
- `System.Func<System.DateTime, bool> IsBlackout { get; set; }`
- `System.Func<System.DateTime, string> DensityColor { get; set; }`
- `System.Globalization.CultureInfo Culture { get; set; }`
- `bool IsEnabled { get; set; }`
- `bool IsGroupLabelVisible { get; set; }`
- `bool IsOutOfScopeEnabled { get; set; }`
- `bool IsTodayHighlighted { get; set; }`
- `int NumberOfWeeksInView { get; set; }`
- `void SetDisplayDate(System.DateTime value)`

## `AwA.FluentUI.CalendarViewDisplayMode`

Enum.

- `Month = 0`
- `Year = 1`
- `Decade = 2`

## `AwA.FluentUI.CalendarViewSelectionMode`

Enum.

- `None = 0`
- `Single = 1`
- `Multiple = 2`

## `AwA.FluentUI.Canvas`

Class; base: `AwA.FluentUI.Panel`.

- `Canvas(params AwAUI.UI.Node[] children)`
- `static T SetPosition<T>(T child, double? left = null, double? top = null, double? right = null, double? bottom = null)`

## `AwA.FluentUI.CaptureElement`

Class; base: `AwAUI.UI.Component`.

- `CaptureElement()`
- `AwA.FluentUI.CaptureSource Source { get; set; }`
- `AwAUI.Media.VideoStretch Stretch { get; set; }`
- `System.Action PreviewStarted { get; set; }`
- `System.Action<System.Exception> PreviewFailed { get; set; }`
- `float Height { get; set; }`
- `string AriaLabel { get; set; }`
- `AwAUI.Graphics.Bitmap CaptureFrame()`

## `AwA.FluentUI.CaptureSource`

Delegate.

- `System.Threading.Tasks.Task CaptureSource(System.Action<AwAUI.Graphics.Bitmap> publish, System.Threading.CancellationToken cancellationToken)`

## `AwA.FluentUI.Case`

Class; base: `AwA.FluentUI.ContentPresenter`.

- `Case(object value = null, object content = null)`
- `System.Func<AwAUI.UI.Node> CreateContent { get; set; }`
- `bool IsDefault { get; set; }`
- `object Value { get; set; }`

## `AwA.FluentUI.CategoryAxis`

Class; base: `AwA.FluentUI.ChartAxis`.

- `CategoryAxis()`
- `AwA.FluentUI.ChartSortKey SortKey { get; set; }`
- `AwA.FluentUI.ChartSortOrder SortOrder { get; set; }`

## `AwA.FluentUI.CharacterCasing`

Enum.

- `Normal = 0`
- `Lower = 1`
- `Upper = 2`

## `AwA.FluentUI.Chart`

Class; base: `AwAUI.UI.Component`.

- `Chart()`
- `AwA.FluentUI.ChartAxis XAxis { get; set; }`
- `AwA.FluentUI.ChartAxis YAxis { get; set; }`
- `System.Action<AwA.FluentUI.ChartSeries, bool> SeriesVisibilityChanged { get; set; }`
- `System.Collections.Generic.IReadOnlyDictionary<string, AwA.FluentUI.ChartAxis> Axes { get; set; }`
- `System.Collections.Generic.IReadOnlyDictionary<string, AwA.FluentUI.Samples> Data { get; set; }`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.ChartSeries> Series { get; set; }`
- `bool ShowLegend { get; set; }`
- `float Height { get; set; }`
- `string AccessibleDescription { get; set; }`
- `string AccessibleName { get; set; }`
- `string LegendTitle { get; set; }`
- `string Locale { get; set; }`
- `bool IsSeriesVisible(AwA.FluentUI.ChartSeries series)`
- `void Refresh()`
- `void ToggleSeries(AwA.FluentUI.ChartSeries series)`

## `AwA.FluentUI.ChartAxis`

Abstract class.

- `AwA.FluentUI.ChartGridLines GridLines { get; set; }`
- `bool IsVisible { get; set; }`
- `bool ShowTickLabels { get; set; }`
- `bool ShowTickMarks { get; set; }`
- `double Interval { get; set; }`
- `double? Spacing { get; set; }`
- `object Maximum { get; set; }`
- `object Minimum { get; set; }`
- `string Label { get; set; }`
- `string LabelFormat { get; set; }`
- `string TickBrush { get; set; }`

## `AwA.FluentUI.ChartDash`

Enum.

- `Solid = 0`
- `Dash = 1`
- `Dot = 2`
- `DashDot = 3`
- `DashDotDot = 4`

## `AwA.FluentUI.ChartGridLines`

Enum.

- `None = 0`
- `Major = 1`
- `Minor = 2`

## `AwA.FluentUI.ChartIntervalType`

Enum.

- `Auto = 0`
- `Day = 1`
- `Week = 2`
- `Month = 3`

## `AwA.FluentUI.ChartMarker`

Enum.

- `Circle = 0`
- `Square = 1`
- `Diamond = 2`
- `Triangle = 3`
- `X = 4`
- `Plus = 5`
- `Asterisk = 6`
- `ShortDash = 7`
- `LongDash = 8`

## `AwA.FluentUI.ChartOrientation`

Enum.

- `Vertical = 0`
- `Horizontal = 1`

## `AwA.FluentUI.ChartPointStyle`

Class.

- `ChartPointStyle(string Label = null, AwA.FluentUI.ChartMarker? MarkerShape = null, string MarkerFill = null)`
- `AwA.FluentUI.ChartMarker? MarkerShape { get; init; }`
- `string Label { get; init; }`
- `string MarkerFill { get; init; }`
- `AwA.FluentUI.ChartPointStyle <Clone>$()`
- `bool Equals(AwA.FluentUI.ChartPointStyle other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.ChartPointStyle left, AwA.FluentUI.ChartPointStyle right)`
- `static bool op_Inequality(AwA.FluentUI.ChartPointStyle left, AwA.FluentUI.ChartPointStyle right)`
- `string ToString()`
- `void Deconstruct(out string Label, out AwA.FluentUI.ChartMarker? MarkerShape, out string MarkerFill)`

## `AwA.FluentUI.ChartSeries`

Abstract class.

- `AwA.FluentUI.ChartAxis XAxis { get; set; }`
- `AwA.FluentUI.ChartAxis YAxis { get; set; }`
- `AwA.FluentUI.ChartDash StrokeDashStyle { get; set; }`
- `AwA.FluentUI.ChartMarker MarkerShape { get; set; }`
- `System.Collections.Generic.IReadOnlyDictionary<int, AwA.FluentUI.ChartPointStyle> PointStyles { get; set; }`
- `System.Collections.Generic.IReadOnlyList<object> XValues { get; set; }`
- `System.Collections.Generic.IReadOnlyList<object> YValues { get; set; }`
- `bool IsVisible { get; set; }`
- `bool ShowDataLabels { get; set; }`
- `bool ShowDataMarkers { get; set; }`
- `float StrokeThickness { get; set; }`
- `string DataLabelBrush { get; set; }`
- `string DataMarkerBrush { get; set; }`
- `string Fill { get; set; }`
- `string Stroke { get; set; }`
- `string Title { get; set; }`
- `string XAxisKey { get; set; }`
- `string XValuesKey { get; set; }`
- `string YAxisKey { get; set; }`
- `string YValuesKey { get; set; }`

## `AwA.FluentUI.ChartSortKey`

Enum.

- `Index = 0`
- `Value = 1`

## `AwA.FluentUI.ChartSortOrder`

Enum.

- `Ascending = 0`
- `Descending = 1`

## `AwA.FluentUI.CheckBox`

Class; base: `AwA.FluentUI.FluentInput`.

- `CheckBox()`
- `CheckBox(string content)`
- `AwAUI.UI.NodeList Children { get; set; }`
- `System.Action Checked { get; set; }`
- `System.Action Indeterminate { get; set; }`
- `System.Action Unchecked { get; set; }`
- `System.Action<bool?> IsCheckedChanged { get; set; }`
- `bool IsReadOnly { get; set; }`
- `bool IsThreeState { get; set; }`
- `bool Required { get; set; }`
- `bool? DefaultIsChecked { get; set; }`
- `bool? IsChecked { get; set; }`
- `string Content { get; set; }`
- `string Name { get; set; }`

## `AwA.FluentUI.CollectionLayout`

Class.

- `CollectionLayout()`
- `System.Func<AwAUI.UI.NodeList, AwAUI.UI.Node> ArrangeItems { get; init; }`
- `AwAUI.UI.Node Arrange(AwAUI.UI.NodeList items)`
- `static System.Func<AwAUI.UI.NodeList, AwAUI.UI.Node> op_Implicit(AwA.FluentUI.CollectionLayout layout)`

## `AwA.FluentUI.CollectionViewGroup`

Class.

- `CollectionViewGroup(object Group, System.Collections.Generic.IReadOnlyList<object> GroupItems)`
- `System.Collections.Generic.IReadOnlyList<object> GroupItems { get; init; }`
- `object Group { get; init; }`
- `AwA.FluentUI.CollectionViewGroup <Clone>$()`
- `bool Equals(AwA.FluentUI.CollectionViewGroup other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.CollectionViewGroup left, AwA.FluentUI.CollectionViewGroup right)`
- `static bool op_Inequality(AwA.FluentUI.CollectionViewGroup left, AwA.FluentUI.CollectionViewGroup right)`
- `string ToString()`
- `void Deconstruct(out object Group, out System.Collections.Generic.IReadOnlyList<object> GroupItems)`

## `AwA.FluentUI.CollectionViewSource`

Class.

- `CollectionViewSource()`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.CollectionViewGroup> CollectionGroups { get; }`
- `System.Collections.Generic.IReadOnlyList<object> Groups { get; }`
- `System.Collections.Generic.IReadOnlyList<object> View { get; }`
- `System.Collections.IEnumerable Source { get; set; }`
- `System.Func<object, System.Collections.IEnumerable> GroupItemsSelector { get; set; }`
- `bool IsSourceGrouped { get; set; }`
- `string ItemsPath { get; set; }`
- `System.Collections.Generic.IEnumerator<object> GetEnumerator()`

## `AwA.FluentUI.ColorPicker`

Class; base: `AwAUI.Controls.Control`.

- `ColorPicker()`
- `AwA.FluentUI.ColorSpectrumShape ColorSpectrumShape { get; set; }`
- `AwAUI.Color DefaultColor { get; set; }`
- `AwAUI.Color? Color { get; set; }`
- `System.Action<AwAUI.Color> ColorChanged { get; set; }`
- `System.Collections.Generic.IReadOnlyList<AwAUI.Color> PaletteColors { get; set; }`
- `bool IsAlphaEnabled { get; set; }`
- `bool IsAlphaSliderVisible { get; set; }`
- `bool IsAlphaTextInputVisible { get; set; }`
- `bool IsColorChannelTextInputVisible { get; set; }`
- `bool IsColorPreviewVisible { get; set; }`
- `bool IsColorSliderVisible { get; set; }`
- `bool IsEnabled { get; set; }`
- `bool IsHexInputVisible { get; set; }`
- `bool IsMoreButtonVisible { get; set; }`

## `AwA.FluentUI.ColorSpectrumShape`

Enum.

- `Box = 0`
- `Ring = 1`

## `AwA.FluentUI.ColumnDefinition`

Class; base: `AwAUI.UI.Component`.

- `ColumnDefinition()`
- `ColumnDefinition(AwA.FluentUI.GridLength width)`
- `AwA.FluentUI.GridLength Width { get; set; }`

## `AwA.FluentUI.ComboBox`

Class; base: `AwA.FluentUI.FluentInput`.

- `ComboBox()`
- `ComboBox(params string[] items)`
- `AwAUI.UI.NodeList Children { get; set; }`
- `System.Action<bool> IsDropDownOpenChanged { get; set; }`
- `System.Action<int> SelectedIndexChanged { get; set; }`
- `System.Action<object> SelectionChanged { get; set; }`
- `System.Action<string> TextChanged { get; set; }`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.ComboBoxItem> Items { get; set; }`
- `System.Collections.IEnumerable ItemsSource { get; set; }`
- `System.Func<object, AwAUI.UI.Node> HeaderTemplate { get; set; }`
- `System.Func<object, AwAUI.UI.Node> ItemTemplate { get; set; }`
- `System.Func<object, bool> IsItemEnabled { get; set; }`
- `System.Func<object, string, bool> ItemFilter { get; set; }`
- `System.Func<object, string> ItemText { get; set; }`
- `bool DefaultIsDropDownOpen { get; set; }`
- `bool IsEditable { get; set; }`
- `bool IsReadOnly { get; set; }`
- `bool IsTextSearchEnabled { get; set; }`
- `bool? IsDropDownOpen { get; set; }`
- `double MaxDropDownHeight { get; set; }`
- `int DefaultSelectedIndex { get; set; }`
- `int? SelectedIndex { get; set; }`
- `object SelectedItem { get; set; }`
- `object SelectedValue { get; set; }`
- `string DefaultText { get; set; }`
- `string Description { get; set; }`
- `string DisplayMemberPath { get; set; }`
- `string Header { get; set; }`
- `string ItemContainerStyle { get; set; }`
- `string PlaceholderForeground { get; set; }`
- `string PlaceholderText { get; set; }`
- `string SelectedValuePath { get; set; }`
- `string SelectionChangedTrigger { get; set; }`
- `string Text { get; set; }`

## `AwA.FluentUI.ComboBoxItem`

Class; base: `AwA.FluentUI.FluentInput`.

- `ComboBoxItem()`
- `ComboBoxItem(object content)`
- `AwAUI.UI.NodeList Children { get; set; }`
- `object Content { get; set; }`
- `object Tag { get; set; }`
- `string TextValue { get; set; }`

## `AwA.FluentUI.CommandBar`

Class; base: `AwAUI.UI.Component`.

- `CommandBar(params AwA.FluentUI.AppBarButton[] primary)`
- `AwA.FluentUI.AppBarClosedDisplayMode ClosedDisplayMode { get; set; }`
- `AwA.FluentUI.CommandBarLabelPosition DefaultLabelPosition { get; set; }`
- `AwA.FluentUI.CommandBarOverflowButtonVisibility OverflowButtonVisibility { get; set; }`
- `AwAUI.UI.Node Content { get; set; }`
- `System.Action Closed { get; set; }`
- `System.Action Opened { get; set; }`
- `System.Action<bool> IsOpenChanged { get; set; }`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.AppBarButton> PrimaryCommands { get; set; }`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.AppBarButton> SecondaryCommands { get; set; }`
- `bool IsDynamicOverflowEnabled { get; set; }`
- `bool IsEnabled { get; set; }`
- `bool IsOpen { get; set; }`
- `bool IsSticky { get; set; }`
- `string Style { get; set; }`
- `void Hide()`
- `void Show()`

## `AwA.FluentUI.CommandBarFlyout`

Class; base: `AwA.FluentUI.CommandBar`.

- `CommandBarFlyout(string trigger = "\u547D\u4EE4", params AwA.FluentUI.AppBarButton[] primary)`
- `AwAUI.Controls.Primitives.Placement Placement { get; set; }`
- `AwAUI.UI.Ref<AwAUI.UI.Element> Target { get; set; }`
- `bool AlwaysExpanded { get; set; }`
- `bool AreOpenCloseAnimationsEnabled { get; set; }`
- `object Trigger { get; set; }`
- `void ShowAt(AwAUI.UI.Ref<AwAUI.UI.Element> target)`

## `AwA.FluentUI.CommandBarLabelPosition`

Enum.

- `Default = 0`
- `Bottom = 1`
- `Right = 2`
- `Collapsed = 3`

## `AwA.FluentUI.CommandBarOverflowButtonVisibility`

Enum.

- `Auto = 0`
- `Visible = 1`
- `Collapsed = 2`

## `AwA.FluentUI.CommonNavigationTransitionInfo`

Class; base: `AwA.FluentUI.NavigationTransitionInfo`.

- `CommonNavigationTransitionInfo()`
- `AwA.FluentUI.CommonNavigationTransitionInfo <Clone>$()`
- `bool Equals(AwA.FluentUI.CommonNavigationTransitionInfo other)`
- `bool Equals(AwA.FluentUI.NavigationTransitionInfo other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.CommonNavigationTransitionInfo left, AwA.FluentUI.CommonNavigationTransitionInfo right)`
- `static bool op_Inequality(AwA.FluentUI.CommonNavigationTransitionInfo left, AwA.FluentUI.CommonNavigationTransitionInfo right)`
- `string ToString()`

## `AwA.FluentUI.ContentDialog`

Class; base: `AwAUI.Controls.ContentControl`.

- `ContentDialog()`
- `AwA.FluentUI.ContentDialogButton DefaultButton { get; set; }`
- `System.Action Opened { get; set; }`
- `System.Action<AwA.FluentUI.ContentDialogClosingEventArgs> Closing { get; set; }`
- `System.Action<AwA.FluentUI.ContentDialogResult> Closed { get; set; }`
- `System.Action<System.ComponentModel.CancelEventArgs> CloseButtonClick { get; set; }`
- `System.Action<System.ComponentModel.CancelEventArgs> PrimaryButtonClick { get; set; }`
- `System.Action<System.ComponentModel.CancelEventArgs> SecondaryButtonClick { get; set; }`
- `System.Action<bool> IsOpenChanged { get; set; }`
- `System.Func<object, AwAUI.UI.Node> TitleTemplate { get; set; }`
- `System.Windows.Input.ICommand CloseButtonCommand { get; set; }`
- `System.Windows.Input.ICommand PrimaryButtonCommand { get; set; }`
- `System.Windows.Input.ICommand SecondaryButtonCommand { get; set; }`
- `bool DefaultIsOpen { get; set; }`
- `bool FullSizeDesired { get; set; }`
- `bool IsEnabled { get; set; }`
- `bool IsLightDismissEnabled { get; set; }`
- `bool IsPrimaryButtonEnabled { get; set; }`
- `bool IsSecondaryButtonEnabled { get; set; }`
- `bool? IsOpen { get; set; }`
- `double? Width { get; set; }`
- `object CloseButtonCommandParameter { get; set; }`
- `object PrimaryButtonCommandParameter { get; set; }`
- `object SecondaryButtonCommandParameter { get; set; }`
- `object Title { get; set; }`
- `object Trigger { get; set; }`
- `string CloseButtonText { get; set; }`
- `string PrimaryButtonText { get; set; }`
- `string SecondaryButtonText { get; set; }`
- `System.Threading.Tasks.Task<AwA.FluentUI.ContentDialogResult> ShowAsync()`
- `void Hide(AwA.FluentUI.ContentDialogResult result = AwA.FluentUI.ContentDialogResult.None)`

## `AwA.FluentUI.ContentDialogButton`

Enum.

- `None = 0`
- `Primary = 1`
- `Secondary = 2`
- `Close = 3`

## `AwA.FluentUI.ContentDialogClosingEventArgs`

Class.

- `ContentDialogClosingEventArgs(AwA.FluentUI.ContentDialogResult result)`
- `AwA.FluentUI.ContentDialogResult Result { get; }`

## `AwA.FluentUI.ContentDialogResult`

Enum.

- `None = 0`
- `Primary = 1`
- `Secondary = 2`

## `AwA.FluentUI.ContentPresenter`

Class; base: `AwA.FluentUI.LayoutControl`.

- `ContentPresenter(object content = null)`
- `AwAUI.UI.NodeList Children { get; set; }`
- `System.Func<object, AwAUI.UI.Node> ContentTemplate { get; set; }`
- `object Content { get; set; }`

## `AwA.FluentUI.ContinuumNavigationTransitionInfo`

Class; base: `AwA.FluentUI.NavigationTransitionInfo`.

- `ContinuumNavigationTransitionInfo()`
- `AwA.FluentUI.ContinuumNavigationTransitionInfo <Clone>$()`
- `bool Equals(AwA.FluentUI.ContinuumNavigationTransitionInfo other)`
- `bool Equals(AwA.FluentUI.NavigationTransitionInfo other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.ContinuumNavigationTransitionInfo left, AwA.FluentUI.ContinuumNavigationTransitionInfo right)`
- `static bool op_Inequality(AwA.FluentUI.ContinuumNavigationTransitionInfo left, AwA.FluentUI.ContinuumNavigationTransitionInfo right)`
- `string ToString()`

## `AwA.FluentUI.ControlTemplate`

Class.

- `ControlTemplate(System.Func<AwAUI.Controls.Control, AwAUI.UI.Node> Build)`
- `System.Func<AwAUI.Controls.Control, AwAUI.UI.Node> Build { get; init; }`
- `AwA.FluentUI.ControlTemplate <Clone>$()`
- `bool Equals(AwA.FluentUI.ControlTemplate other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static AwA.FluentUI.ControlTemplate Of(System.Func<AwAUI.Controls.Control, AwAUI.UI.Node> build)`
- `static bool op_Equality(AwA.FluentUI.ControlTemplate left, AwA.FluentUI.ControlTemplate right)`
- `static bool op_Inequality(AwA.FluentUI.ControlTemplate left, AwA.FluentUI.ControlTemplate right)`
- `string ToString()`
- `void Deconstruct(out System.Func<AwAUI.Controls.Control, AwAUI.UI.Node> Build)`

## `AwA.FluentUI.CopyFeedbackIcon`

Class; base: `AwA.FluentUI.AnimatedIcon`.

- `CopyFeedbackIcon()`
- `void ShowCopied()`

## `AwA.FluentUI.DataTemplate`

Class.

- `DataTemplate(System.Func<object, AwAUI.UI.Node> create)`
- `AwAUI.UI.Node LoadContent(object item)`
- `static System.Func<object, AwAUI.UI.Node> op_Implicit(AwA.FluentUI.DataTemplate template)`

## `AwA.FluentUI.DataTemplateSelector`

Class.

- `DataTemplateSelector(System.Func<object, AwA.FluentUI.DataTemplate> select)`
- `AwA.FluentUI.DataTemplate DefaultTemplate { get; init; }`
- `AwA.FluentUI.DataTemplate SelectTemplate(object item)`

## `AwA.FluentUI.DatePicker`

Class; base: `AwA.FluentUI.PickerField`.

- `DatePicker()`
- `System.Action<System.DateTime> DateChanged { get; set; }`
- `System.Action<System.DateTime?> SelectedDateChanged { get; set; }`
- `System.DateTime? DefaultSelectedDate { get; set; }`
- `System.DateTime? SelectedDate { get; set; }`
- `bool DayVisible { get; set; }`
- `bool MonthVisible { get; set; }`
- `bool YearVisible { get; set; }`
- `int MaxYear { get; set; }`
- `int MinYear { get; set; }`

## `AwA.FluentUI.DateTimeAxis`

Class; base: `AwA.FluentUI.ChartAxis`.

- `DateTimeAxis()`
- `AwA.FluentUI.ChartIntervalType IntervalType { get; set; }`

## `AwA.FluentUI.DateTimePickerFlyout`

Class; base: `AwAUI.Controls.Control`.

- `DateTimePickerFlyout()`
- `System.Action Accepted { get; set; }`
- `System.Action Dismissed { get; set; }`
- `System.Action<bool> Closed { get; set; }`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.PickerColumn> Columns { get; set; }`

## `AwA.FluentUI.DesignResourceTable`

Class; base: `AwAUI.Controls.Control`.

- `DesignResourceTable()`
- `System.Collections.Generic.IReadOnlyList<string> Resources { get; set; }`

## `AwA.FluentUI.DesktopAcrylicBackdrop`

Class; base: `AwA.FluentUI.SystemBackdrop`.

- `DesktopAcrylicBackdrop(string TintColor = null, double TintOpacity = 0.8)`
- `AwA.FluentUI.DesktopAcrylicBackdrop <Clone>$()`
- `bool Equals(AwA.FluentUI.DesktopAcrylicBackdrop other)`
- `bool Equals(AwA.FluentUI.SystemBackdrop other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.DesktopAcrylicBackdrop left, AwA.FluentUI.DesktopAcrylicBackdrop right)`
- `static bool op_Inequality(AwA.FluentUI.DesktopAcrylicBackdrop left, AwA.FluentUI.DesktopAcrylicBackdrop right)`
- `string ToString()`
- `void Deconstruct(out string TintColor, out double TintOpacity)`

## `AwA.FluentUI.DrillInNavigationTransitionInfo`

Class; base: `AwA.FluentUI.NavigationTransitionInfo`.

- `DrillInNavigationTransitionInfo()`
- `AwA.FluentUI.DrillInNavigationTransitionInfo <Clone>$()`
- `bool Equals(AwA.FluentUI.DrillInNavigationTransitionInfo other)`
- `bool Equals(AwA.FluentUI.NavigationTransitionInfo other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.DrillInNavigationTransitionInfo left, AwA.FluentUI.DrillInNavigationTransitionInfo right)`
- `static bool op_Inequality(AwA.FluentUI.DrillInNavigationTransitionInfo left, AwA.FluentUI.DrillInNavigationTransitionInfo right)`
- `string ToString()`

## `AwA.FluentUI.DropDownButton`

Class; base: `AwA.FluentUI.FluentInput`.

- `DropDownButton()`
- `DropDownButton(string content)`
- `AwAUI.Controls.Primitives.Placement Placement { get; set; }`
- `AwAUI.UI.NodeList Children { get; set; }`
- `AwAUI.UI.NodeList Items { get; set; }`
- `System.Action<bool> IsOpenChanged { get; set; }`
- `bool DefaultIsOpen { get; set; }`
- `bool? IsOpen { get; set; }`
- `object Content { get; set; }`
- `string MenuAriaLabel { get; set; }`

## `AwA.FluentUI.EditorField`

Abstract class; base: `AwAUI.Controls.Control`.

- `AwAUI.UI.Node HeaderTemplate { get; set; }`
- `bool IsEnabled { get; set; }`
- `bool IsTextContextMenuEnabled { get; set; }`
- `string Description { get; set; }`
- `string Header { get; set; }`
- `string PlaceholderText { get; set; }`

## `AwA.FluentUI.Ellipse`

Class; base: `AwA.FluentUI.Shape`.

- `Ellipse()`

## `AwA.FluentUI.EllipseGeometry`

Class; base: `AwA.FluentUI.Geometry`.

- `EllipseGeometry(AwAUI.Point center, float radiusX, float radiusY)`
- `AwAUI.Point Center { get; set; }`
- `float RadiusX { get; set; }`
- `float RadiusY { get; set; }`

## `AwA.FluentUI.EntranceNavigationTransitionInfo`

Class; base: `AwA.FluentUI.NavigationTransitionInfo`.

- `EntranceNavigationTransitionInfo()`
- `AwA.FluentUI.EntranceNavigationTransitionInfo <Clone>$()`
- `bool Equals(AwA.FluentUI.EntranceNavigationTransitionInfo other)`
- `bool Equals(AwA.FluentUI.NavigationTransitionInfo other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.EntranceNavigationTransitionInfo left, AwA.FluentUI.EntranceNavigationTransitionInfo right)`
- `static bool op_Inequality(AwA.FluentUI.EntranceNavigationTransitionInfo left, AwA.FluentUI.EntranceNavigationTransitionInfo right)`
- `string ToString()`

## `AwA.FluentUI.ExpandDirection`

Enum.

- `Down = 0`
- `Up = 1`

## `AwA.FluentUI.Expander`

Class; base: `AwA.FluentUI.ExpanderBase`.

- `Expander()`
- `Expander(string header, object content)`

## `AwA.FluentUI.ExpanderBase`

Class; base: `AwAUI.Controls.ContentControl`.

- `ExpanderBase()`
- `AwA.FluentUI.ExpandDirection ExpandDirection { get; set; }`
- `AwAUI.UI.Node HeaderControls { get; set; }`
- `System.Action Collapsed { get; set; }`
- `System.Action Expanding { get; set; }`
- `System.Action<bool> IsExpandedChanged { get; set; }`
- `System.Func<object, AwAUI.UI.Node> HeaderTemplate { get; set; }`
- `bool DefaultIsExpanded { get; set; }`
- `bool IsEnabled { get; set; }`
- `bool? IsExpanded { get; set; }`
- `int Padding { get; set; }`
- `object Header { get; set; }`
- `object HeaderIcon { get; set; }`
- `string Description { get; set; }`
- `void Collapse()`
- `void Expand()`
- `void Toggle()`

## `AwA.FluentUI.FlipView`

Class; base: `AwAUI.Controls.Control`.

- `FlipView()`
- `AwAUI.Controls.Primitives.Orientation Orientation { get; set; }`
- `AwAUI.UI.NodeList Children { get; set; }`
- `System.Action<int> SelectedIndexChanged { get; set; }`
- `System.Collections.IEnumerable ItemsSource { get; set; }`
- `System.Func<object, AwAUI.UI.Node> ItemTemplate { get; set; }`
- `bool IsEnabled { get; set; }`
- `bool IsLooping { get; set; }`
- `bool ShowIndicators { get; set; }`
- `bool ShowNavigation { get; set; }`
- `int DefaultSelectedIndex { get; set; }`
- `int? SelectedIndex { get; set; }`

## `AwA.FluentUI.FluentBrush`

Abstract class; base: `AwAUI.Controls.ContentControl`.

- `string ToCss()`

## `AwA.FluentUI.FluentButtonBase`

Abstract class; base: `AwA.FluentUI.FluentInput`.

- `AwAUI.UI.NodeList Children { get; set; }`
- `System.Action<AwAUI.UI.PointerEvent> OnClick { get; set; }`
- `System.Func<object, AwAUI.UI.Node> ContentTemplate { get; set; }`
- `System.Windows.Input.ICommand Command { get; set; }`
- `object CommandParameter { get; set; }`
- `object Content { get; set; }`

## `AwA.FluentUI.FluentColor`

Static class.

- `static string Blend(string hex, double amount)`
- `static string ContrastText(string background)`
- `static string WithAlpha(string hex, double alpha)`

## `AwA.FluentUI.FluentControls`

Static class.

- `static AwAUI.UI.UIHost UseFluentUI(this AwAUI.UI.UIHost host)`

## `AwA.FluentUI.FluentInput`

Abstract class; base: `AwAUI.Controls.Control`.

- `bool IsEnabled { get; set; }`

## `AwA.FluentUI.FluentTitleBar`

Class; base: `AwAUI.UI.Component`.

- `FluentTitleBar()`
- `AwA.FluentUI.IWindowActions WindowActions { get; set; }`
- `AwAUI.UI.ImageSource IconSource { get; set; }`
- `AwAUI.UI.Node Content { get; set; }`
- `AwAUI.UI.Node RightHeader { get; set; }`
- `System.Action BackButtonInvoked { get; set; }`
- `System.Action PaneToggleInvoked { get; set; }`
- `bool IsActive { get; set; }`
- `bool IsBackButtonVisible { get; set; }`
- `bool IsPaneToggleVisible { get; set; }`
- `bool ShowCaptionButtons { get; set; }`
- `double CaptionButtonWidth { get; set; }`
- `double Height { get; set; }`
- `string Background { get; set; }`
- `string PaneToggleLabel { get; set; }`
- `string Title { get; set; }`

## `AwA.FluentUI.FluentWindowChrome`

Static class.

- `static bool Apply(System.IntPtr hwnd, AwA.FluentUI.FluentWindowOptions options)`
- `static bool TryApply(AwAUI.UI.Window window, AwA.FluentUI.FluentWindowOptions options)`
- `static void Refresh(System.IntPtr hwnd)`

## `AwA.FluentUI.FluentWindowExtensions`

Static class.

- `static AwAUI.UI.Window UseFluentChrome(this AwAUI.UI.Window window, System.Action<AwA.FluentUI.FluentWindowOptions> configure = null)`

## `AwA.FluentUI.FluentWindowOptions`

Class.

- `FluentWindowOptions()`
- `AwA.FluentUI.WindowBackdrop Backdrop { get; init; }`
- `bool DarkMode { get; init; }`
- `bool RoundedCorners { get; init; }`
- `string BorderColor { get; init; }`
- `string CaptionColor { get; init; }`
- `string TextColor { get; init; }`
- `AwA.FluentUI.FluentWindowOptions <Clone>$()`
- `bool Equals(AwA.FluentUI.FluentWindowOptions other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static AwA.FluentUI.FluentWindowOptions FromAppearance(AwA.FluentUI.SystemAppearance appearance)`
- `static bool op_Equality(AwA.FluentUI.FluentWindowOptions left, AwA.FluentUI.FluentWindowOptions right)`
- `static bool op_Inequality(AwA.FluentUI.FluentWindowOptions left, AwA.FluentUI.FluentWindowOptions right)`
- `string ToString()`

## `AwA.FluentUI.FluentWindowShell`

Class; base: `AwAUI.UI.Component`.

- `FluentWindowShell()`
- `AwA.FluentUI.IWindowActions WindowActions { get; set; }`
- `AwA.FluentUI.WindowBackdrop Backdrop { get; set; }`
- `AwAUI.UI.ImageSource Icon { get; set; }`
- `AwAUI.UI.Node Content { get; set; }`
- `AwAUI.UI.Node Pane { get; set; }`
- `AwAUI.UI.Node TitleBarContent { get; set; }`
- `System.Action BackButtonInvoked { get; set; }`
- `System.Action PaneToggleInvoked { get; set; }`
- `bool DarkMode { get; }`
- `bool RoundedCorners { get; set; }`
- `bool ShowBackButton { get; set; }`
- `bool ShowCaptionButtons { get; set; }`
- `bool ShowResizeGrips { get; set; }`
- `bool ShowTitleBar { get; set; }`
- `static bool IsSnapLayoutsEnabled { get; }`
- `string PaneToggleLabel { get; set; }`
- `string Title { get; set; }`
- `string TitleBarBackground { get; set; }`
- `void Apply()`

## `AwA.FluentUI.Flyout`

Class; base: `AwA.FluentUI.Popup`.

- `Flyout()`
- `Flyout(string trigger, object content)`
- `bool ShowCloseButton { get; set; }`
- `string CloseButtonText { get; set; }`

## `AwA.FluentUI.FlyoutAnimation`

Class; base: `AwAUI.Controls.ContentControl`.

- `FlyoutAnimation()`
- `AwAUI.Controls.Primitives.Side Direction { get; set; }`
- `bool Autoplay { get; set; }`
- `bool RespectReducedMotion { get; set; }`
- `bool? Open { get; set; }`
- `double? StripSize { get; set; }`
- `int Duration { get; set; }`
- `object OriginElement { get; set; }`
- `object StartRect { get; set; }`
- `string Easing { get; set; }`
- `string Origin { get; set; }`
- `void Cancel()`
- `void Play()`

## `AwA.FluentUI.FocusVisual`

Class; base: `AwAUI.Controls.Control`.

- `FocusVisual()`
- `bool AlwaysVisible { get; set; }`
- `int CornerRadius { get; set; }`
- `int Margin { get; set; }`
- `int PrimaryThickness { get; set; }`
- `int SecondaryThickness { get; set; }`
- `int TargetBorderThickness { get; set; }`

## `AwA.FluentUI.FontIcon`

Class; base: `AwA.FluentUI.IconElement`.

- `FontIcon(string glyph = "")`
- `int FontWeight { get; set; }`
- `string FontFamily { get; set; }`
- `string Glyph { get; set; }`

## `AwA.FluentUI.FontIconSource`

Class; base: `AwA.FluentUI.IconSource`.

- `FontIconSource(string Glyph)`
- `string Glyph { get; init; }`
- `AwA.FluentUI.FontIconSource <Clone>$()`
- `AwA.FluentUI.IconElement Create()`
- `bool Equals(AwA.FluentUI.FontIconSource other)`
- `bool Equals(AwA.FluentUI.IconSource other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.FontIconSource left, AwA.FluentUI.FontIconSource right)`
- `static bool op_Inequality(AwA.FluentUI.FontIconSource left, AwA.FluentUI.FontIconSource right)`
- `string ToString()`
- `void Deconstruct(out string Glyph)`

## `AwA.FluentUI.Frame`

Class; base: `AwAUI.UI.Component`.

- `Frame()`
- `Frame(AwAUI.UI.Node page)`
- `AwA.FluentUI.NavigationTransition Transition { get; set; }`
- `AwAUI.UI.Node Content { get; set; }`
- `System.Action<AwAUI.UI.Node> Navigated { get; set; }`
- `System.Func<AwAUI.UI.Node, bool> Navigating { get; set; }`
- `bool CanGoBack { get; }`
- `bool CanGoForward { get; }`
- `bool IsNavigationStackEnabled { get; set; }`
- `int BackStackDepth { get; }`
- `bool GoBack()`
- `bool GoForward()`
- `bool Navigate(AwAUI.UI.Node page, AwA.FluentUI.NavigationTransition? transition = null)`
- `void ClearHistory()`

## `AwA.FluentUI.Geometry`

Abstract class.

No declared public members.

## `AwA.FluentUI.GeometryGroup`

Class; base: `AwA.FluentUI.Geometry`.

- `GeometryGroup(params AwA.FluentUI.Geometry[] children)`
- `AwAUI.Graphics.FillRule FillRule { get; set; }`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.Geometry> Children { get; set; }`

## `AwA.FluentUI.GeometryShape`

Class; base: `AwA.FluentUI.Shape`.

- `GeometryShape(AwA.FluentUI.Geometry data = null)`
- `AwA.FluentUI.Geometry Data { get; set; }`
- `AwAUI.Graphics.FillRule FillRule { get; set; }`

## `AwA.FluentUI.GradientStop`

Class.

- `GradientStop(string Color, double Offset)`
- `double Offset { get; init; }`
- `string Color { get; init; }`
- `AwA.FluentUI.GradientStop <Clone>$()`
- `bool Equals(AwA.FluentUI.GradientStop other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.GradientStop left, AwA.FluentUI.GradientStop right)`
- `static bool op_Inequality(AwA.FluentUI.GradientStop left, AwA.FluentUI.GradientStop right)`
- `string ToString()`
- `void Deconstruct(out string Color, out double Offset)`

## `AwA.FluentUI.Grid`

Class; base: `AwA.FluentUI.Panel`.

- `Grid(params AwAUI.UI.Node[] children)`
- `AwA.FluentUI.GridColumnDefinitions ColumnDefinitions { get; set; }`
- `AwA.FluentUI.GridRowDefinitions RowDefinitions { get; set; }`
- `double ColumnSpacing { get; set; }`
- `double RowSpacing { get; set; }`
- `static T At<T>(T child, int row = 0, int column = 0, int rowSpan = 1, int columnSpan = 1)`

## `AwA.FluentUI.GridAxis`

Enum.

- `Rows = 0`
- `Columns = 1`

## `AwA.FluentUI.GridColumnDefinitions`

Class; base: `AwA.FluentUI.GridDefinitions`.

- `GridColumnDefinitions(params AwA.FluentUI.ColumnDefinition[] columns)`
- `static AwA.FluentUI.GridColumnDefinitions op_Implicit(string text)`

## `AwA.FluentUI.GridDefinitions`

Class; base: `AwAUI.UI.Component`.

- `GridDefinitions(AwA.FluentUI.GridAxis axis, params AwAUI.UI.Node[] definitions)`
- `AwA.FluentUI.GridAxis Axis { get; set; }`
- `AwAUI.UI.NodeList Children { get; set; }`

## `AwA.FluentUI.GridLength`

Struct.

- `static AwA.FluentUI.GridLength Auto { get; }`
- `bool Equals(AwA.FluentUI.GridLength other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static AwA.FluentUI.GridLength Parse(string text)`
- `static AwA.FluentUI.GridLength Pixels(double value)`
- `static AwA.FluentUI.GridLength Star(double weight = 1)`
- `static AwA.FluentUI.GridLength op_Implicit(double value)`
- `static AwA.FluentUI.GridLength op_Implicit(string text)`
- `static bool op_Equality(AwA.FluentUI.GridLength left, AwA.FluentUI.GridLength right)`
- `static bool op_Inequality(AwA.FluentUI.GridLength left, AwA.FluentUI.GridLength right)`
- `string ToString()`

## `AwA.FluentUI.GridRowDefinitions`

Class; base: `AwA.FluentUI.GridDefinitions`.

- `GridRowDefinitions(params AwA.FluentUI.RowDefinition[] rows)`
- `static AwA.FluentUI.GridRowDefinitions op_Implicit(string text)`

## `AwA.FluentUI.GridView`

Class; base: `AwA.FluentUI.ItemsView`.

- `GridView()`
- `GridView(System.Collections.IEnumerable items)`

## `AwA.FluentUI.GroupStyle`

Class.

- `GroupStyle()`
- `AwA.FluentUI.DataTemplate HeaderTemplate { get; init; }`
- `bool HidesIfEmpty { get; init; }`
- `int Spacing { get; init; }`

## `AwA.FluentUI.HorizontalAlignment`

Enum.

- `Left = 0`
- `Center = 1`
- `Right = 2`
- `Stretch = 3`

## `AwA.FluentUI.Hyperlink`

Class; base: `AwA.FluentUI.Span`.

- `Hyperlink()`
- `Hyperlink(string text)`
- `System.Action Click { get; set; }`
- `System.Action<System.Uri> Navigate { get; set; }`
- `System.Uri NavigateUri { get; set; }`

## `AwA.FluentUI.HyperlinkButton`

Class; base: `AwA.FluentUI.FluentButtonBase`.

- `HyperlinkButton()`
- `HyperlinkButton(string content, string navigateUri = null)`
- `System.Action<System.Uri> OnNavigate { get; set; }`
- `bool Underline { get; set; }`
- `string NavigateUri { get; set; }`

## `AwA.FluentUI.IWindowActions`

Interface.

- `bool IsActive { get; }`
- `bool IsMaximized { get; }`
- `bool BeginDragMove()`
- `bool BeginDragResize(AwAUI.Platform.WindowResizeEdge edge)`
- `bool Minimize()`
- `bool ToggleMaximize()`
- `void Close()`

## `AwA.FluentUI.IconElement`

Abstract class; base: `AwAUI.Controls.Control`.

- `bool MirroredWhenRightToLeft { get; set; }`
- `float Size { get; set; }`
- `string Foreground { get; set; }`

## `AwA.FluentUI.IconSource`

Abstract class.

- `AwA.FluentUI.IconElement Create()`
- `AwA.FluentUI.IconSource <Clone>$()`
- `bool Equals(AwA.FluentUI.IconSource other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.IconSource left, AwA.FluentUI.IconSource right)`
- `static bool op_Inequality(AwA.FluentUI.IconSource left, AwA.FluentUI.IconSource right)`
- `string ToString()`

## `AwA.FluentUI.IconSourceElement`

Class; base: `AwAUI.Controls.Control`.

- `IconSourceElement(AwA.FluentUI.IconSource source)`
- `AwA.FluentUI.IconSource IconSource { get; set; }`

## `AwA.FluentUI.Image`

Class; base: `AwAUI.Controls.Control`.

- `Image(AwAUI.UI.ImageSource source = null)`
- `AwA.FluentUI.Stretch Stretch { get; set; }`
- `AwAUI.UI.ImageSource Source { get; set; }`
- `float? Height { get; set; }`
- `float? Width { get; set; }`
- `string Alt { get; set; }`

## `AwA.FluentUI.ImageIcon`

Class; base: `AwA.FluentUI.IconElement`.

- `ImageIcon(AwAUI.UI.ImageSource source = null)`
- `AwAUI.UI.ImageSource Source { get; set; }`

## `AwA.FluentUI.ImageIconSource`

Class; base: `AwA.FluentUI.IconSource`.

- `ImageIconSource(AwAUI.UI.ImageSource Source)`
- `AwAUI.UI.ImageSource Source { get; init; }`
- `AwA.FluentUI.IconElement Create()`
- `AwA.FluentUI.ImageIconSource <Clone>$()`
- `bool Equals(AwA.FluentUI.IconSource other)`
- `bool Equals(AwA.FluentUI.ImageIconSource other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.ImageIconSource left, AwA.FluentUI.ImageIconSource right)`
- `static bool op_Inequality(AwA.FluentUI.ImageIconSource left, AwA.FluentUI.ImageIconSource right)`
- `string ToString()`
- `void Deconstruct(out AwAUI.UI.ImageSource Source)`

## `AwA.FluentUI.InfoBadge`

Class; base: `AwAUI.Controls.Control`.

- `InfoBadge()`
- `InfoBadge(int value)`
- `int CornerRadius { get; set; }`
- `int Value { get; set; }`
- `object IconSource { get; set; }`
- `string Background { get; set; }`
- `string Foreground { get; set; }`

## `AwA.FluentUI.InfoBar`

Class; base: `AwAUI.Controls.ContentControl`.

- `InfoBar()`
- `InfoBar(string title, string message = "")`
- `AwA.FluentUI.InfoBarSeverity Severity { get; set; }`
- `AwAUI.UI.Node ActionButton { get; set; }`
- `System.Action CloseButtonClick { get; set; }`
- `System.Action<AwA.FluentUI.InfoBarCloseReason> Closed { get; set; }`
- `System.Action<AwA.FluentUI.InfoBarClosingEventArgs> Closing { get; set; }`
- `System.Action<bool> IsOpenChanged { get; set; }`
- `bool DefaultIsOpen { get; set; }`
- `bool IsClosable { get; set; }`
- `bool IsIconVisible { get; set; }`
- `bool? IsOpen { get; set; }`
- `object IconSource { get; set; }`
- `string CloseButtonLabel { get; set; }`
- `string Message { get; set; }`
- `string Title { get; set; }`
- `void Close()`
- `void Open()`

## `AwA.FluentUI.InfoBarCloseReason`

Enum.

- `Programmatic = 0`
- `CloseButton = 1`

## `AwA.FluentUI.InfoBarClosingEventArgs`

Class.

- `InfoBarClosingEventArgs(AwA.FluentUI.InfoBarCloseReason reason)`
- `AwA.FluentUI.InfoBarCloseReason Reason { get; }`

## `AwA.FluentUI.InfoBarPanel`

Class; base: `AwAUI.Controls.ContentControl`.

- `InfoBarPanel()`
- `AwAUI.UI.Node ActionButton { get; set; }`
- `bool Vertical { get; set; }`
- `double? VerticalOrientationPadding { get; set; }`
- `string Message { get; set; }`
- `string Title { get; set; }`

## `AwA.FluentUI.InfoBarSeverity`

Enum.

- `Informational = 0`
- `Success = 1`
- `Warning = 2`
- `Error = 3`

## `AwA.FluentUI.InkCanvas`

Class; base: `AwAUI.UI.Component`.

- `InkCanvas()`
- `AwA.FluentUI.InkCanvas InkPresenter { get; }`
- `AwA.FluentUI.InkCanvas StrokeContainer { get; }`
- `AwA.FluentUI.InkInputDeviceTypes InputDeviceTypes { get; set; }`
- `System.Action<System.Collections.Generic.IReadOnlyList<AwA.FluentUI.InkStroke>> StrokesCollected { get; set; }`
- `System.Action<System.Collections.Generic.IReadOnlyList<AwA.FluentUI.InkStroke>> StrokesErased { get; set; }`
- `System.Action<int> StrokesChanged { get; set; }`
- `bool IsInputEnabled { get; set; }`
- `float Height { get; set; }`
- `float StrokeWidth { get; set; }`
- `int StrokeCount { get; }`
- `string AriaLabel { get; set; }`
- `string Background { get; set; }`
- `string InkColor { get; set; }`
- `AwA.FluentUI.InkStroke[] GetStrokes()`
- `AwA.FluentUI.InkToolSettings CopyDefaultDrawingAttributes()`
- `System.Threading.Tasks.Task LoadAsync(System.IO.Stream input, System.Threading.CancellationToken cancellationToken = default)`
- `System.Threading.Tasks.Task SaveAsync(System.IO.Stream output, System.Threading.CancellationToken cancellationToken = default)`
- `string Save()`
- `void Clear()`
- `void Erase(AwA.FluentUI.InkPoint a, AwA.FluentUI.InkPoint b)`
- `void Load(string json)`
- `void Undo()`
- `void UpdateDefaultDrawingAttributes(AwA.FluentUI.InkToolSettings settings = null)`

## `AwA.FluentUI.InkInputDeviceTypes`

Enum.

- `None = 0`
- `Touch = 1`
- `Pen = 2`
- `Mouse = 4`
- `All = 7`

## `AwA.FluentUI.InkPoint`

Struct.

- `InkPoint(float X, float Y, float Pressure = 0.5)`
- `float Pressure { get; init; }`
- `float X { get; init; }`
- `float Y { get; init; }`
- `bool Equals(AwA.FluentUI.InkPoint other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.InkPoint left, AwA.FluentUI.InkPoint right)`
- `static bool op_Inequality(AwA.FluentUI.InkPoint left, AwA.FluentUI.InkPoint right)`
- `string ToString()`
- `void Deconstruct(out float X, out float Y, out float Pressure)`

## `AwA.FluentUI.InkStroke`

Class.

- `InkStroke(AwA.FluentUI.InkToolbarTool Tool, string Color, float Width, System.Collections.Generic.IReadOnlyList<AwA.FluentUI.InkPoint> Points)`
- `AwA.FluentUI.InkToolbarTool Tool { get; init; }`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.InkPoint> Points { get; init; }`
- `float Width { get; init; }`
- `string Color { get; init; }`
- `AwA.FluentUI.InkStroke <Clone>$()`
- `bool Equals(AwA.FluentUI.InkStroke other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.InkStroke left, AwA.FluentUI.InkStroke right)`
- `static bool op_Inequality(AwA.FluentUI.InkStroke left, AwA.FluentUI.InkStroke right)`
- `string ToString()`
- `void Deconstruct(out AwA.FluentUI.InkToolbarTool Tool, out string Color, out float Width, out System.Collections.Generic.IReadOnlyList<AwA.FluentUI.InkPoint> Points)`

## `AwA.FluentUI.InkToolSettings`

Class.

- `InkToolSettings(AwA.FluentUI.InkToolbarTool Tool, string Color, float Width)`
- `AwA.FluentUI.InkToolbarTool Tool { get; init; }`
- `float Width { get; init; }`
- `string Color { get; init; }`
- `AwA.FluentUI.InkToolSettings <Clone>$()`
- `bool Equals(AwA.FluentUI.InkToolSettings other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.InkToolSettings left, AwA.FluentUI.InkToolSettings right)`
- `static bool op_Inequality(AwA.FluentUI.InkToolSettings left, AwA.FluentUI.InkToolSettings right)`
- `string ToString()`
- `void Deconstruct(out AwA.FluentUI.InkToolbarTool Tool, out string Color, out float Width)`

## `AwA.FluentUI.InkToolbar`

Class; base: `AwAUI.UI.Component`.

- `InkToolbar()`
- `AwA.FluentUI.InkCanvas TargetInkCanvas { get; set; }`
- `AwA.FluentUI.InkToolbarTool ActiveTool { get; set; }`
- `AwAUI.Controls.Primitives.Side ButtonFlyoutPlacement { get; set; }`
- `System.Action<AwA.FluentUI.InkToolbarTool> ActiveToolChanged { get; set; }`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.InkToolbarToolButton> Children { get; set; }`
- `bool InitialControls { get; set; }`
- `AwA.FluentUI.InkToolSettings GetSettings(AwA.FluentUI.InkToolbarTool tool)`
- `void Configure(AwA.FluentUI.InkToolSettings settings)`

## `AwA.FluentUI.InkToolbarBallpointPenButton`

Class; base: `AwA.FluentUI.InkToolbarToolButton`.

- `InkToolbarBallpointPenButton()`

## `AwA.FluentUI.InkToolbarEraserButton`

Class; base: `AwA.FluentUI.InkToolbarToolButton`.

- `InkToolbarEraserButton()`

## `AwA.FluentUI.InkToolbarFountainPenButton`

Class; base: `AwA.FluentUI.InkToolbarToolButton`.

- `InkToolbarFountainPenButton()`

## `AwA.FluentUI.InkToolbarHighlighterButton`

Class; base: `AwA.FluentUI.InkToolbarToolButton`.

- `InkToolbarHighlighterButton()`

## `AwA.FluentUI.InkToolbarPencilButton`

Class; base: `AwA.FluentUI.InkToolbarToolButton`.

- `InkToolbarPencilButton()`

## `AwA.FluentUI.InkToolbarTool`

Enum.

- `BallpointPen = 0`
- `FountainPen = 1`
- `Pencil = 2`
- `Highlighter = 3`
- `Eraser = 4`

## `AwA.FluentUI.InkToolbarToolButton`

Class; base: `AwAUI.UI.Component`.

- `InkToolbarToolButton()`
- `AwA.FluentUI.InkToolbar Owner { get; set; }`
- `AwA.FluentUI.InkToolbarTool ToolKind { get; set; }`
- `string AriaLabel { get; set; }`

## `AwA.FluentUI.InlineUIContainer`

Class; base: `AwAUI.Controls.Control`.

- `InlineUIContainer()`
- `AwAUI.UI.Node Child { get; set; }`

## `AwA.FluentUI.Italic`

Class; base: `AwA.FluentUI.Span`.

- `Italic()`
- `Italic(string text)`

## `AwA.FluentUI.ItemContainer`

Class; base: `AwAUI.Controls.Control`.

- `ItemContainer()`
- `ItemContainer(AwAUI.UI.Node child)`
- `AwAUI.UI.Node Child { get; set; }`
- `System.Action ItemInvoked { get; set; }`
- `System.Action<bool> IsSelectedChanged { get; set; }`
- `bool CanUserSelect { get; set; }`
- `bool DefaultSelected { get; set; }`
- `bool IsEnabled { get; set; }`
- `bool ShowSelectionCheckBox { get; set; }`
- `bool? IsSelected { get; set; }`

## `AwA.FluentUI.ItemsControl`

Class; base: `AwAUI.Controls.ItemsControl`.

- `ItemsControl()`
- `ItemsControl(System.Collections.IEnumerable items)`

## `AwA.FluentUI.ItemsPanelTemplate`

Class.

- `ItemsPanelTemplate(AwA.FluentUI.CollectionLayout panel)`
- `AwA.FluentUI.CollectionLayout Panel { get; }`
- `AwAUI.UI.Node Create(AwAUI.UI.NodeList nodes)`
- `static System.Func<AwAUI.UI.NodeList, AwAUI.UI.Node> op_Implicit(AwA.FluentUI.ItemsPanelTemplate template)`

## `AwA.FluentUI.ItemsRepeater`

Class; base: `AwAUI.Controls.Control`.

- `ItemsRepeater()`
- `AwA.FluentUI.CollectionLayout Layout { get; set; }`
- `AwA.FluentUI.DataTemplateSelector ItemTemplateSelector { get; set; }`
- `AwAUI.Controls.Primitives.Orientation Orientation { get; set; }`
- `AwAUI.UI.ScrollController ScrollController { get; set; }`
- `System.Collections.IList ItemsSource { get; set; }`
- `System.Func<object, AwAUI.UI.Node> ItemTemplate { get; set; }`
- `System.Func<object, object> ItemKey { get; set; }`
- `double ColumnSpacing { get; set; }`
- `double RowSpacing { get; set; }`
- `double? ItemHeight { get; set; }`
- `double? ItemWidth { get; set; }`
- `int Columns { get; set; }`
- `int Overscan { get; set; }`

## `AwA.FluentUI.ItemsRepeaterScrollHost`

Class; base: `AwAUI.Controls.Control`.

- `ItemsRepeaterScrollHost()`
- `AwA.FluentUI.ItemsRepeater Repeater { get; set; }`
- `AwAUI.UI.ScrollController Controller { get; set; }`
- `AwAUI.UI.ScrollController Viewport { get; }`
- `double VerticalAnchorRatio { get; set; }`
- `System.Threading.Tasks.Task BringIntoView(int index)`

## `AwA.FluentUI.ItemsStackPanel`

Class; base: `AwA.FluentUI.StackLayout`.

- `ItemsStackPanel()`

## `AwA.FluentUI.ItemsView`

Class; base: `AwA.FluentUI.ListView`.

- `ItemsView()`
- `ItemsView(System.Collections.IEnumerable items)`
- `System.Func<AwAUI.UI.NodeList, AwAUI.UI.Node> Layout { get; set; }`
- `int Columns { get; set; }`
- `int Spacing { get; set; }`

## `AwA.FluentUI.ItemsWrapGrid`

Class; base: `AwA.FluentUI.UniformGridLayout`.

- `ItemsWrapGrid()`
- `AwAUI.UI.Node Arrange(AwAUI.UI.NodeList items)`

## `AwA.FluentUI.LayoutAlignment`

Static class.

- `static T Align<T>(this T node, AwA.FluentUI.HorizontalAlignment horizontal = AwA.FluentUI.HorizontalAlignment.Stretch, AwA.FluentUI.VerticalAlignment vertical = AwA.FluentUI.VerticalAlignment.Stretch)`

## `AwA.FluentUI.LayoutControl`

Abstract class; base: `AwAUI.Controls.Control`.

- `double? BorderThickness { get; set; }`
- `double? CornerRadius { get; set; }`
- `double? Height { get; set; }`
- `double? Margin { get; set; }`
- `double? MaxHeight { get; set; }`
- `double? MaxWidth { get; set; }`
- `double? MinHeight { get; set; }`
- `double? MinWidth { get; set; }`
- `double? Padding { get; set; }`
- `double? Width { get; set; }`
- `string Background { get; set; }`
- `string BorderBrush { get; set; }`

## `AwA.FluentUI.LayoutPanel`

Class; base: `AwA.FluentUI.Panel`.

- `LayoutPanel(params AwAUI.UI.Node[] children)`
- `System.Func<AwAUI.UI.NodeList, AwAUI.UI.Node> Layout { get; set; }`

## `AwA.FluentUI.LineBreak`

Class; base: `AwA.FluentUI.Span`.

- `LineBreak()`

## `AwA.FluentUI.LineGeometry`

Class; base: `AwA.FluentUI.Geometry`.

- `LineGeometry(AwAUI.Point startPoint, AwAUI.Point endPoint)`
- `AwAUI.Point EndPoint { get; set; }`
- `AwAUI.Point StartPoint { get; set; }`

## `AwA.FluentUI.LineSeries`

Class; base: `AwA.FluentUI.ChartSeries`.

- `LineSeries()`

## `AwA.FluentUI.LinearAxis`

Class; base: `AwA.FluentUI.ChartAxis`.

- `LinearAxis()`

## `AwA.FluentUI.LinearGradientBrush`

Class; base: `AwA.FluentUI.FluentBrush`.

- `LinearGradientBrush()`
- `AwA.FluentUI.BrushMappingMode MappingMode { get; set; }`
- `AwAUI.Point EndPoint { get; set; }`
- `AwAUI.Point StartPoint { get; set; }`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.GradientStop> GradientStops { get; set; }`
- `string ToCss()`

## `AwA.FluentUI.LinedFlowLayout`

Class; base: `AwA.FluentUI.CollectionLayout`.

- `LinedFlowLayout()`
- `System.Func<int, double> AspectRatio { get; init; }`
- `double LineHeight { get; init; }`
- `double LineSpacing { get; init; }`
- `double MinItemSpacing { get; init; }`
- `AwAUI.UI.Node Arrange(AwAUI.UI.NodeList items)`

## `AwA.FluentUI.ListBox`

Class; base: `AwA.FluentUI.ListView`.

- `ListBox()`
- `ListBox(System.Collections.IEnumerable items)`

## `AwA.FluentUI.ListView`

Class; base: `AwAUI.Controls.Control`.

- `ListView()`
- `ListView(System.Collections.IEnumerable items)`
- `AwA.FluentUI.DataTemplateSelector ItemTemplateSelector { get; set; }`
- `AwA.FluentUI.GroupStyle GroupStyle { get; set; }`
- `AwA.FluentUI.ItemsPanelTemplate ItemsPanel { get; set; }`
- `AwA.FluentUI.ListViewSelectionMode SelectionMode { get; set; }`
- `AwAUI.UI.NodeList Children { get; set; }`
- `System.Action<AwAUI.Controls.Primitives.SelectionModelSelectionChangedEventArgs<object>> SelectionChanged { get; set; }`
- `System.Action<int, int> ItemsReordered { get; set; }`
- `System.Action<int> SelectedIndexChanged { get; set; }`
- `System.Action<object> ItemClick { get; set; }`
- `System.Collections.IEnumerable ItemsSource { get; set; }`
- `System.Func<object, AwAUI.UI.Node> ItemTemplate { get; set; }`
- `bool CanReorderItems { get; set; }`
- `bool IsEnabled { get; set; }`
- `bool IsItemClickEnabled { get; set; }`
- `bool IsVirtualized { get; set; }`
- `double? ItemHeight { get; set; }`
- `int DefaultSelectedIndex { get; set; }`
- `int Overscan { get; set; }`
- `int? SelectedIndex { get; set; }`

## `AwA.FluentUI.ListViewSelectionMode`

Enum.

- `None = 0`
- `Single = 1`
- `Multiple = 2`
- `Extended = 3`

## `AwA.FluentUI.MediaPlayerElement`

Class; base: `AwAUI.UI.Component`.

- `MediaPlayerElement()`
- `AwA.FluentUI.MediaTransportControls TransportControls { get; set; }`
- `AwAUI.Graphics.Bitmap PosterSource { get; set; }`
- `AwAUI.Media.MediaBackend Backend { get; set; }`
- `AwAUI.Media.MediaController Controller { get; set; }`
- `AwAUI.Media.MediaController MediaPlayer { get; }`
- `AwAUI.Media.MediaSource Source { get; set; }`
- `AwAUI.Media.VideoStretch Stretch { get; set; }`
- `System.Action MediaEnded { get; set; }`
- `System.Action<AwAUI.Media.MediaErrorEventArgs> MediaFailed { get; set; }`
- `System.Action<AwAUI.Media.MediaStateChangedEventArgs> PlaybackStateChanged { get; set; }`
- `System.Action<bool> IsFullWindowChanged { get; set; }`
- `bool AreTransportControlsEnabled { get; set; }`
- `bool AutoPlay { get; set; }`
- `bool IsFullWindow { get; set; }`
- `float Height { get; set; }`
- `void Open(AwAUI.Media.MediaSource source, bool play = true)`
- `void Pause()`
- `void Play()`
- `void Seek(System.TimeSpan position)`
- `void Stop()`

## `AwA.FluentUI.MediaTransportControls`

Class; base: `AwAUI.UI.Component`.

- `MediaTransportControls()`
- `AwAUI.Media.MediaController Controller { get; set; }`
- `System.Action FullWindowRequested { get; set; }`
- `System.Action NextTrackRequested { get; set; }`
- `System.Action PreviousTrackRequested { get; set; }`
- `bool IsCompact { get; set; }`
- `bool IsFastForwardButtonVisible { get; set; }`
- `bool IsFastForwardEnabled { get; set; }`
- `bool IsFastRewindButtonVisible { get; set; }`
- `bool IsFastRewindEnabled { get; set; }`
- `bool IsFullWindow { get; set; }`
- `bool IsFullWindowButtonVisible { get; set; }`
- `bool IsFullWindowEnabled { get; set; }`
- `bool IsNextTrackButtonVisible { get; set; }`
- `bool IsPlaybackRateButtonVisible { get; set; }`
- `bool IsPlaybackRateEnabled { get; set; }`
- `bool IsPreviousTrackButtonVisible { get; set; }`
- `bool IsRepeatButtonVisible { get; set; }`
- `bool IsRepeatEnabled { get; set; }`
- `bool IsSeekBarVisible { get; set; }`
- `bool IsSeekEnabled { get; set; }`
- `bool IsSkipBackwardButtonVisible { get; set; }`
- `bool IsSkipBackwardEnabled { get; set; }`
- `bool IsSkipForwardButtonVisible { get; set; }`
- `bool IsSkipForwardEnabled { get; set; }`
- `bool IsStopButtonVisible { get; set; }`
- `bool IsStopEnabled { get; set; }`
- `bool IsVolumeButtonVisible { get; set; }`
- `bool IsVolumeEnabled { get; set; }`
- `bool IsZoomButtonVisible { get; set; }`
- `bool IsZoomEnabled { get; set; }`
- `bool ShowAndHideAutomatically { get; set; }`

## `AwA.FluentUI.MenuBar`

Class; base: `AwAUI.UI.Component`.

- `MenuBar(params AwA.FluentUI.MenuBarItem[] items)`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.MenuBarItem> Items { get; set; }`
- `bool IsEnabled { get; set; }`

## `AwA.FluentUI.MenuBarItem`

Class.

- `MenuBarItem(string title = "", params AwA.FluentUI.MenuFlyoutItem[] items)`
- `System.Action<bool> IsOpenChanged { get; set; }`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.MenuFlyoutItem> Items { get; set; }`
- `bool IsEnabled { get; set; }`
- `string Title { get; set; }`

## `AwA.FluentUI.MenuFlyout`

Class; base: `AwAUI.UI.Component`.

- `MenuFlyout(string trigger = "\u83DC\u5355", params AwA.FluentUI.MenuFlyoutItem[] items)`
- `AwAUI.Controls.Primitives.Placement Placement { get; set; }`
- `System.Action Closed { get; set; }`
- `System.Action Opened { get; set; }`
- `System.Action<bool> IsOpenChanged { get; set; }`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.MenuFlyoutItem> Items { get; set; }`
- `bool IsEnabled { get; set; }`
- `bool IsOpen { get; set; }`
- `object Trigger { get; set; }`
- `string TriggerAriaLabel { get; set; }`
- `string TriggerClass { get; set; }`
- `void Hide()`
- `void Show()`

## `AwA.FluentUI.MenuFlyoutItem`

Class.

- `MenuFlyoutItem(string text = "", System.Action click = null, string icon = null)`
- `System.Action Click { get; set; }`
- `System.Windows.Input.ICommand Command { get; set; }`
- `bool CanInvoke { get; }`
- `bool IsEnabled { get; set; }`
- `bool PreventDismissOnPointer { get; set; }`
- `object CommandParameter { get; set; }`
- `object Tag { get; set; }`
- `string Icon { get; set; }`
- `string KeyboardAcceleratorTextOverride { get; set; }`
- `string Text { get; set; }`
- `bool Invoke(System.Collections.Generic.IEnumerable<AwA.FluentUI.MenuFlyoutItem> siblings = null)`

## `AwA.FluentUI.MenuFlyoutSeparator`

Class; base: `AwA.FluentUI.MenuFlyoutItem`.

- `MenuFlyoutSeparator()`

## `AwA.FluentUI.MenuFlyoutSubItem`

Class; base: `AwA.FluentUI.MenuFlyoutItem`.

- `MenuFlyoutSubItem(string text = "", params AwA.FluentUI.MenuFlyoutItem[] items)`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.MenuFlyoutItem> Items { get; set; }`

## `AwA.FluentUI.MicaBackdrop`

Class; base: `AwA.FluentUI.SystemBackdrop`.

- `MicaBackdrop(AwA.FluentUI.BackdropKind Kind = AwA.FluentUI.BackdropKind.Mica)`
- `AwA.FluentUI.MicaBackdrop <Clone>$()`
- `bool Equals(AwA.FluentUI.MicaBackdrop other)`
- `bool Equals(AwA.FluentUI.SystemBackdrop other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.MicaBackdrop left, AwA.FluentUI.MicaBackdrop right)`
- `static bool op_Inequality(AwA.FluentUI.MicaBackdrop left, AwA.FluentUI.MicaBackdrop right)`
- `string ToString()`
- `void Deconstruct(out AwA.FluentUI.BackdropKind Kind)`

## `AwA.FluentUI.Motion`

Static class.

- `const int EmphasisMs = 333`
- `const int FastMs = 83`
- `const int NormalMs = 167`
- `const int SlowMs = 250`
- `const string Accelerate = "cubic-bezier(1,0,1,1)"`
- `const string Decelerate = "cubic-bezier(0,0,0,1)"`
- `const string PointToPoint = "cubic-bezier(0.55,0.55,0,1)"`
- `const string Standard = "cubic-bezier(0.8,0,0.2,1)"`
- `static string Emphasis(string properties)`
- `static string Fast(string properties = "background-color,color")`
- `static string Inline(System.Func<string, string> transition)`
- `static string Normal(string properties)`
- `static string Slow(string properties)`

## `AwA.FluentUI.NavigationThemeTransition`

Class; base: `AwA.FluentUI.NavigationTransitionInfo`.

- `NavigationThemeTransition()`
- `AwA.FluentUI.NavigationTransitionInfo DefaultNavigationTransitionInfo { get; init; }`
- `static AwA.FluentUI.NavigationThemeTransition Default { get; }`
- `AwA.FluentUI.NavigationThemeTransition <Clone>$()`
- `bool Equals(AwA.FluentUI.NavigationThemeTransition other)`
- `bool Equals(AwA.FluentUI.NavigationTransitionInfo other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.NavigationThemeTransition left, AwA.FluentUI.NavigationThemeTransition right)`
- `static bool op_Inequality(AwA.FluentUI.NavigationThemeTransition left, AwA.FluentUI.NavigationThemeTransition right)`
- `string ToString()`

## `AwA.FluentUI.NavigationTransition`

Enum.

- `Entrance = 0`
- `DrillIn = 1`
- `SlideLeft = 2`
- `SlideRight = 3`
- `Suppress = 4`

## `AwA.FluentUI.NavigationTransitionExtensions`

Static class.

- `static bool Navigate(this AwA.FluentUI.Frame frame, AwAUI.UI.Node page, AwA.FluentUI.NavigationTransitionInfo transition)`
- `static bool Navigate(this AwA.FluentUI.Frame frame, AwAUI.UI.Node page, AwA.FluentUI.TransitionCollection transitions)`

## `AwA.FluentUI.NavigationTransitionInfo`

Abstract class.

- `AwA.FluentUI.NavigationTransitionInfo <Clone>$()`
- `bool Equals(AwA.FluentUI.NavigationTransitionInfo other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.NavigationTransitionInfo left, AwA.FluentUI.NavigationTransitionInfo right)`
- `static bool op_Inequality(AwA.FluentUI.NavigationTransitionInfo left, AwA.FluentUI.NavigationTransitionInfo right)`
- `string ToString()`

## `AwA.FluentUI.NavigationView`

Class; base: `AwAUI.UI.Component`.

- `NavigationView(params AwA.FluentUI.NavigationViewItem[] items)`
- `AwA.FluentUI.NavigationViewItem SelectedItem { get; set; }`
- `AwA.FluentUI.NavigationViewItem SettingsItem { get; }`
- `AwA.FluentUI.NavigationViewPaneDisplayMode PaneDisplayMode { get; set; }`
- `AwAUI.UI.Node AutoSuggestBox { get; set; }`
- `AwAUI.UI.Node Content { get; set; }`
- `AwAUI.UI.Node Header { get; set; }`
- `AwAUI.UI.Node PaneFooter { get; set; }`
- `AwAUI.UI.Node PaneHeader { get; set; }`
- `System.Action BackRequested { get; set; }`
- `System.Action<AwA.FluentUI.NavigationViewItem> ItemInvoked { get; set; }`
- `System.Action<AwA.FluentUI.NavigationViewItem> SelectionChanged { get; set; }`
- `System.Action<bool> IsPaneOpenChanged { get; set; }`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.NavigationViewItem> FooterMenuItems { get; set; }`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.NavigationViewItem> MenuItems { get; set; }`
- `bool IsBackButtonVisible { get; set; }`
- `bool IsBackEnabled { get; set; }`
- `bool IsPaneOpen { get; set; }`
- `bool IsPaneToggleButtonVisible { get; set; }`
- `bool IsSettingsVisible { get; set; }`
- `double CompactModeThresholdWidth { get; set; }`
- `double CompactPaneLength { get; set; }`
- `double ExpandedModeThresholdWidth { get; set; }`
- `double OpenPaneLength { get; set; }`
- `string PaneTitle { get; set; }`
- `string Style { get; set; }`
- `void Invoke(AwA.FluentUI.NavigationViewItem item)`

## `AwA.FluentUI.NavigationViewItem`

Class.

- `NavigationViewItem(string content = "", string icon = null, AwAUI.UI.Node page = null)`
- `AwAUI.UI.Node InfoBadge { get; set; }`
- `AwAUI.UI.Node Page { get; set; }`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.NavigationViewItem> MenuItems { get; set; }`
- `bool IsEnabled { get; set; }`
- `bool IsExpanded { get; set; }`
- `bool SelectsOnInvoked { get; set; }`
- `object Tag { get; set; }`
- `string Content { get; set; }`
- `string Icon { get; set; }`

## `AwA.FluentUI.NavigationViewItemHeader`

Class; base: `AwA.FluentUI.NavigationViewItem`.

- `NavigationViewItemHeader(string text)`

## `AwA.FluentUI.NavigationViewItemSeparator`

Class; base: `AwA.FluentUI.NavigationViewItem`.

- `NavigationViewItemSeparator()`

## `AwA.FluentUI.NavigationViewPaneDisplayMode`

Enum.

- `Auto = 0`
- `Left = 1`
- `LeftCompact = 2`
- `LeftMinimal = 3`
- `Top = 4`

## `AwA.FluentUI.NullWindowActions`

Class.

- `NullWindowActions()`
- `bool IsActive { get; }`
- `bool IsMaximized { get; }`
- `static AwA.FluentUI.NullWindowActions Instance { get; }`
- `bool BeginDragMove()`
- `bool BeginDragResize(AwAUI.Platform.WindowResizeEdge edge)`
- `bool Minimize()`
- `bool ToggleMaximize()`
- `void Close()`

## `AwA.FluentUI.NumberBox`

Class; base: `AwA.FluentUI.EditorField`.

- `NumberBox()`
- `AwA.FluentUI.NumberBoxSpinButtonPlacementMode SpinButtonPlacementMode { get; set; }`
- `AwA.FluentUI.NumberBoxValidationMode ValidationMode { get; set; }`
- `System.Action<double> ValueChanged { get; set; }`
- `System.Func<double, string> NumberFormatter { get; set; }`
- `System.Globalization.CultureInfo Culture { get; set; }`
- `bool AcceptsExpression { get; set; }`
- `bool IsWrapEnabled { get; set; }`
- `double LargeChange { get; set; }`
- `double Maximum { get; set; }`
- `double Minimum { get; set; }`
- `double SmallChange { get; set; }`
- `double? DefaultValue { get; set; }`
- `double? Value { get; set; }`
- `static bool TryEvaluate(string source, System.Globalization.CultureInfo culture, out double result)`

## `AwA.FluentUI.NumberBoxSpinButtonPlacementMode`

Enum.

- `Hidden = 0`
- `Compact = 1`
- `Inline = 2`

## `AwA.FluentUI.NumberBoxValidationMode`

Enum.

- `InvalidInputOverwritten = 0`
- `Disabled = 1`

## `AwA.FluentUI.Page`

Class; base: `AwA.FluentUI.ContentPresenter`.

- `Page(object content = null)`
- `System.Action Loaded { get; set; }`
- `System.Action Unloaded { get; set; }`
- `string Title { get; set; }`

## `AwA.FluentUI.PageSelector`

Abstract class; base: `AwAUI.Controls.Control`.

- `AwA.FluentUI.PagerButtonVisibility NextButtonVisibility { get; set; }`
- `AwA.FluentUI.PagerButtonVisibility PreviousButtonVisibility { get; set; }`
- `System.Action<int> SelectedIndexChanged { get; set; }`
- `bool IsEnabled { get; set; }`
- `int CurrentPageIndex { get; }`
- `int DefaultSelectedPageIndex { get; set; }`
- `int NumberOfPages { get; set; }`
- `int? SelectedPageIndex { get; set; }`
- `void SelectPage(int page)`

## `AwA.FluentUI.PagerButtonVisibility`

Enum.

- `Visible = 0`
- `Hidden = 1`
- `HiddenOnEdge = 2`
- `VisibleOnPointerOver = 3`

## `AwA.FluentUI.PagerControl`

Class; base: `AwA.FluentUI.PageSelector`.

- `PagerControl()`
- `AwA.FluentUI.PagerButtonVisibility FirstButtonVisibility { get; set; }`
- `AwA.FluentUI.PagerButtonVisibility LastButtonVisibility { get; set; }`
- `AwA.FluentUI.PagerControlDisplayMode DisplayMode { get; set; }`
- `bool ButtonPanelAlwaysShowFirstLastPageIndex { get; set; }`
- `string PrefixText { get; set; }`
- `string SuffixText { get; set; }`
- `static System.Collections.Generic.IReadOnlyList<int?> PanelItems(int count, int index, bool showEnds = true)`

## `AwA.FluentUI.PagerControlDisplayMode`

Enum.

- `Auto = 0`
- `ComboBox = 1`
- `NumberBox = 2`
- `ButtonPanel = 3`

## `AwA.FluentUI.Panel`

Abstract class; base: `AwA.FluentUI.LayoutControl`.

- `AwAUI.UI.NodeList Children { get; set; }`

## `AwA.FluentUI.Paragraph`

Class; base: `AwA.FluentUI.TextBlock`.

- `Paragraph()`
- `Paragraph(string text)`

## `AwA.FluentUI.ParallaxView`

Class; base: `AwAUI.Controls.Control`.

- `ParallaxView()`
- `AwAUI.UI.Node Child { get; set; }`
- `AwAUI.UI.ScrollController Source { get; set; }`
- `bool IsHorizontalShiftClamped { get; set; }`
- `bool IsVerticalShiftClamped { get; set; }`
- `double HorizontalShift { get; set; }`
- `double HorizontalSourceStartOffset { get; set; }`
- `double MaxHorizontalShiftRatio { get; set; }`
- `double MaxVerticalShiftRatio { get; set; }`
- `double VerticalShift { get; set; }`
- `double VerticalSourceStartOffset { get; set; }`
- `double? HorizontalSourceEndOffset { get; set; }`
- `double? VerticalSourceEndOffset { get; set; }`

## `AwA.FluentUI.PasswordBox`

Class; base: `AwA.FluentUI.EditorField`.

- `PasswordBox()`
- `AwA.FluentUI.PasswordRevealMode PasswordRevealMode { get; set; }`
- `System.Action Submitted { get; set; }`
- `System.Action<string> PasswordChanged { get; set; }`
- `int MaxLength { get; set; }`
- `string DefaultPassword { get; set; }`
- `string Password { get; set; }`

## `AwA.FluentUI.PasswordRevealMode`

Enum.

- `Peek = 0`
- `Hidden = 1`
- `Visible = 2`

## `AwA.FluentUI.PathGeometry`

Class; base: `AwA.FluentUI.Geometry`.

- `PathGeometry(string data)`
- `AwAUI.Graphics.FillRule FillRule { get; set; }`
- `string Data { get; set; }`

## `AwA.FluentUI.PathIcon`

Class; base: `AwA.FluentUI.IconElement`.

- `PathIcon(string data = "")`
- `string Data { get; set; }`
- `string ViewBox { get; set; }`

## `AwA.FluentUI.PathIconSource`

Class; base: `AwA.FluentUI.IconSource`.

- `PathIconSource(string Data)`
- `string Data { get; init; }`
- `AwA.FluentUI.IconElement Create()`
- `AwA.FluentUI.PathIconSource <Clone>$()`
- `bool Equals(AwA.FluentUI.IconSource other)`
- `bool Equals(AwA.FluentUI.PathIconSource other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.PathIconSource left, AwA.FluentUI.PathIconSource right)`
- `static bool op_Inequality(AwA.FluentUI.PathIconSource left, AwA.FluentUI.PathIconSource right)`
- `string ToString()`
- `void Deconstruct(out string Data)`

## `AwA.FluentUI.PersonPicture`

Class; base: `AwAUI.Controls.Control`.

- `PersonPicture(string displayName = "")`
- `AwAUI.UI.ImageSource ProfilePicture { get; set; }`
- `bool IsGroup { get; set; }`
- `float Size { get; set; }`
- `int BadgeNumber { get; set; }`
- `string BadgeGlyph { get; set; }`
- `string DisplayName { get; set; }`
- `string Initials { get; set; }`
- `static string GetInitials(string name)`

## `AwA.FluentUI.PickerColumn`

Class; base: `AwAUI.Controls.Control`.

- `PickerColumn()`
- `System.Action<int> MoveFocus { get; set; }`
- `System.Action<int> SelectionChanged { get; set; }`
- `System.Collections.Generic.IReadOnlyList<string> Items { get; set; }`
- `bool IsEnabled { get; set; }`
- `bool ShouldLoop { get; set; }`
- `int DefaultSelectedIndex { get; set; }`
- `int? SelectedIndex { get; set; }`
- `string AutomationName { get; set; }`
- `int GetSelectedIndex()`
- `void Step(int delta)`

## `AwA.FluentUI.PickerField`

Abstract class; base: `AwA.FluentUI.EditorField`.

- `System.Action<bool> IsOpenChanged { get; set; }`
- `System.Globalization.CultureInfo Culture { get; set; }`
- `bool? IsOpen { get; set; }`

## `AwA.FluentUI.PipsPager`

Class; base: `AwA.FluentUI.PageSelector`.

- `PipsPager()`
- `AwAUI.Controls.Primitives.Orientation Orientation { get; set; }`
- `bool WrapMode { get; set; }`
- `int MaxVisiblePips { get; set; }`

## `AwA.FluentUI.Pivot`

Class; base: `AwA.FluentUI.SelectorBar`.

- `Pivot(params AwA.FluentUI.PivotItem[] items)`
- `AwAUI.UI.Node LeftHeader { get; set; }`
- `AwAUI.UI.Node RightHeader { get; set; }`
- `AwAUI.UI.Node Title { get; set; }`
- `bool IsLocked { get; set; }`

## `AwA.FluentUI.PivotItem`

Class; base: `AwA.FluentUI.SelectorBarItem`.

- `PivotItem(string header = "", AwAUI.UI.Node content = null)`
- `System.Func<object, AwAUI.UI.Node> ContentTemplate { get; set; }`
- `string Header { get; set; }`

## `AwA.FluentUI.Polygon`

Class; base: `AwA.FluentUI.Shape`.

- `Polygon()`
- `AwAUI.Graphics.FillRule FillRule { get; set; }`
- `System.Collections.Generic.IReadOnlyList<AwAUI.Point> Points { get; set; }`
- `bool Normalized { get; set; }`

## `AwA.FluentUI.Popup`

Class; base: `AwAUI.Controls.ContentControl`.

- `Popup()`
- `AwAUI.Controls.Primitives.Placement Placement { get; set; }`
- `AwAUI.UI.Ref<AwAUI.UI.Element> Target { get; set; }`
- `System.Action Closed { get; set; }`
- `System.Action Opened { get; set; }`
- `System.Action Opening { get; set; }`
- `System.Action<System.ComponentModel.CancelEventArgs> Closing { get; set; }`
- `System.Action<bool> IsOpenChanged { get; set; }`
- `bool AllowFocusOnInteraction { get; set; }`
- `bool AreOpenCloseAnimationsEnabled { get; set; }`
- `bool DefaultIsOpen { get; set; }`
- `bool DismissOnEscape { get; set; }`
- `bool IsEnabled { get; set; }`
- `bool IsLightDismissEnabled { get; set; }`
- `bool ShouldConstrainToRootBounds { get; set; }`
- `bool? IsOpen { get; set; }`
- `float HorizontalOffset { get; set; }`
- `float SideOffset { get; set; }`
- `float VerticalOffset { get; set; }`
- `object Trigger { get; set; }`
- `void Hide()`
- `void Show()`
- `void ShowAt(AwAUI.UI.Ref<AwAUI.UI.Element> target)`

## `AwA.FluentUI.ProgressBar`

Class; base: `AwA.FluentUI.ProgressIndicator`.

- `ProgressBar()`
- `bool ShowError { get; set; }`
- `bool ShowPaused { get; set; }`
- `int CornerRadius { get; set; }`
- `int Height { get; set; }`

## `AwA.FluentUI.ProgressIndicator`

Abstract class; base: `AwAUI.Controls.Control`.

- `System.Action<double> ValueChanged { get; set; }`
- `bool IsEnabled { get; set; }`
- `bool IsIndeterminate { get; set; }`
- `bool IsTabStop { get; set; }`
- `double Maximum { get; set; }`
- `double Minimum { get; set; }`
- `double Value { get; set; }`
- `string Background { get; set; }`
- `string Foreground { get; set; }`

## `AwA.FluentUI.ProgressRing`

Class; base: `AwA.FluentUI.ProgressIndicator`.

- `ProgressRing()`
- `bool Animate { get; set; }`
- `bool IsActive { get; set; }`
- `double Diameter { get; set; }`

## `AwA.FluentUI.RadialGradientBrush`

Class; base: `AwAUI.Controls.ContentControl`.

- `RadialGradientBrush()`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.GradientStop> GradientStops { get; set; }`
- `float CenterX { get; set; }`
- `float CenterY { get; set; }`

## `AwA.FluentUI.RadioButton`

Class; base: `AwA.FluentUI.FluentInput`.

- `RadioButton()`
- `RadioButton(string content)`
- `AwAUI.UI.NodeList Children { get; set; }`
- `System.Action Checked { get; set; }`
- `System.Action Unchecked { get; set; }`
- `System.Action<bool> IsCheckedChanged { get; set; }`
- `bool DefaultIsChecked { get; set; }`
- `bool IsReadOnly { get; set; }`
- `bool? IsChecked { get; set; }`
- `string Content { get; set; }`
- `string GroupName { get; set; }`
- `string Name { get; set; }`
- `string Value { get; set; }`

## `AwA.FluentUI.RadioButtons`

Class; base: `AwA.FluentUI.FluentInput`.

- `RadioButtons()`
- `RadioButtons(params string[] items)`
- `System.Action<int> SelectedIndexChanged { get; set; }`
- `System.Action<string> SelectionChanged { get; set; }`
- `System.Collections.Generic.IReadOnlyList<string> ItemsSource { get; set; }`
- `System.Func<int, bool> IsItemEnabled { get; set; }`
- `System.Func<string, AwAUI.UI.Node> ItemTemplate { get; set; }`
- `int DefaultSelectedIndex { get; set; }`
- `int MaxColumns { get; set; }`
- `int? SelectedIndex { get; set; }`
- `string Header { get; set; }`

## `AwA.FluentUI.RadioMenuFlyoutItem`

Class; base: `AwA.FluentUI.ToggleMenuFlyoutItem`.

- `RadioMenuFlyoutItem(string text = "", string groupName = "", bool isChecked = false)`
- `string GroupName { get; set; }`

## `AwA.FluentUI.Rating`

Class; base: `AwA.FluentUI.FluentInput`.

- `Rating()`
- `System.Action<double> ValueChanged { get; set; }`
- `bool IsClearEnabled { get; set; }`
- `bool IsReadOnly { get; set; }`
- `double DefaultValue { get; set; }`
- `double PlaceholderValue { get; set; }`
- `double? Value { get; set; }`
- `int InitialSetValue { get; set; }`
- `int MaxRating { get; set; }`
- `string Caption { get; set; }`

## `AwA.FluentUI.Rectangle`

Class; base: `AwA.FluentUI.Shape`.

- `Rectangle()`
- `float RadiusX { get; set; }`
- `float RadiusY { get; set; }`

## `AwA.FluentUI.RectangleGeometry`

Class; base: `AwA.FluentUI.Geometry`.

- `RectangleGeometry(AwAUI.Rect rect, float radiusX = 0, float radiusY = 0)`
- `AwAUI.Rect Rect { get; set; }`
- `float RadiusX { get; set; }`
- `float RadiusY { get; set; }`

## `AwA.FluentUI.RefreshContainer`

Class; base: `AwAUI.Controls.Control`.

- `RefreshContainer()`
- `AwA.FluentUI.RefreshPullDirection PullDirection { get; set; }`
- `AwA.FluentUI.RefreshVisualizerState CurrentState { get; }`
- `AwAUI.UI.Node Content { get; set; }`
- `AwAUI.UI.ScrollController Source { get; set; }`
- `System.Action<AwA.FluentUI.RefreshVisualizerState> StateChanged { get; set; }`
- `System.Action<System.Exception> RefreshFailed { get; set; }`
- `System.Func<AwA.FluentUI.RefreshVisualizerState, double, AwAUI.UI.Node> Visualizer { get; set; }`
- `System.Func<System.Threading.CancellationToken, System.Threading.Tasks.Task> RefreshRequested { get; set; }`
- `bool IsEnabled { get; set; }`
- `double Threshold { get; set; }`
- `System.Threading.Tasks.Task RequestRefreshAsync()`

## `AwA.FluentUI.RefreshPullDirection`

Enum.

- `TopToBottom = 0`
- `BottomToTop = 1`
- `LeftToRight = 2`
- `RightToLeft = 3`

## `AwA.FluentUI.RefreshVisualizer`

Class; base: `AwAUI.Controls.Control`.

- `RefreshVisualizer()`
- `AwA.FluentUI.RefreshVisualizerState State { get; set; }`
- `AwAUI.UI.Node Content { get; set; }`
- `System.Action RefreshRequested { get; set; }`
- `double InteractionRatio { get; set; }`

## `AwA.FluentUI.RefreshVisualizerState`

Enum.

- `Idle = 0`
- `Peeking = 1`
- `Interacting = 2`
- `Pending = 3`
- `Refreshing = 4`

## `AwA.FluentUI.RelativePanel`

Class; base: `AwA.FluentUI.Panel`.

- `RelativePanel(params AwAUI.UI.Node[] children)`
- `static T SetAbove<T>(T child, AwAUI.UI.Node other)`
- `static T SetAlignBottomWith<T>(T child, AwAUI.UI.Node other)`
- `static T SetAlignBottomWithPanel<T>(T child, bool value = true)`
- `static T SetAlignHorizontalCenterWith<T>(T child, AwAUI.UI.Node other)`
- `static T SetAlignHorizontalCenterWithPanel<T>(T child, bool value = true)`
- `static T SetAlignLeftWith<T>(T child, AwAUI.UI.Node other)`
- `static T SetAlignLeftWithPanel<T>(T child, bool value = true)`
- `static T SetAlignRightWith<T>(T child, AwAUI.UI.Node other)`
- `static T SetAlignRightWithPanel<T>(T child, bool value = true)`
- `static T SetAlignTopWith<T>(T child, AwAUI.UI.Node other)`
- `static T SetAlignTopWithPanel<T>(T child, bool value = true)`
- `static T SetAlignVerticalCenterWith<T>(T child, AwAUI.UI.Node other)`
- `static T SetAlignVerticalCenterWithPanel<T>(T child, bool value = true)`
- `static T SetBelow<T>(T child, AwAUI.UI.Node other)`
- `static T SetLeftOf<T>(T child, AwAUI.UI.Node other)`
- `static T SetRightOf<T>(T child, AwAUI.UI.Node other)`

## `AwA.FluentUI.RepeatButton`

Class; base: `AwA.FluentUI.FluentButtonBase`.

- `RepeatButton()`
- `RepeatButton(string content, System.Action<AwAUI.UI.PointerEvent> onClick = null)`
- `bool IsAccent { get; set; }`
- `int Delay { get; set; }`
- `int Interval { get; set; }`

## `AwA.FluentUI.ResourceDictionary`

Class.

- `ResourceDictionary()`
- `ResourceDictionary(System.Collections.Generic.IEnumerable<System.Collections.Generic.KeyValuePair<string, string>> values)`
- `AwA.FluentUI.ResourceDictionary MergedWith { get; set; }`
- `int Count { get; }`
- `string Theme { get; set; }`
- `string this[string key] { get; set; }`
- `AwA.FluentUI.StaticResource Resource(string key)`
- `System.Collections.Generic.IEnumerator<System.Collections.Generic.KeyValuePair<string, string>> GetEnumerator()`
- `bool ContainsKey(string key)`
- `bool Remove(string key)`
- `bool TryGetValue(string key, out string value)`
- `string ToCss()`
- `void Add(string key, string value)`
- `void Clear()`

## `AwA.FluentUI.ResourceScope`

Class; base: `AwAUI.Controls.ContentControl`.

- `ResourceScope(AwA.FluentUI.ResourceDictionary resources)`
- `AwA.FluentUI.ResourceDictionary Resources { get; set; }`

## `AwA.FluentUI.RichEditBox`

Class; base: `AwA.FluentUI.EditorField`.

- `RichEditBox()`
- `AwAUI.UI.InputElement Editor { get; }`
- `System.Action<System.Collections.Generic.IReadOnlyList<AwA.FluentUI.RichTextRun>> DocumentChanged { get; set; }`
- `System.Action<string> TextChanged { get; set; }`
- `bool IsReadOnly { get; set; }`
- `bool ShowPreview { get; set; }`
- `bool ShowToolbar { get; set; }`
- `string DefaultText { get; set; }`
- `string Text { get; }`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.RichTextRun> GetRuns()`
- `void SetRuns(System.Collections.Generic.IEnumerable<AwA.FluentUI.RichTextRun> runs)`
- `void Toggle(AwA.FluentUI.RichTextFormat style)`

## `AwA.FluentUI.RichTextBlock`

Class; base: `AwAUI.Controls.Control`.

- `RichTextBlock()`
- `AwAUI.UI.NodeList Blocks { get; set; }`
- `bool HasOverflowContent { get; }`
- `bool? IsColorFontEnabled { get; set; }`
- `bool? IsTextScaleFactorEnabled { get; set; }`
- `bool? IsTextSelectionEnabled { get; set; }`
- `double? CharacterSpacing { get; set; }`
- `double? FontSize { get; set; }`
- `double? LineHeight { get; set; }`
- `int MaxBlocks { get; set; }`
- `int? MaxLines { get; set; }`
- `string FontFamily { get; set; }`
- `string FontStyle { get; set; }`
- `string FontWeight { get; set; }`
- `string HorizontalTextAlignment { get; set; }`
- `string SelectionHighlightColor { get; set; }`
- `string TextAlignment { get; set; }`
- `string TextDecorations { get; set; }`
- `string TextTrimming { get; set; }`
- `string TextWrapping { get; set; }`

## `AwA.FluentUI.RichTextBlockOverflow`

Class; base: `AwAUI.Controls.Control`.

- `RichTextBlockOverflow()`
- `AwA.FluentUI.RichTextBlock Source { get; set; }`
- `int MaxBlocks { get; set; }`
- `int? StartBlock { get; set; }`

## `AwA.FluentUI.RichTextFormat`

Enum.

- `Normal = 0`
- `Bold = 1`
- `Italic = 2`
- `Underline = 4`
- `Strikethrough = 8`
- `Highlight = 16`

## `AwA.FluentUI.RichTextRun`

Class.

- `RichTextRun(string Text, AwA.FluentUI.RichTextFormat Format)`
- `AwA.FluentUI.RichTextFormat Format { get; init; }`
- `string Text { get; init; }`
- `AwA.FluentUI.RichTextRun <Clone>$()`
- `bool Equals(AwA.FluentUI.RichTextRun other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.RichTextRun left, AwA.FluentUI.RichTextRun right)`
- `static bool op_Inequality(AwA.FluentUI.RichTextRun left, AwA.FluentUI.RichTextRun right)`
- `string ToString()`
- `void Deconstruct(out string Text, out AwA.FluentUI.RichTextFormat Format)`

## `AwA.FluentUI.RowDefinition`

Class; base: `AwAUI.UI.Component`.

- `RowDefinition()`
- `RowDefinition(AwA.FluentUI.GridLength height)`
- `AwA.FluentUI.GridLength Height { get; set; }`

## `AwA.FluentUI.Run`

Class; base: `AwA.FluentUI.Span`.

- `Run()`
- `Run(string text)`

## `AwA.FluentUI.Samples`

Class.

- `Samples(params object[] values)`
- `System.Collections.Generic.IReadOnlyList<object> ItemsSource { get; set; }`

## `AwA.FluentUI.ScrollAnnotation`

Class.

- `ScrollAnnotation(double Offset, string Label, string Detail = null)`
- `double Offset { get; init; }`
- `string Detail { get; init; }`
- `string Label { get; init; }`
- `AwA.FluentUI.ScrollAnnotation <Clone>$()`
- `bool Equals(AwA.FluentUI.ScrollAnnotation other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.ScrollAnnotation left, AwA.FluentUI.ScrollAnnotation right)`
- `static bool op_Inequality(AwA.FluentUI.ScrollAnnotation left, AwA.FluentUI.ScrollAnnotation right)`
- `string ToString()`
- `void Deconstruct(out double Offset, out string Label, out string Detail)`

## `AwA.FluentUI.ScrollBar`

Class; base: `AwAUI.Controls.Control`.

- `ScrollBar()`
- `AwAUI.Controls.Primitives.Orientation Orientation { get; set; }`
- `AwAUI.UI.ScrollController Source { get; set; }`
- `System.Action<double> Scroll { get; set; }`
- `System.Action<double> ValueChanged { get; set; }`
- `bool IsEnabled { get; set; }`
- `double CurrentValue { get; }`
- `double DefaultValue { get; set; }`
- `double LargeChange { get; set; }`
- `double Maximum { get; set; }`
- `double Minimum { get; set; }`
- `double SmallChange { get; set; }`
- `double ViewportSize { get; set; }`
- `double? Value { get; set; }`

## `AwA.FluentUI.ScrollBarVisibility`

Enum.

- `Auto = 0`
- `Visible = 1`
- `Hidden = 2`
- `Disabled = 3`

## `AwA.FluentUI.ScrollContentPresenter`

Class; base: `AwAUI.Controls.Control`.

- `ScrollContentPresenter()`
- `AwAUI.UI.Node Content { get; set; }`
- `AwAUI.UI.ScrollController Controller { get; set; }`
- `bool CanHorizontallyScroll { get; set; }`
- `bool CanVerticallyScroll { get; set; }`

## `AwA.FluentUI.ScrollView`

Class; base: `AwAUI.Controls.Control`.

- `ScrollView()`
- `ScrollView(AwAUI.UI.Node content)`
- `AwA.FluentUI.ScrollBarVisibility HorizontalScrollBarVisibility { get; set; }`
- `AwA.FluentUI.ScrollBarVisibility VerticalScrollBarVisibility { get; set; }`
- `AwAUI.UI.Node Content { get; set; }`
- `AwAUI.UI.ScrollController Controller { get; set; }`
- `AwAUI.UI.ScrollController Viewport { get; }`
- `System.Action ScrollCompleted { get; set; }`
- `System.Action<AwAUI.UI.ScrollEvent> ViewChanged { get; set; }`
- `System.Action<double> ZoomFactorChanged { get; set; }`
- `bool IsEnabled { get; set; }`
- `bool ZoomMode { get; set; }`
- `double CurrentZoomFactor { get; }`
- `double HorizontalOffset { get; }`
- `double MaxZoomFactor { get; set; }`
- `double MinZoomFactor { get; set; }`
- `double ScrollableHeight { get; }`
- `double ScrollableWidth { get; }`
- `double VerticalOffset { get; }`
- `double? ZoomFactor { get; set; }`
- `System.Threading.Tasks.Task BringIntoView(AwAUI.UI.Element child, AwAUI.UI.ScrollAlignment align = AwAUI.UI.ScrollAlignment.Nearest)`
- `System.Threading.Tasks.Task ScrollBy(double x, double y, bool animated = true)`
- `System.Threading.Tasks.Task ScrollTo(double x, double y, bool animated = true)`
- `void ZoomTo(double factor)`

## `AwA.FluentUI.ScrollViewer`

Class; base: `AwA.FluentUI.ScrollView`.

- `ScrollViewer()`
- `ScrollViewer(AwAUI.UI.Node content)`
- `System.Threading.Tasks.Task ChangeView(double? horizontalOffset, double? verticalOffset, double? zoomFactor, bool disableAnimation = false)`

## `AwA.FluentUI.SelectorBar`

Class; base: `AwAUI.UI.Component`.

- `SelectorBar(params AwA.FluentUI.SelectorBarItem[] items)`
- `AwA.FluentUI.SelectorBarItem SelectedItem { get; }`
- `System.Action<int> SelectionChanged { get; set; }`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.SelectorBarItem> Items { get; set; }`
- `int SelectedIndex { get; set; }`
- `void Select(int i)`

## `AwA.FluentUI.SelectorBarItem`

Class.

- `SelectorBarItem(string text = "", string icon = null)`
- `AwAUI.UI.Node Content { get; set; }`
- `bool IsEnabled { get; set; }`
- `string Icon { get; set; }`
- `string Text { get; set; }`

## `AwA.FluentUI.SemanticZoom`

Class; base: `AwAUI.Controls.Control`.

- `SemanticZoom()`
- `AwAUI.UI.Node ZoomedInView { get; set; }`
- `AwAUI.UI.Node ZoomedOutView { get; set; }`
- `System.Action<bool> IsZoomedOutChanged { get; set; }`
- `System.Action<bool> ViewChangeStarted { get; set; }`
- `bool CanChangeViews { get; set; }`
- `bool DefaultZoomedOut { get; set; }`
- `bool IsEnabled { get; set; }`
- `bool IsZoomOutButtonEnabled { get; set; }`
- `bool IsZoomedInViewActive { get; }`
- `bool? IsZoomedOut { get; set; }`
- `void ChangeView(bool zoomOut)`

## `AwA.FluentUI.Setter`

Class.

- `Setter(string Property, string Value)`
- `string Property { get; init; }`
- `string Value { get; init; }`
- `AwA.FluentUI.Setter <Clone>$()`
- `bool Equals(AwA.FluentUI.Setter other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.Setter left, AwA.FluentUI.Setter right)`
- `static bool op_Inequality(AwA.FluentUI.Setter left, AwA.FluentUI.Setter right)`
- `string ToString()`
- `void Deconstruct(out string Property, out string Value)`

## `AwA.FluentUI.SettingsCard`

Class; base: `AwAUI.Controls.ContentControl`.

- `SettingsCard()`
- `AwA.FluentUI.SettingsCardContentAlignment ContentAlignment { get; set; }`
- `System.Action<AwAUI.UI.PointerEvent> Click { get; set; }`
- `bool IsActionIconVisible { get; set; }`
- `bool IsClickEnabled { get; set; }`
- `bool IsEnabled { get; set; }`
- `object ActionIcon { get; set; }`
- `object Header { get; set; }`
- `object HeaderIcon { get; set; }`
- `string ActionIconToolTip { get; set; }`
- `string Description { get; set; }`

## `AwA.FluentUI.SettingsCardContentAlignment`

Enum.

- `Right = 0`
- `Left = 1`
- `Vertical = 2`

## `AwA.FluentUI.Shape`

Abstract class; base: `AwA.FluentUI.LayoutControl`.

- `AwAUI.Color Fill { get; set; }`
- `AwAUI.Color Stroke { get; set; }`
- `float StrokeThickness { get; set; }`

## `AwA.FluentUI.Shapes.Line`

Class; base: `AwA.FluentUI.Shape`.

- `Line()`
- `AwAUI.Point EndPoint { get; set; }`
- `AwAUI.Point StartPoint { get; set; }`

## `AwA.FluentUI.Shapes.Path`

Class; base: `AwA.FluentUI.Shape`.

- `Path(string data = "")`
- `AwAUI.Graphics.FillRule FillRule { get; set; }`
- `string Data { get; set; }`

## `AwA.FluentUI.Shapes.Polyline`

Class; base: `AwA.FluentUI.Shape`.

- `Polyline()`
- `System.Collections.Generic.IReadOnlyList<AwAUI.Point> Points { get; set; }`

## `AwA.FluentUI.SlideNavigationTransitionEffect`

Enum.

- `FromLeft = 0`
- `FromRight = 1`
- `FromBottom = 2`

## `AwA.FluentUI.SlideNavigationTransitionInfo`

Class; base: `AwA.FluentUI.NavigationTransitionInfo`.

- `SlideNavigationTransitionInfo()`
- `AwA.FluentUI.SlideNavigationTransitionEffect Effect { get; init; }`
- `AwA.FluentUI.SlideNavigationTransitionInfo <Clone>$()`
- `bool Equals(AwA.FluentUI.NavigationTransitionInfo other)`
- `bool Equals(AwA.FluentUI.SlideNavigationTransitionInfo other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.SlideNavigationTransitionInfo left, AwA.FluentUI.SlideNavigationTransitionInfo right)`
- `static bool op_Inequality(AwA.FluentUI.SlideNavigationTransitionInfo left, AwA.FluentUI.SlideNavigationTransitionInfo right)`
- `string ToString()`

## `AwA.FluentUI.Slider`

Class; base: `AwA.FluentUI.FluentInput`.

- `Slider()`
- `AwA.FluentUI.SliderSnapsTo SnapsTo { get; set; }`
- `AwA.FluentUI.TickPlacement TickPlacement { get; set; }`
- `AwAUI.Controls.Primitives.Orientation Orientation { get; set; }`
- `System.Action<double> ValueChanged { get; set; }`
- `System.Action<double> ValueCommitted { get; set; }`
- `System.Func<double, string> ThumbToolTipValueConverter { get; set; }`
- `bool IsDirectionReversed { get; set; }`
- `bool IsReadOnly { get; set; }`
- `bool IsThumbToolTipEnabled { get; set; }`
- `double LargeChange { get; set; }`
- `double Maximum { get; set; }`
- `double Minimum { get; set; }`
- `double SmallChange { get; set; }`
- `double StepFrequency { get; set; }`
- `double TickFrequency { get; set; }`
- `double? DefaultValue { get; set; }`
- `double? Value { get; set; }`
- `string Header { get; set; }`

## `AwA.FluentUI.SliderSnapsTo`

Enum.

- `StepValues = 0`
- `Ticks = 1`

## `AwA.FluentUI.SolidColorBrush`

Class; base: `AwA.FluentUI.FluentBrush`.

- `SolidColorBrush(string color = "var(--aw-accent)")`
- `string Color { get; set; }`
- `static AwA.FluentUI.SolidColorBrush FromResource(string resourceKey)`
- `string ToCss()`

## `AwA.FluentUI.Span`

Class; base: `AwAUI.Controls.Control`.

- `Span()`
- `Span(string text)`
- `AwAUI.UI.NodeList Inlines { get; set; }`
- `string Text { get; set; }`

## `AwA.FluentUI.SplitButton`

Class; base: `AwA.FluentUI.FluentButtonBase`.

- `SplitButton()`
- `SplitButton(string content, System.Action<AwAUI.UI.PointerEvent> onClick = null)`
- `AwAUI.UI.NodeList Items { get; set; }`
- `System.Action<bool> IsOpenChanged { get; set; }`
- `bool DefaultIsOpen { get; set; }`
- `bool? IsOpen { get; set; }`
- `string DropDownAriaLabel { get; set; }`
- `string MenuAriaLabel { get; set; }`
- `string PrimaryAriaLabel { get; set; }`

## `AwA.FluentUI.SplitMenuFlyoutItem`

Class; base: `AwA.FluentUI.MenuFlyoutItem`.

- `SplitMenuFlyoutItem(string text = "", System.Action click = null, params AwA.FluentUI.MenuFlyoutItem[] items)`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.MenuFlyoutItem> Items { get; set; }`
- `string MoreText { get; set; }`

## `AwA.FluentUI.SplitView`

Class; base: `AwAUI.UI.Component`.

- `SplitView()`
- `AwA.FluentUI.SplitViewDisplayMode DisplayMode { get; set; }`
- `AwA.FluentUI.SplitViewPanePlacement PanePlacement { get; set; }`
- `AwAUI.UI.Node CompactPane { get; set; }`
- `AwAUI.UI.Node Content { get; set; }`
- `AwAUI.UI.Node Pane { get; set; }`
- `AwAUI.UI.Node Trigger { get; set; }`
- `System.Action<bool> IsPaneOpenChanged { get; set; }`
- `bool IsLightDismissEnabled { get; set; }`
- `bool IsPaneOpen { get; set; }`
- `double CompactPaneLength { get; set; }`
- `double OpenPaneLength { get; set; }`
- `string PaneBackground { get; set; }`
- `string Style { get; set; }`
- `void TogglePane()`

## `AwA.FluentUI.SplitViewDisplayMode`

Enum.

- `Inline = 0`
- `Overlay = 1`
- `CompactInline = 2`
- `CompactOverlay = 3`

## `AwA.FluentUI.SplitViewPanePlacement`

Enum.

- `Left = 0`
- `Right = 1`

## `AwA.FluentUI.StackLayout`

Class; base: `AwA.FluentUI.CollectionLayout`.

- `StackLayout()`
- `AwAUI.Controls.Primitives.Orientation Orientation { get; init; }`
- `double Spacing { get; init; }`
- `AwAUI.UI.Node Arrange(AwAUI.UI.NodeList items)`

## `AwA.FluentUI.StackPanel`

Class; base: `AwA.FluentUI.Panel`.

- `StackPanel(params AwAUI.UI.Node[] children)`
- `AwAUI.Controls.Primitives.Orientation Orientation { get; set; }`
- `double Spacing { get; set; }`

## `AwA.FluentUI.StaticResource`

Class.

- `StaticResource(string Key)`
- `string Css { get; }`
- `string Key { get; init; }`
- `AwA.FluentUI.StaticResource <Clone>$()`
- `bool Equals(AwA.FluentUI.StaticResource other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.StaticResource left, AwA.FluentUI.StaticResource right)`
- `static bool op_Inequality(AwA.FluentUI.StaticResource left, AwA.FluentUI.StaticResource right)`
- `static string op_Implicit(AwA.FluentUI.StaticResource resource)`
- `string ToString()`
- `void Deconstruct(out string Key)`

## `AwA.FluentUI.Stretch`

Enum.

- `None = 0`
- `Fill = 1`
- `Uniform = 2`
- `UniformToFill = 3`

## `AwA.FluentUI.Style`

Class.

- `Style(params AwA.FluentUI.Setter[] setters)`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.Setter> Setters { get; init; }`
- `string BasedOn { get; init; }`
- `string ToCss()`
- `void ApplyTo(AwAUI.Controls.Control control)`

## `AwA.FluentUI.SuppressNavigationTransitionInfo`

Class; base: `AwA.FluentUI.NavigationTransitionInfo`.

- `SuppressNavigationTransitionInfo()`
- `AwA.FluentUI.SuppressNavigationTransitionInfo <Clone>$()`
- `bool Equals(AwA.FluentUI.NavigationTransitionInfo other)`
- `bool Equals(AwA.FluentUI.SuppressNavigationTransitionInfo other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.SuppressNavigationTransitionInfo left, AwA.FluentUI.SuppressNavigationTransitionInfo right)`
- `static bool op_Inequality(AwA.FluentUI.SuppressNavigationTransitionInfo left, AwA.FluentUI.SuppressNavigationTransitionInfo right)`
- `string ToString()`

## `AwA.FluentUI.SvgImageSource`

Class.

- `SvgImageSource(string UriSource)`
- `double? RasterizePixelHeight { get; init; }`
- `double? RasterizePixelWidth { get; init; }`
- `string UriSource { get; init; }`
- `AwA.FluentUI.SvgImageSource <Clone>$()`
- `bool Equals(AwA.FluentUI.SvgImageSource other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static AwAUI.UI.ImageSource op_Implicit(AwA.FluentUI.SvgImageSource value)`
- `static bool op_Equality(AwA.FluentUI.SvgImageSource left, AwA.FluentUI.SvgImageSource right)`
- `static bool op_Inequality(AwA.FluentUI.SvgImageSource left, AwA.FluentUI.SvgImageSource right)`
- `string ToString()`
- `void Deconstruct(out string UriSource)`

## `AwA.FluentUI.SwipeControl`

Class; base: `AwAUI.Controls.Control`.

- `SwipeControl()`
- `AwA.FluentUI.SwipeMode Mode { get; set; }`
- `AwA.FluentUI.SwipeSide OpenSide { get; }`
- `AwAUI.UI.Node Content { get; set; }`
- `System.Action<AwA.FluentUI.SwipeSide> OpenSideChanged { get; set; }`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.SwipeItem> BottomItems { get; set; }`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.SwipeItem> LeftItems { get; set; }`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.SwipeItem> RightItems { get; set; }`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.SwipeItem> TopItems { get; set; }`
- `bool IsEnabled { get; set; }`
- `double ActionSize { get; set; }`
- `string Background { get; set; }`
- `void Close()`
- `void Open(AwA.FluentUI.SwipeSide side)`

## `AwA.FluentUI.SwipeItem`

Class.

- `SwipeItem(string Text, System.Action Invoked, string Background = null, string Foreground = null, bool RemainOpen = false)`
- `AwA.FluentUI.IconSource IconSource { get; init; }`
- `System.Action Invoked { get; init; }`
- `bool RemainOpen { get; init; }`
- `string Background { get; init; }`
- `string Foreground { get; init; }`
- `string Text { get; init; }`
- `AwA.FluentUI.SwipeItem <Clone>$()`
- `bool Equals(AwA.FluentUI.SwipeItem other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.SwipeItem left, AwA.FluentUI.SwipeItem right)`
- `static bool op_Inequality(AwA.FluentUI.SwipeItem left, AwA.FluentUI.SwipeItem right)`
- `string ToString()`
- `void Deconstruct(out string Text, out System.Action Invoked, out string Background, out string Foreground, out bool RemainOpen)`

## `AwA.FluentUI.SwipeItems`

Class.

- `SwipeItems()`
- `SwipeItems(AwA.FluentUI.SwipeMode mode, params AwA.FluentUI.SwipeItem[] entries)`
- `AwA.FluentUI.SwipeMode Mode { get; set; }`
- `int Size { get; }`
- `AwA.FluentUI.SwipeItem GetAt(int index)`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.SwipeItem> GetView()`
- `void Append(AwA.FluentUI.SwipeItem value)`
- `void InsertAt(int index, AwA.FluentUI.SwipeItem value)`
- `void RemoveAtEnd()`
- `void ReplaceAll(System.Collections.Generic.IEnumerable<AwA.FluentUI.SwipeItem> items)`
- `void SetAt(int index, AwA.FluentUI.SwipeItem value)`

## `AwA.FluentUI.SwipeMode`

Enum.

- `Reveal = 0`
- `Execute = 1`

## `AwA.FluentUI.SwipeSide`

Enum.

- `None = 0`
- `Left = 1`
- `Right = 2`
- `Top = 3`
- `Bottom = 4`

## `AwA.FluentUI.SwitchPresenter`

Class; base: `AwA.FluentUI.LayoutControl`.

- `SwitchPresenter(params AwA.FluentUI.Case[] cases)`
- `AwA.FluentUI.Case CurrentCase { get; }`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.Case> SwitchCases { get; set; }`
- `System.Func<object, object, bool> Compare { get; set; }`
- `object Value { get; set; }`

## `AwA.FluentUI.Symbol`

Enum.

- `Placeholder = 57738`
- `StopSlideShow = 58912`
- `GlobalNavigationButton = 59136`
- `Map = 59143`
- `Edit = 59151`
- `Add = 59152`
- `Cancel = 59153`
- `More = 59154`
- `Setting = 59155`
- `Video = 59156`
- `Mail = 59157`
- `People = 59158`
- `Phone = 59159`
- `Pin = 59160`
- `Shop = 59161`
- `Stop = 59162`
- `Link = 59163`
- `Filter = 59164`
- `AllApps = 59165`
- `Zoom = 59166`
- `ZoomOut = 59167`
- `Microphone = 59168`
- `Find = 59169`
- `Camera = 59170`
- `Attach = 59171`
- `Send = 59172`
- `Page = 59177`
- `Forward = 59178`
- `Back = 59179`
- `Refresh = 59180`
- `Share = 59181`
- `ReportHacked = 59184`
- `OutlineStar = 59188`
- `Favorite = 59188`
- `SolidStar = 59189`
- `Remove = 59192`
- `BackToWindow = 59199`
- `FullScreen = 59200`
- `Print = 59209`
- `Up = 59210`
- `Delete = 59213`
- `Save = 59214`
- `Mute = 59215`
- `Keyboard = 59237`
- `Volume = 59239`
- `Play = 59240`
- `Pause = 59241`
- `Emoji2 = 59246`
- `Globe = 59252`
- `HangUp = 59256`
- `ContactInfo = 59257`
- `UnPin = 59258`
- `Contact = 59259`
- `Memo = 59260`
- `Paste = 59263`
- `PhoneBook = 59264`
- `SlideShow = 59270`
- `Calendar = 59271`
- `Trim = 59274`
- `NewWindow = 59275`
- `SaveLocal = 59276`
- `Redo = 59302`
- `Undo = 59303`
- `Crop = 59304`
- `OpenWith = 59308`
- `Rotate = 59309`
- `SetLockScreen = 59317`
- `MapPin = 59319`
- `Flag = 59329`
- `Page2 = 59331`
- `BrowsePhotos = 59333`
- `TouchPointer = 59337`
- `Highlight = 59366`
- `OtherUser = 59374`
- `Admin = 59375`
- `ClosedCaption = 59376`
- `Home = 59407`
- `Clock = 59427`
- `View = 59536`
- `Previous = 59538`
- `Next = 59539`
- `Clear = 59540`
- `Sync = 59541`
- `Download = 59542`
- `Help = 59543`
- `Upload = 59544`
- `Emoji = 59545`
- `TwoPage = 59546`
- `LeaveChat = 59547`
- `MailForward = 59548`
- `RotateCamera = 59550`
- `ClosePane = 59551`
- `OpenPane = 59552`
- `PreviewLink = 59553`
- `AttachCamera = 59554`
- `ZoomIn = 59555`
- `Bookmarks = 59556`
- `Document = 59557`
- `ProtectedDocument = 59558`
- `MailFilled = 59560`
- `ViewAll = 59561`
- `VideoChat = 59562`
- `Switch = 59563`
- `Rename = 59564`
- `Go = 59565`
- `Remote = 59567`
- `Shuffle = 59569`
- `SelectAll = 59571`
- `Orientation = 59572`
- `Import = 59573`
- `ImportAll = 59574`
- `Folder = 59575`
- `WebCam = 59576`
- `Pictures = 59577`
- `Caption = 59578`
- `ShowResults = 59580`
- `Message = 59581`
- `CalendarDay = 59583`
- `CalendarWeek = 59584`
- `Character = 59585`
- `MailReplyAll = 59586`
- `Read = 59587`
- `ShowBcc = 59588`
- `HideBcc = 59589`
- `Cut = 59590`
- `Copy = 59592`
- `Important = 59593`
- `MailReply = 59594`
- `Sort = 59595`
- `DisconnectDrive = 59597`
- `MapDrive = 59598`
- `ContactPresence = 59599`
- `Priority = 59600`
- `GoToToday = 59601`
- `Font = 59602`
- `FontColor = 59603`
- `Contact2 = 59604`
- `Audio = 59606`
- `Permissions = 59607`
- `DisableUpdates = 59608`
- `UnFavorite = 59609`
- `OpenLocal = 59610`
- `Italic = 59611`
- `Underline = 59612`
- `Bold = 59613`
- `MoveToFolder = 59614`
- `LikeDislike = 59615`
- `Dislike = 59616`
- `Like = 59617`
- `AlignRight = 59618`
- `AlignCenter = 59619`
- `AlignLeft = 59620`
- `OpenFile = 59621`
- `ClearSelection = 59622`
- `FontDecrease = 59623`
- `FontIncrease = 59624`
- `FontSize = 59625`
- `CellPhone = 59626`
- `ReShare = 59627`
- `Tag = 59628`
- `RepeatOne = 59629`
- `RepeatAll = 59630`
- `Calculator = 59631`
- `Directions = 59632`
- `Library = 59633`
- `PostUpdate = 59635`
- `NewFolder = 59636`
- `CalendarReply = 59637`
- `UnSyncFolder = 59638`
- `SyncFolder = 59639`
- `BlockContact = 59640`
- `SwitchApps = 59641`
- `AddFriend = 59642`
- `Accept = 59643`
- `GoToStart = 59644`
- `Bullets = 59645`
- `Scan = 59646`
- `Preview = 59647`
- `ZeroBars = 59652`
- `OneBar = 59653`
- `TwoBars = 59654`
- `ThreeBars = 59655`
- `FourBars = 59656`
- `World = 59657`
- `Comment = 59658`
- `MusicInfo = 59659`
- `DockLeft = 59660`
- `DockRight = 59661`
- `DockBottom = 59662`
- `Repair = 59663`
- `Account = 59664`
- `Manage = 59666`
- `Street = 59667`
- `SetTile = 59771`
- `XboxOneConsole = 59792`
- `List = 59959`
- `Target = 62960`

## `AwA.FluentUI.SymbolIcon`

Class; base: `AwA.FluentUI.IconElement`.

- `SymbolIcon(AwA.FluentUI.Symbol symbol = AwA.FluentUI.Symbol.Accept)`
- `AwA.FluentUI.Symbol Symbol { get; set; }`

## `AwA.FluentUI.SymbolIconSource`

Class; base: `AwA.FluentUI.IconSource`.

- `SymbolIconSource(AwA.FluentUI.Symbol Symbol)`
- `AwA.FluentUI.Symbol Symbol { get; init; }`
- `AwA.FluentUI.IconElement Create()`
- `AwA.FluentUI.SymbolIconSource <Clone>$()`
- `bool Equals(AwA.FluentUI.IconSource other)`
- `bool Equals(AwA.FluentUI.SymbolIconSource other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.SymbolIconSource left, AwA.FluentUI.SymbolIconSource right)`
- `static bool op_Inequality(AwA.FluentUI.SymbolIconSource left, AwA.FluentUI.SymbolIconSource right)`
- `string ToString()`
- `void Deconstruct(out AwA.FluentUI.Symbol Symbol)`

## `AwA.FluentUI.SystemAppearance`

Class.

- `SystemAppearance(bool IsDark, bool IsHighContrast, string AccentColor)`
- `bool IsDark { get; init; }`
- `bool IsHighContrast { get; init; }`
- `static AwA.FluentUI.SystemAppearance Light { get; }`
- `string AccentColor { get; init; }`
- `string AccentDark1 { get; init; }`
- `string AccentDark2 { get; init; }`
- `string AccentLight2 { get; init; }`
- `string AccentLight3 { get; init; }`
- `AwA.FluentUI.SystemAppearance <Clone>$()`
- `bool Equals(AwA.FluentUI.SystemAppearance other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static AwA.FluentUI.SystemAppearance Current()`
- `static bool op_Equality(AwA.FluentUI.SystemAppearance left, AwA.FluentUI.SystemAppearance right)`
- `static bool op_Inequality(AwA.FluentUI.SystemAppearance left, AwA.FluentUI.SystemAppearance right)`
- `string ControlAccent(bool darkTheme)`
- `string ToString()`
- `void Deconstruct(out bool IsDark, out bool IsHighContrast, out string AccentColor)`

## `AwA.FluentUI.SystemBackdrop`

Abstract class.

- `AwA.FluentUI.BackdropKind Kind { get; init; }`
- `double TintOpacity { get; init; }`
- `string TintColor { get; init; }`
- `AwA.FluentUI.SystemBackdrop <Clone>$()`
- `bool Equals(AwA.FluentUI.SystemBackdrop other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.SystemBackdrop left, AwA.FluentUI.SystemBackdrop right)`
- `static bool op_Inequality(AwA.FluentUI.SystemBackdrop left, AwA.FluentUI.SystemBackdrop right)`
- `string ToCss()`
- `string ToString()`
- `void Deconstruct(out AwA.FluentUI.BackdropKind Kind, out string TintColor, out double TintOpacity)`

## `AwA.FluentUI.SystemBackdropElement`

Class; base: `AwAUI.Controls.ContentControl`.

- `SystemBackdropElement()`
- `AwA.FluentUI.BackdropKind Kind { get; set; }`
- `AwA.FluentUI.SystemBackdrop SystemBackdrop { get; set; }`

## `AwA.FluentUI.SystemBackdropExtensions`

Static class.

- `static AwA.FluentUI.SystemBackdropElement ToElement(this AwA.FluentUI.SystemBackdrop backdrop, AwAUI.UI.Node content = null, string style = null)`

## `AwA.FluentUI.TabView`

Class; base: `AwAUI.UI.Component`.

- `TabView(params AwA.FluentUI.TabViewItem[] items)`
- `AwA.FluentUI.TabViewCloseButtonOverlayMode CloseButtonOverlayMode { get; set; }`
- `AwA.FluentUI.TabViewItem SelectedItem { get; }`
- `AwA.FluentUI.TabViewWidthMode TabWidthMode { get; set; }`
- `AwAUI.UI.Node TabStripFooter { get; set; }`
- `AwAUI.UI.Node TabStripHeader { get; set; }`
- `System.Action AddTabButtonClick { get; set; }`
- `System.Action<AwA.FluentUI.TabViewItem> TabDroppedOutside { get; set; }`
- `System.Action<int, int> TabReordered { get; set; }`
- `System.Action<int> SelectionChanged { get; set; }`
- `System.Collections.Generic.IList<AwA.FluentUI.TabViewItem> TabItems { get; set; }`
- `System.Func<AwA.FluentUI.TabViewItem, bool> TabCloseRequested { get; set; }`
- `bool CanDragTabs { get; set; }`
- `bool CanReorderTabs { get; set; }`
- `bool IsAddTabButtonVisible { get; set; }`
- `int SelectedIndex { get; set; }`
- `bool CloseTab(int index)`
- `void AddTab(AwA.FluentUI.TabViewItem tab)`
- `void MoveTab(int from, int to)`

## `AwA.FluentUI.TabViewCloseButtonOverlayMode`

Enum.

- `Auto = 0`
- `OnPointerOver = 1`
- `Always = 2`

## `AwA.FluentUI.TabViewItem`

Class.

- `TabViewItem(string header = "", AwAUI.UI.Node content = null, string icon = null)`
- `AwAUI.UI.Node Content { get; set; }`
- `System.Action CloseRequested { get; set; }`
- `bool IsClosable { get; set; }`
- `bool IsEnabled { get; set; }`
- `object Tag { get; set; }`
- `string Header { get; set; }`
- `string IconSource { get; set; }`

## `AwA.FluentUI.TabViewWidthMode`

Enum.

- `Equal = 0`
- `SizeToContent = 1`
- `Compact = 2`

## `AwA.FluentUI.TableView`

Class; base: `AwAUI.Controls.Control`.

- `TableView()`
- `AwAUI.Controls.DataGrid.DataGridGridLines GridLines { get; set; }`
- `AwAUI.Controls.DataGrid.DataGridHeadersVisibility HeadersVisibility { get; set; }`
- `AwAUI.Controls.DataGrid.SelectionMode SelectionMode { get; set; }`
- `System.Action<AwAUI.Controls.DataGrid.DataGridSelectionChangedEventArgs> SelectionChanged { get; set; }`
- `System.Action<int> SelectedIndexChanged { get; set; }`
- `System.Collections.Generic.IList<AwAUI.Controls.DataGrid.DataGridColumn> Columns { get; set; }`
- `System.Collections.IEnumerable ItemsSource { get; set; }`
- `System.Func<object, object> RowKey { get; set; }`
- `bool CanSortColumns { get; set; }`
- `bool IsEnabled { get; set; }`
- `bool IsReadOnly { get; set; }`
- `bool IsVirtualized { get; set; }`
- `double HeaderHeight { get; set; }`
- `double RowHeight { get; set; }`
- `int? SelectedIndex { get; set; }`

## `AwA.FluentUI.TeachingTip`

Class; base: `AwA.FluentUI.Popup`.

- `TeachingTip()`
- `AwA.FluentUI.TeachingTipHeroContentPlacement HeroContentPlacement { get; set; }`
- `System.Action ActionButtonClick { get; set; }`
- `System.Action CloseButtonClick { get; set; }`
- `bool IsTailVisible { get; set; }`
- `object ActionButtonContent { get; set; }`
- `object CloseButtonContent { get; set; }`
- `object HeroContent { get; set; }`
- `object IconSource { get; set; }`
- `string Subtitle { get; set; }`
- `string Title { get; set; }`

## `AwA.FluentUI.TeachingTipHeroContentPlacement`

Enum.

- `Auto = 0`
- `Top = 1`
- `Bottom = 2`

## `AwA.FluentUI.TextBlock`

Class; base: `AwAUI.Controls.Control`.

- `TextBlock()`
- `TextBlock(string text)`
- `AwAUI.UI.NodeList Inlines { get; set; }`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.TextHighlighter> TextHighlighters { get; set; }`
- `bool IsTextSelectionEnabled { get; set; }`
- `bool TextWrapping { get; set; }`
- `bool? IsColorFontEnabled { get; set; }`
- `bool? IsTextScaleFactorEnabled { get; set; }`
- `double? CharacterSpacing { get; set; }`
- `double? FontSize { get; set; }`
- `double? LineHeight { get; set; }`
- `double? TextIndent { get; set; }`
- `int? MaxLines { get; set; }`
- `string FontFamily { get; set; }`
- `string FontStretch { get; set; }`
- `string FontStyle { get; set; }`
- `string FontWeight { get; set; }`
- `string HorizontalTextAlignment { get; set; }`
- `string LineStackingStrategy { get; set; }`
- `string OpticalMarginAlignment { get; set; }`
- `string SelectionHighlightColor { get; set; }`
- `string Text { get; set; }`
- `string TextAlignment { get; set; }`
- `string TextDecorations { get; set; }`
- `string TextReadingOrder { get; set; }`
- `string TextTrimming { get; set; }`

## `AwA.FluentUI.TextBox`

Class; base: `AwA.FluentUI.EditorField`.

- `TextBox()`
- `AwA.FluentUI.CharacterCasing CharacterCasing { get; set; }`
- `AwAUI.UI.InputElement Editor { get; }`
- `System.Action<AwAUI.UI.FocusEvent> GotFocus { get; set; }`
- `System.Action<AwAUI.UI.FocusEvent> LostFocus { get; set; }`
- `System.Action<AwAUI.UI.KeyEvent> KeyDown { get; set; }`
- `System.Action<string> Submitted { get; set; }`
- `System.Action<string> TextChanged { get; set; }`
- `bool AcceptsReturn { get; set; }`
- `bool IsInvalid { get; set; }`
- `bool IsReadOnly { get; set; }`
- `bool ShowDeleteButton { get; set; }`
- `int MaxLength { get; set; }`
- `string CurrentText { get; }`
- `string DefaultText { get; set; }`
- `string InputScope { get; set; }`
- `string Text { get; set; }`
- `void Select(int start, int length)`
- `void SelectAll()`

## `AwA.FluentUI.TextHighlighter`

Class.

- `TextHighlighter(string Background, System.Collections.Generic.IReadOnlyList<AwA.FluentUI.TextRange> Ranges, string Foreground = null)`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.TextRange> Ranges { get; init; }`
- `string Background { get; init; }`
- `string Foreground { get; init; }`
- `AwA.FluentUI.TextHighlighter <Clone>$()`
- `bool Equals(AwA.FluentUI.TextHighlighter other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.TextHighlighter left, AwA.FluentUI.TextHighlighter right)`
- `static bool op_Inequality(AwA.FluentUI.TextHighlighter left, AwA.FluentUI.TextHighlighter right)`
- `string ToString()`
- `void Deconstruct(out string Background, out System.Collections.Generic.IReadOnlyList<AwA.FluentUI.TextRange> Ranges, out string Foreground)`

## `AwA.FluentUI.TextRange`

Class.

- `TextRange(int StartIndex, int Length)`
- `int Length { get; init; }`
- `int StartIndex { get; init; }`
- `AwA.FluentUI.TextRange <Clone>$()`
- `bool Equals(AwA.FluentUI.TextRange other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.TextRange left, AwA.FluentUI.TextRange right)`
- `static bool op_Inequality(AwA.FluentUI.TextRange left, AwA.FluentUI.TextRange right)`
- `string ToString()`
- `void Deconstruct(out int StartIndex, out int Length)`

## `AwA.FluentUI.ThemeResources`

Static class.

- `static readonly string[] FluentPaintKeys`
- `static string Brush(string key)`

## `AwA.FluentUI.ThemeShadow`

Class; base: `AwAUI.Controls.ContentControl`.

- `ThemeShadow()`
- `float Elevation { get; set; }`

## `AwA.FluentUI.TickPlacement`

Enum.

- `None = 0`
- `TopLeft = 1`
- `BottomRight = 2`
- `Outside = 3`
- `Inline = 4`

## `AwA.FluentUI.TimePicker`

Class; base: `AwA.FluentUI.PickerField`.

- `TimePicker()`
- `System.Action<System.TimeSpan> TimeChanged { get; set; }`
- `System.Action<System.TimeSpan?> SelectedTimeChanged { get; set; }`
- `System.TimeSpan? DefaultSelectedTime { get; set; }`
- `System.TimeSpan? SelectedTime { get; set; }`
- `int MinuteIncrement { get; set; }`
- `string ClockIdentifier { get; set; }`

## `AwA.FluentUI.TitleBar`

Class; base: `AwAUI.UI.Component`.

- `TitleBar(string title = "")`
- `AwAUI.UI.Node Content { get; set; }`
- `AwAUI.UI.Node IconSource { get; set; }`
- `AwAUI.UI.Node LeftHeader { get; set; }`
- `AwAUI.UI.Node RightHeader { get; set; }`
- `System.Action BackRequested { get; set; }`
- `System.Action PaneToggleRequested { get; set; }`
- `System.Action<AwAUI.UI.PointerEvent> DragRequested { get; set; }`
- `bool IsBackButtonEnabled { get; set; }`
- `bool IsBackButtonVisible { get; set; }`
- `bool IsPaneToggleButtonVisible { get; set; }`
- `string Subtitle { get; set; }`
- `string Title { get; set; }`

## `AwA.FluentUI.ToggleButton`

Class; base: `AwA.FluentUI.FluentButtonBase`.

- `ToggleButton()`
- `ToggleButton(string content)`
- `System.Action Checked { get; set; }`
- `System.Action Indeterminate { get; set; }`
- `System.Action Unchecked { get; set; }`
- `System.Action<bool?> IsCheckedChanged { get; set; }`
- `bool IsThreeState { get; set; }`
- `bool? DefaultIsChecked { get; set; }`
- `bool? IsChecked { get; set; }`

## `AwA.FluentUI.ToggleMenuFlyoutItem`

Class; base: `AwA.FluentUI.MenuFlyoutItem`.

- `ToggleMenuFlyoutItem(string text = "", bool isChecked = false, System.Action<bool> changed = null)`
- `System.Action<bool> IsCheckedChanged { get; set; }`
- `bool IsChecked { get; set; }`

## `AwA.FluentUI.ToggleSplitButton`

Class; base: `AwA.FluentUI.SplitButton`.

- `ToggleSplitButton()`
- `ToggleSplitButton(string content)`
- `System.Action<bool> IsCheckedChanged { get; set; }`
- `bool DefaultIsChecked { get; set; }`
- `bool? IsChecked { get; set; }`

## `AwA.FluentUI.ToggleSwitch`

Class; base: `AwA.FluentUI.FluentInput`.

- `ToggleSwitch()`
- `ToggleSwitch(string header)`
- `AwAUI.UI.NodeList Children { get; set; }`
- `System.Action<bool> IsOnChanged { get; set; }`
- `System.Action<bool> Toggled { get; set; }`
- `bool DefaultIsOn { get; set; }`
- `bool? IsOn { get; set; }`
- `string Header { get; set; }`
- `string OffContent { get; set; }`
- `string OnContent { get; set; }`

## `AwA.FluentUI.ToolTip`

Class; base: `AwAUI.Controls.Control`.

- `ToolTip()`
- `ToolTip(AwAUI.UI.Node owner, object hint)`
- `AwAUI.Controls.Primitives.Placement Placement { get; set; }`
- `AwAUI.UI.NodeList Children { get; set; }`
- `System.Action Closed { get; set; }`
- `System.Action Opened { get; set; }`
- `System.Action<bool> IsOpenChanged { get; set; }`
- `System.Func<object, AwAUI.UI.Node> ContentTemplate { get; set; }`
- `bool IsEnabled { get; set; }`
- `bool? IsOpen { get; set; }`
- `double HorizontalOffset { get; set; }`
- `double VerticalOffset { get; set; }`
- `float SideOffset { get; set; }`
- `int CloseDelay { get; set; }`
- `int ShowDelay { get; set; }`
- `int ShowDuration { get; set; }`
- `object Content { get; set; }`
- `object PlacementRect { get; set; }`
- `object PlacementTarget { get; set; }`
- `void Hide()`
- `void Show()`

## `AwA.FluentUI.ToolTipService`

Class; base: `AwA.FluentUI.ToolTip`.

- `ToolTipService()`
- `static AwA.FluentUI.ToolTipService SetToolTip(AwAUI.UI.Node owner, object hint, AwAUI.Controls.Primitives.Placement? placement = null)`

## `AwA.FluentUI.TransitionCollection`

Class.

- `TransitionCollection()`
- `TransitionCollection(System.Collections.Generic.IEnumerable<AwA.FluentUI.NavigationTransitionInfo> transitions)`
- `AwA.FluentUI.NavigationTransitionInfo Effective { get; }`

## `AwA.FluentUI.TreeView`

Class; base: `AwAUI.Controls.Control`.

- `TreeView()`
- `AwA.FluentUI.TreeViewSelectionMode SelectionMode { get; set; }`
- `System.Action<AwAUI.Controls.TreeViewItem, System.Exception> ChildLoadFailed { get; set; }`
- `System.Action<AwAUI.Controls.TreeViewItem> ItemInvoked { get; set; }`
- `System.Action<System.Collections.Generic.IReadOnlyCollection<object>> ExpandedKeysChanged { get; set; }`
- `System.Action<System.Collections.Generic.IReadOnlyList<object>> SelectedKeysChanged { get; set; }`
- `System.Action<object> SelectedKeyChanged { get; set; }`
- `System.Collections.Generic.IReadOnlyCollection<object> DefaultExpandedKeys { get; set; }`
- `System.Collections.Generic.IReadOnlyCollection<object> DefaultSelectedKeys { get; set; }`
- `System.Collections.Generic.IReadOnlyCollection<object> ExpandedKeys { get; set; }`
- `System.Collections.Generic.IReadOnlyCollection<object> SelectedKeys { get; set; }`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.TreeViewNode> RootNodes { get; set; }`
- `System.Collections.Generic.IReadOnlyList<AwAUI.Controls.TreeViewItem> ItemsSource { get; set; }`
- `System.Collections.Generic.IReadOnlyList<object> CurrentSelectedKeys { get; }`
- `System.Func<AwAUI.Controls.TreeViewItem, AwAUI.UI.Node> ItemTemplate { get; set; }`
- `System.Func<AwAUI.Controls.TreeViewItem, System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<AwAUI.Controls.TreeViewItem>>> LoadChildren { get; set; }`
- `bool IsEnabled { get; set; }`
- `bool IsVirtualized { get; set; }`
- `double? ItemHeight { get; set; }`
- `object DefaultSelectedKey { get; set; }`
- `object SelectedKey { get; set; }`

## `AwA.FluentUI.TreeViewItem`

Class; base: `AwA.FluentUI.TreeViewNode`.

- `TreeViewItem()`
- `TreeViewItem(object key, string header, params AwA.FluentUI.TreeViewNode[] children)`
- `AwAUI.UI.Node HeaderContent { get; set; }`
- `string Header { get; set; }`

## `AwA.FluentUI.TreeViewNode`

Class.

- `TreeViewNode()`
- `TreeViewNode(object key, string content, params AwA.FluentUI.TreeViewNode[] children)`
- `System.Collections.Generic.IReadOnlyList<AwA.FluentUI.TreeViewNode> Children { get; set; }`
- `bool HasUnrealizedChildren { get; set; }`
- `bool IsEnabled { get; set; }`
- `bool IsExpanded { get; set; }`
- `bool IsSelected { get; set; }`
- `object Key { get; set; }`
- `string Content { get; set; }`

## `AwA.FluentUI.TreeViewSelectionMode`

Enum.

- `None = 0`
- `Single = 1`
- `Multiple = 2`

## `AwA.FluentUI.Underline`

Class; base: `AwA.FluentUI.Span`.

- `Underline()`
- `Underline(string text)`

## `AwA.FluentUI.UniformGridLayout`

Class; base: `AwA.FluentUI.CollectionLayout`.

- `UniformGridLayout()`
- `double MinColumnSpacing { get; init; }`
- `double MinItemHeight { get; init; }`
- `double MinItemWidth { get; init; }`
- `double MinRowSpacing { get; init; }`
- `int MaximumRowsOrColumns { get; init; }`
- `AwAUI.UI.Node Arrange(AwAUI.UI.NodeList items)`

## `AwA.FluentUI.UserControl`

Class; base: `AwA.FluentUI.ContentPresenter`.

- `UserControl(object content = null)`
- `System.Func<AwAUI.UI.Node> RenderContent { get; set; }`

## `AwA.FluentUI.VariableSizedWrapGrid`

Class; base: `AwA.FluentUI.AdaptiveGrid`.

- `VariableSizedWrapGrid(params AwAUI.UI.Node[] children)`
- `AwAUI.Controls.Primitives.Orientation Orientation { get; set; }`
- `AwAUI.UI.NodeList Children { get; set; }`
- `static T SetSpan<T>(T child, int rows = 1, int columns = 1)`

## `AwA.FluentUI.VariedImageSizeLayout`

Class; base: `AwA.FluentUI.CollectionLayout`.

- `VariedImageSizeLayout()`
- `System.Func<int, double> ItemHeight { get; init; }`
- `double AvailableWidth { get; init; }`
- `double Gap { get; init; }`
- `double Width { get; init; }`
- `AwAUI.UI.Node Arrange(AwAUI.UI.NodeList items)`

## `AwA.FluentUI.VerticalAlignment`

Enum.

- `Top = 0`
- `Center = 1`
- `Bottom = 2`
- `Stretch = 3`

## `AwA.FluentUI.Viewbox`

Class; base: `AwA.FluentUI.LayoutControl`.

- `Viewbox(AwAUI.UI.Node child = null)`
- `AwAUI.Controls.ViewboxStretch Stretch { get; set; }`
- `AwAUI.UI.Node Child { get; set; }`

## `AwA.FluentUI.VirtualizingStackPanel`

Class; base: `AwA.FluentUI.StackLayout`.

- `VirtualizingStackPanel()`
- `double? ItemSize { get; init; }`
- `int Overscan { get; init; }`

## `AwA.FluentUI.VirtualizingUniformGrid`

Class; base: `AwA.FluentUI.AdaptiveGrid`.

- `VirtualizingUniformGrid()`
- `AwAUI.UI.ScrollController ScrollController { get; set; }`
- `System.Action<object> OnSelect { get; set; }`
- `System.Collections.IList ItemsSource { get; set; }`
- `System.Func<object, AwAUI.UI.Node> ItemTemplate { get; set; }`
- `System.Func<object, object> ItemKey { get; set; }`
- `int Overscan { get; set; }`

## `AwA.FluentUI.Visibility`

Enum.

- `Visible = 0`
- `Collapsed = 1`

## `AwA.FluentUI.WindowActionExtensions`

Static class.

- `static AwA.FluentUI.IWindowActions AsWindowActions(this AwAUI.UI.Window window)`

## `AwA.FluentUI.WindowActions`

Class.

- `WindowActions(AwAUI.UI.Window window)`
- `AwAUI.UI.Window Window { get; }`
- `bool IsActive { get; }`
- `bool IsMaximized { get; }`
- `bool BeginDragMove()`
- `bool BeginDragResize(AwAUI.Platform.WindowResizeEdge edge)`
- `bool Minimize()`
- `bool ToggleMaximize()`
- `void Close()`

## `AwA.FluentUI.WindowBackdrop`

Enum.

- `Auto = 0`
- `None = 1`
- `Mica = 2`
- `Acrylic = 3`
- `Tabbed = 4`

## `AwA.FluentUI.WindowResizeGrips`

Class; base: `AwAUI.UI.Component`.

- `WindowResizeGrips()`
- `AwA.FluentUI.IWindowActions WindowActions { get; set; }`
- `double GripSize { get; set; }`

## `AwA.FluentUI.WindowSnapLayouts`

Static class.

- `const int MaxButtonHitTest = 9`
- `static bool IsAttached { get; }`
- `static int MessageCount { get; }`
- `static int NcCalcCount { get; }`
- `static AwA.FluentUI.WindowSnapLayouts.Rect ComputeMaximizeRect(int clientWidth, int titleBarHeight, double scale, double buttonWidth = 46)`
- `static System.IntPtr CurrentProcessWindow()`
- `static bool Attach(System.IntPtr hwnd, System.Action maximize, System.Func<AwA.FluentUI.WindowSnapLayouts.Rect> buttonRect)`
- `static bool EnsureCaptionStyles(System.IntPtr hwnd)`
- `static bool HasBackdrop(System.IntPtr hwnd)`
- `static double ScaleFor(System.IntPtr hwnd)`
- `static int ClientWidth(System.IntPtr hwnd)`
- `static int HitTest(System.IntPtr hwnd, int clientX, int clientY)`
- `static string DescribeClientArea(System.IntPtr hwnd)`
- `static string DescribeStyles(System.IntPtr hwnd)`
- `static void Detach(System.IntPtr hwnd)`

## `AwA.FluentUI.WindowSnapLayouts.Rect`

Struct.

- `Rect(int Left, int Top, int Right, int Bottom)`
- `int Bottom { get; init; }`
- `int Left { get; init; }`
- `int Right { get; init; }`
- `int Top { get; init; }`
- `bool Contains(int x, int y)`
- `bool Equals(AwA.FluentUI.WindowSnapLayouts.Rect other)`
- `bool Equals(object obj)`
- `int GetHashCode()`
- `static bool op_Equality(AwA.FluentUI.WindowSnapLayouts.Rect left, AwA.FluentUI.WindowSnapLayouts.Rect right)`
- `static bool op_Inequality(AwA.FluentUI.WindowSnapLayouts.Rect left, AwA.FluentUI.WindowSnapLayouts.Rect right)`
- `string ToString()`
- `void Deconstruct(out int Left, out int Top, out int Right, out int Bottom)`

## `AwA.FluentUI.WindowsMedia.AwAMediaEngineNotify`

Class.

No declared public members.

## `AwA.FluentUI.WindowsMedia.IAwAMediaEngineNotify`

Interface.

- `int EventNotify(uint mediaEvent, System.UIntPtr param1, uint param2)`

## `AwA.FluentUI.WrapPanel`

Class; base: `AwA.FluentUI.Panel`.

- `WrapPanel(params AwAUI.UI.Node[] children)`
- `AwAUI.Controls.Primitives.Orientation Orientation { get; set; }`
- `double Spacing { get; set; }`
- `double? ItemHeight { get; set; }`
- `double? ItemSpacing { get; set; }`
- `double? ItemWidth { get; set; }`
- `double? LineSpacing { get; set; }`
- `string ItemsStretch { get; set; }`

# Upstream AwAUI window and host APIs

These selected types come from the dependency used to build the above catalog. They are not exported by AwA.FluentUI and are excluded from the count.

## `AwAUI.UI.Window`

Class.

- `Window()`
- `Window(AwAUI.Platform.WindowOptions options)`
- `AwAUI.Platform.Launcher Launcher { get; }`
- `AwAUI.Platform.NativeMenuBar MenuBar { get; }`
- `AwAUI.Platform.NotificationService Notifications { get; }`
- `AwAUI.Platform.PlatformSettings PlatformSettings { get; }`
- `AwAUI.Platform.Screen CurrentScreen { get; }`
- `AwAUI.Platform.Screens Screens { get; }`
- `AwAUI.Platform.SizeToContent SizeToContent { get; set; }`
- `AwAUI.Platform.StorageProvider StorageProvider { get; }`
- `AwAUI.Platform.Thickness SafeAreaInsets { get; }`
- `AwAUI.Platform.Thickness TitleBarInsets { get; }`
- `AwAUI.Platform.WindowBackdrop Backdrop { get; set; }`
- `AwAUI.Platform.WindowCapabilities Capabilities { get; }`
- `AwAUI.Platform.WindowDecorations Decorations { get; set; }`
- `AwAUI.Platform.WindowOptions Options { get; }`
- `AwAUI.Platform.WindowStartupLocation StartupLocation { get; set; }`
- `AwAUI.Platform.WindowState WindowState { get; set; }`
- `AwAUI.Point Position { get; set; }`
- `AwAUI.Size ClientSize { get; }`
- `AwAUI.UI.Node Content { get; set; }`
- `AwAUI.UI.UIHost Host { get; }`
- `AwAUI.UI.Window Owner { get; set; }`
- `System.Collections.Generic.IList<AwAUI.Css.StyleSheet> Styles { get; }`
- `System.Collections.Generic.IReadOnlyList<AwAUI.UI.Window> OwnedWindows { get; }`
- `System.Func<AwAUI.Point, AwAUI.Platform.WindowHitTestKind> NonClientHitTest { get; set; }`
- `bool CanActivate { get; set; }`
- `bool IsActive { get; }`
- `bool IsClosed { get; }`
- `bool IsMaximized { get; }`
- `bool IsModal { get; }`
- `bool IsModalBlocked { get; }`
- `bool IsShown { get; }`
- `bool IsVisible { get; }`
- `bool Resizable { get; set; }`
- `bool ShowActivated { get; set; }`
- `bool ShowInTaskbar { get; set; }`
- `bool Topmost { get; set; }`
- `double? MaxHeight { get; set; }`
- `double? MaxWidth { get; set; }`
- `double? MinHeight { get; set; }`
- `double? MinWidth { get; set; }`
- `object DialogResult { get; }`
- `object Tag { get; set; }`
- `string Key { get; set; }`
- `string Title { get; set; }`
- `event System.Action<AwAUI.UI.Window, bool> IsActiveChanged`
- `event System.Action<AwAUI.UI.Window> Activated`
- `event System.Action<AwAUI.UI.Window> Closed`
- `event System.Action<AwAUI.UI.Window> Deactivated`
- `event System.Action<AwAUI.UI.Window> Opened`
- `event System.Action<AwAUI.UI.Window> PositionChanged`
- `event System.Action<AwAUI.UI.Window> StateChanged`
- `event System.Action<AwAUI.UI.Window> TitleBarInsetsChanged`
- `event System.Action<AwAUI.UI.WindowClosingEventArgs> ClosingRequested`
- `event System.Func<bool> Closing`
- `AwAUI.Platform.PlatformHandle? TryGetPlatformHandle()`
- `AwAUI.UI.WindowPlacement GetPlacement()`
- `System.Threading.Tasks.Task ShowDialogAsync(AwAUI.UI.Window owner, System.Threading.CancellationToken cancellationToken = default)`
- `System.Threading.Tasks.Task<TResult> ShowDialogAsync<TResult>(AwAUI.UI.Window owner, System.Threading.CancellationToken cancellationToken = default)`
- `bool BeginDragMove()`
- `bool BeginDragResize(AwAUI.Platform.WindowResizeEdge edge)`
- `bool Minimize()`
- `bool ShowSystemMenu(AwAUI.Point? clientPosition = null)`
- `bool ToggleMaximize()`
- `void Activate()`
- `void ApplyPlacement(AwAUI.UI.WindowPlacement placement, bool ensureOnScreen = true)`
- `void BringToFront()`
- `void CenterOnOwner()`
- `void CenterOnScreen(AwAUI.Platform.Screen screen = null)`
- `void Close()`
- `void Close(object dialogResult)`
- `void EnsureOnScreen(AwAUI.Platform.Screen preferredScreen = null)`
- `void Hide()`
- `void RequestAttention(AwAUI.Platform.WindowAttentionKind kind = AwAUI.Platform.WindowAttentionKind.Informational)`
- `void Resize(AwAUI.Size clientSize)`
- `void Show()`
- `void Show(AwAUI.UI.Window owner)`

## `AwAUI.UI.UIHost`

Class.

- `UIHost(AwAUI.Platform.WindowImpl window, AwAUI.Graphics.RenderBackend backend, AwAUI.Text.TextEngine textEngine, AwAUI.Threading.IDispatcher dispatcher = null, AwAUI.Platform.PlatformSettings settings = null, AwAUI.Platform.WindowOptions windowOptions = null)`
- `const double MaxContentScale = 5`
- `const double MinContentScale = 0.25`
- `AwAUI.Color ClearColor { get; set; }`
- `AwAUI.Graphics.DisplayList PresentedFrame { get; }`
- `AwAUI.PixelRect? LastDamage { get; }`
- `AwAUI.Platform.NativeMenuBar MenuBar { get; }`
- `AwAUI.Platform.NativeViewHostManager NativeViewHostManager { get; }`
- `AwAUI.Platform.PlatformSettings PlatformSettings { get; }`
- `AwAUI.Platform.WindowImpl Window { get; }`
- `AwAUI.Threading.IDispatcher Dispatcher { get; }`
- `AwAUI.UI.HostFrameStatistics LastFrame { get; }`
- `AwAUI.UI.HostFrameStatistics MountStatistics { get; }`
- `AwAUI.UI.RenderPipeline Pipeline { get; }`
- `AwAUI.UI.UIDevTools DevTools { get; }`
- `AwAUI.UI.UIRoot Root { get; }`
- `AwAUI.UI.Window TopLevel { get; }`
- `System.Func<AwAUI.Point, AwAUI.Platform.WindowHitTestKind> NonClientHitTest { get; set; }`
- `bool PartialRaster { get; set; }`
- `double ContentScale { get; set; }`
- `double EffectiveRenderScale { get; }`
- `double RootFontScale { get; }`
- `long DroppedFrames { get; }`
- `string BackendName { get; }`
- `event System.Action<AwAUI.Platform.AppLifecycle> LifecycleChanged`
- `event System.Action<AwAUI.Platform.Thickness> SafeAreaChanged`
- `event System.Action<AwAUI.Platform.Thickness> TitleBarInsetsChanged`
- `event System.Action<AwAUI.Platform.WindowState> WindowStateChanged`
- `event System.Action<AwAUI.Point> WindowPositionChanged`
- `event System.Action<AwAUI.UI.UIHost> Closed`
- `event System.Action<AwAUI.UI.UIHost> FrameCompleted`
- `event System.Action<bool> WindowActivated`
- `event System.Action<double> ContentScaleChanged`
- `AwAUI.Graphics.Bitmap CaptureElementSnapshot(AwAUI.UI.Element element, float? scale = null)`
- `AwAUI.Graphics.Bitmap CaptureSnapshot(float? scale = null)`
- `AwAUI.Graphics.Bitmap CaptureSubtreeSnapshot(AwAUI.UI.Element element, float? scale = null, AwAUI.Color? clear = null, System.Collections.Generic.IReadOnlySet<AwAUI.UI.Element> exclude = null)`
- `AwAUI.Platform.WindowHitTestKind HitTestWindowRegion(AwAUI.Point clientPoint)`
- `AwAUI.Point ContentToWindow(AwAUI.Point contentPoint)`
- `AwAUI.Point WindowToContent(AwAUI.Point windowPoint)`
- `AwAUI.Rect ContentToWindow(AwAUI.Rect contentRect)`
- `AwAUI.UI.UIDevTools EnableDevTools(AwAUI.UI.UIDevToolsOptions options = null)`
- `bool RemoveStyleSheet(AwAUI.Css.StyleSheet sheet)`
- `bool SetContentScale(double scale)`
- `void AddStyleSheet(AwAUI.Css.StyleSheet sheet)`
- `void AddStyleSheet(string css, string sourceName = null)`
- `void Dispose()`
- `void Mount(AwAUI.UI.Node root)`
- `void RequestFrame()`
- `void RunFrame()`
- `void SetRootFontScale(double scale)`
- `void TrimMemory(bool aggressive = false)`

## `AwAUI.Platform.WindowOptions`

Class.

- `WindowOptions()`
- `AwAUI.Graphics.Bitmap Icon { get; set; }`
- `AwAUI.Platform.SizeToContent SizeToContent { get; set; }`
- `AwAUI.Platform.TextAntialiasingMode TextAntialiasing { get; set; }`
- `AwAUI.Platform.WindowBackdrop Backdrop { get; set; }`
- `AwAUI.Platform.WindowDecorations Decorations { get; set; }`
- `AwAUI.Platform.WindowImpl Owner { get; set; }`
- `AwAUI.Platform.WindowStartupLocation StartupLocation { get; set; }`
- `AwAUI.Platform.WindowState State { get; set; }`
- `AwAUI.Point? Position { get; set; }`
- `AwAUI.Size Size { get; set; }`
- `bool CanActivate { get; set; }`
- `bool IsModal { get; set; }`
- `bool Resizable { get; set; }`
- `bool ShowActivated { get; set; }`
- `bool ShowInTaskbar { get; set; }`
- `bool Topmost { get; set; }`
- `bool TransparentBackground { get; set; }`
- `double? MaxHeight { get; set; }`
- `double? MaxWidth { get; set; }`
- `double? MinHeight { get; set; }`
- `double? MinWidth { get; set; }`
- `string AppId { get; set; }`
- `string Title { get; set; }`

## `AwAUI.Platform.WindowDecorations`

Enum.

- `System = 0`
- `None = 1`
- `ExtendClientArea = 2`

## `AwAUI.Platform.WindowResizeEdge`

Enum.

- `North = 1`
- `South = 2`
- `West = 4`
- `NorthWest = 5`
- `SouthWest = 6`
- `East = 8`
- `NorthEast = 9`
- `SouthEast = 10`

