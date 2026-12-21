using AwAUI.UI;

namespace AwA.FluentUI.Gallery;

internal sealed partial class PageTransitionPreview : Component
{
    static readonly string[] Names =
        ["Default", "Entrance", "DrillIn", "Suppress", "Slide from Right", "Slide from Left", "Common", "Continuum"];

    static readonly NavigationTransitionInfo?[] Modes =
    [
        null, new EntranceNavigationTransitionInfo(), new DrillInNavigationTransitionInfo(),
        new SuppressNavigationTransitionInfo(),
        new SlideNavigationTransitionInfo { Effect = SlideNavigationTransitionEffect.FromRight },
        new SlideNavigationTransitionInfo { Effect = SlideNavigationTransitionEffect.FromLeft },
        new CommonNavigationTransitionInfo(), new ContinuumNavigationTransitionInfo(),
    ];

    readonly State<int> _selected = new(0);
    readonly State<int> _page = new(1);
    readonly Frame _frame = new(SamplePage(1));

    // Match the visual anchors in WinUI Gallery's sample: grid of tiles -> detail column,
    // so scale, horizontal displacement and projection can be distinguished at a glance.
    static Node SamplePage(int page) => new Div
    {
        Class = "gal-pt-page" + (page == 2 ? " gal-pt-page-two" : ""),
        Children = page == 1
            ? [new Div { Class = "gal-pt-grid", Children = [
                new Div { Class = "gal-pt-accent gal-pt-large" },
                new Div { Class = "gal-pt-tile" }, new Div { Class = "gal-pt-tile gal-pt-tile-light" },
                new Div { Class = "gal-pt-tile gal-pt-tile-light" }, new Div { Class = "gal-pt-tile" },
            ] }, new Text("Page 1") { Class = "gal-muted" }]
            : [new Div { Class = "gal-pt-detail", Children = [
                new Div { Class = "gal-pt-accent gal-pt-small" },
                new Div { Class = "gal-pt-detail-copy", Children = [
                    new Text("Page 2") { Class = "gal-title" },
                    new Text("详情页。选择其他转场，再试一次前进和返回。"),
                ] },
            ] }]
    };

    void Forward()
    {
        int next = _page.Value == 1 ? 2 : 1;
        var mode = Modes[_selected.Value];
        var target = SamplePage(next);
        if (mode is null ? _frame.Navigate(target) : _frame.Navigate(target, mode))
            _page.Value = next;
    }

    void Backward()
    {
        if (_frame.GoBack())
            _page.Value = _page.Value == 1 ? 2 : 1;
    }

    protected override Node Build() => new Div
    {
        Class = "gal-pt-preview",
        Children = [
            new Div { Class = "gal-pt-options", Children = [
                new RadioButtons(Names)
                {
                    Header = "转场模式", SelectedIndex = _selected.Value,
                    SelectedIndexChanged = value => _selected.Value = value,
                },
                new Button("前进") { Id = "page-transition-forward", IsAccent = true, OnClick = _ => Forward() },
                new Button("返回") { Id = "page-transition-back", IsEnabled = _frame.CanGoBack, OnClick = _ => Backward() },
                new Text($"Page {_page.Value}") { Class = "gal-muted", Attributes = { ["aria-live"] = "polite" } },
            ] },
            new Div { Class = "gal-pt-frame", Children = [_frame] },
        ],
    };
}
