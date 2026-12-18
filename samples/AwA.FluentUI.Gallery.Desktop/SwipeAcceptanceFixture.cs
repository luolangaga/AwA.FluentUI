using AwAUI.UI;

namespace AwA.FluentUI.Gallery;

internal sealed class SwipeAcceptanceFixture : Component
{
    private readonly State<string> _status = new("Swipe activity: idle");
    private int _archived;
    private readonly AwA.FluentUI.SwipeControl _control;

    public SwipeAcceptanceFixture()
    {
        _control = new AwA.FluentUI.SwipeControl
        {
            AriaLabel = "Swipe acceptance",
            Style = "width:360px;height:108px;",
            LeftItems = [new AwA.FluentUI.SwipeItem("Archive", () => _status.Value = $"Archives: {++_archived}")],
            RightItems = [new AwA.FluentUI.SwipeItem("Flag", () => _status.Value = "Flagged")],
            Content = new AwA.FluentUI.Button("Open card"),
        };
    }

    protected override Node Build() => new Div
    {
        Style = "display:flex;flex-direction:column;align-items:flex-start;gap:12px;",
        Children =
        [
            new AwA.FluentUI.Button("Open leading tray") { OnClick = _ => _control.Open(AwA.FluentUI.SwipeSide.Left) },
            _control,
            new Text(_status.Value) { Role = Role.Text },
        ]
    };
}
