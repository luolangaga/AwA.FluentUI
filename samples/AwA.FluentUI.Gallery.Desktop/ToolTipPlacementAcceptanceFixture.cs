using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.UI;

namespace AwA.FluentUI.Gallery;

internal sealed class ToolTipPlacementAcceptanceFixture : Component
{
    readonly State<bool> _selected = new(false);
    readonly Ref<Element> _reference = new();

    protected override Node Build() => new Div
    {
        Style = "position:relative;width:560px;height:265px;",
        Children =
        [
            new AwA.FluentUI.Button("Toggle tooltip placement")
            {
                OnClick = _ => _selected.Value = !_selected.Peek(),
            },
            new ToolTip
            {
                Content = "Placed tooltip",
                AriaLabel = "Placed tooltip",
                IsOpen = _selected.Value,
                ShowDuration = 0,
                Placement = new Placement(Side.Bottom),
                PlacementTarget = _reference,
                PlacementRect = new Rect(20, 12, 100, 72),
                VerticalOffset = 22,
                HorizontalOffset = 50,
                Children = [new AwAUI.UI.Button { Style = "width:130px;height:32px;", Children = ["Tooltip owner"] }],
            },
            new Div
            {
                Role = Role.Region,
                AriaLabel = "Tooltip position target",
                Ref = _reference,
                Style = "position:absolute;left:290px;top:65px;width:180px;height:48px;background-color:#A8D4FF;",
            },
        ],
    };
}
