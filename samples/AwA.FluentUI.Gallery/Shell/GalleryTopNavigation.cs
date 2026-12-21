using UI = AwAUI.UI;
using static AwA.FluentUI.Gallery.GalleryArt;

namespace AwA.FluentUI.Gallery;

public sealed partial class GalleryView
{
    readonly UI.Ref<UI.Element> _topRail = new();
    readonly UI.Ref<UI.Element> _topProbe = new();
    int _topVisible = 3;
    readonly UI.Ref<UI.Element> _topSelected = new();
    UI.Element? _topMarkTarget;
    float? _topMarkX;
    bool _topMarkMoves;

    sealed record TopEntry(string Label, string Glyph, Route Route, bool Group = false);

    TopEntry[] TopEntries() =>
    [
        new("主页", "\uE80F", new(Page.Home)),
        new("所有控件", "\uE8A9", new(Page.All)),
        .. _categories.Select(name => new TopEntry(name, CategoryGlyph(name), new(Page.Category, name), Group: true))
    ];

    void MeasureTopNavigation()
    {
        if (!_topNavigation.Peek() || _topRail.Current is not { } rail || _topProbe.Current is not { } probe)
        {
            _topMarkTarget = null;
            _topMarkX = null;
            _topMarkMoves = false;
            return;
        }

        var target = _topSelected.Current;
        if (target is not null && target.BoundingRect.Width <= 0) target = null;
        float? markerX = target is null ? null : target.BoundingRect.X - rail.BoundingRect.X +
            (target.BoundingRect.Width - 16) / 2;
        bool markerChanged = markerX != _topMarkX || !ReferenceEquals(target, _topMarkTarget);
        if (markerChanged)
        {
            // Animate navigation, not width-only reflow.
            _topMarkMoves = _topMarkX.HasValue && markerX.HasValue &&
                !ReferenceEquals(target, _topMarkTarget);
            _topMarkTarget = target;
            _topMarkX = markerX;
        }
        float available = rail.BoundingRect.Width - 56; // Padding and the pinned Settings lane.
        var entries = probe.Children;
        if (available <= 0 || entries.Count == 0 || entries[0].BoundingRect.Width <= 0) return;

        float total = 0;
        foreach (var item in entries) total += item.BoundingRect.Width;
        int visible = entries.Count;
        if (total > available)
        {
            float remaining = available - 48; // Reserve the More button only when needed.
            visible = 0;
            foreach (var item in entries)
            {
                remaining -= item.BoundingRect.Width;
                if (remaining < 0) break;
                visible++;
            }
        }
        if (_topVisible != visible)
        {
            _topVisible = visible;
            markerChanged = true;
        }
        if (markerChanged) InvalidateFromLayout();
    }

    UI.Node TopNavigation(Route route)
    {
        var entries = TopEntries();
        int count = Math.Clamp(_topVisible, 0, entries.Length);
        bool Matches(TopEntry item) => route == item.Route ||
            (item.Group && route.Page == Page.Detail && route.Entry?.Category == item.Label);
        static UI.Node Face(TopEntry item) => new UI.Div
        {
            Class = "gal-top-face",
            Children = [Symbol(item.Glyph), new UI.Text(item.Label),
                item.Group ? new UI.Text("\uE70D") { Class = "gal-symbol gal-top-chevron" } : null],
        };

        MenuFlyoutItem[] Children(TopEntry item) =>
        [
            new MenuFlyoutItem($"查看全部{item.Label}", () => Open(item.Route)),
            new MenuFlyoutSeparator(),
            .. GalleryCatalog.All.Where(e => e.Category == item.Label)
                .Select(entry => new MenuFlyoutItem(entry.Name, () => Show(entry)))
        ];

        UI.Node Item(TopEntry item)
        {
            bool active = Matches(item);
            string activeClass = active ? " gal-top-active" : "";
            if (item.Group)
                return new UI.Div
                {
                    Key = item.Route, Ref = active ? _topSelected : null,
                    Class = "gal-top-entry" + activeClass,
                    Children = [new MenuFlyout
                    {
                        Trigger = Face(item), TriggerAriaLabel = item.Label,
                        TriggerClass = "gal-top-button gal-top-group",
                        Items = Children(item)
                    }],
                };
            return new UI.Button
            {
                Key = item.Route, Ref = active ? _topSelected : null, Class = "gal-top-button gal-top-entry" + activeClass,
                AriaLabel = item.Label, Attributes = { ["aria-current"] = active ? "page" : null },
                OnClick = _ => Open(item.Route), Children = [Face(item)],
            };
        }

        var overflow = entries.Skip(count).ToArray();
        bool overflowActive = overflow.Any(Matches);
        bool inSettings = route.Page == Page.Settings;
        var settings = new UI.Button
        {
            Ref = inSettings ? _topSelected : null, Class = "gal-top-button gal-top-settings" + (inSettings ? " gal-top-active" : ""),
            AriaLabel = "设置", Attributes = { ["aria-current"] = inSettings ? "page" : null },
            OnClick = _ => Open(new(Page.Settings)),
            Children = [new AnimatedIcon(AnimatedVisualSource.AnimatedSettingsVisualSource)
                { Size = 16, Class = "gal-settings-glyph" }]
        };
        return new UI.Div
        {
            Ref = _topRail, Class = "gal-top-nav", Attributes = { ["role"] = "navigation", ["aria-label"] = "顶部导航" },
            Children = [
                new UI.Div
                {
                    Ref = _topProbe, Class = "gal-top-probe",
                    Attributes = { ["aria-hidden"] = "true", ["inert"] = "" },
                    Children = [.. entries.Select(item => new UI.Div { Class = "gal-top-button gal-top-entry", Children = [Face(item)] })],
                },
                .. entries.Take(count).Select(Item),
                overflow.Length == 0 ? null : new UI.Div
                {
                    Key = "top-more", Ref = overflowActive ? _topSelected : null, Class = "gal-top-more" + (overflowActive ? " gal-top-active" : ""),
                    Children = [new MenuFlyout
                    {
                        Trigger = Symbol("\uE712"), TriggerAriaLabel = "更多导航", TriggerClass = "gal-top-button gal-top-dots",
                        Items = overflow.Select<TopEntry, MenuFlyoutItem>(item => item.Group
                            ? new MenuFlyoutSubItem(item.Label, Children(item)) { Icon = item.Glyph }
                            : new MenuFlyoutItem(item.Label, () => Open(item.Route), item.Glyph)).ToArray(),
                    }],
                },
                new UI.Div { Class = "gal-top-spacer" },
                AnimatedIcon.FollowButtonState(settings),
                new UI.Div
                {
                    Key = "top-selection-indicator",
                    Class = "gal-top-mark" + (_topMarkMoves ? " gal-top-mark-move" : ""),
                    Style = FormattableString.Invariant($"transform:translateX({_topMarkX ?? 0:0.###}px);visibility:{(_topMarkX.HasValue ? "visible" : "hidden")}"),
                    Attributes = { ["aria-hidden"] = "true" },
                },
            ],
        };
    }
}
