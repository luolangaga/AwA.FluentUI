using AwAUI.UI;

namespace AwA.FluentUI.Gallery;

internal sealed class ExpanderAcceptanceFixture(bool up) : Component
{
    readonly State<bool> _expanded = new(false);

    protected override Node Build() => new Div
    {
        Style = "position:relative;width:250px;height:170px;",
        Children =
        [
            new Div
            {
                // The native Gallery aligns the closed Up example at the
                // bottom of a 68-DIP slot. It then grows past that minimum.
                Style = up ? "width:228.5px;min-height:68px;display:flex;flex-direction:column;justify-content:flex-end;" : "width:228.5px;",
                Children =
                [
                    new AwA.FluentUI.Expander("This text is in the header", "This is in the content")
                    {
                        Style = "width:228.5px;flex:0 0 auto;",
                        ExpandDirection = up ? ExpandDirection.Up : ExpandDirection.Down,
                        IsExpanded = _expanded.Value,
                        IsExpandedChanged = value => _expanded.Value = value,
                    },
                ],
            },
            new AwA.FluentUI.Button("Toggle Expander Fixture")
            {
                Style = "position:absolute;left:0;top:128px;",
                OnClick = _ => _expanded.Value = !_expanded.Peek(),
            },
        ],
    };
}
