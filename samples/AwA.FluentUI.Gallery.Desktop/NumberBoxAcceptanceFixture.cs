using AwAUI.UI;

namespace AwA.FluentUI.Gallery;

internal sealed class NumberBoxAcceptanceFixture(bool compact) : Component
{
    private readonly State<double> _value = new(10);
    protected override Node Build() => new Div
    {
        Style = compact ? "display:flex;flex-direction:column;width:101px;gap:24px;" : "display:flex;flex-direction:column;width:143px;gap:24px;",
        Children =
        [
            new NumberBox
            {
                Header = "Enter an integer:",
                // Match the reference's single caption line at this measured field width.
                HeaderTemplate = compact ? new Text("Enter an integer:") { Style = "width:107px;white-space:nowrap;" } : null,
                AriaLabel = "Spin fixture input",
                Value = _value.Value,
                ValueChanged = value => _value.Value = value,
                Minimum = 0,
                Maximum = 1000,
                SmallChange = 10,
                LargeChange = 100,
                SpinButtonPlacementMode = compact ? NumberBoxSpinButtonPlacementMode.Compact : NumberBoxSpinButtonPlacementMode.Inline,
            },
            new AwA.FluentUI.Button("Fixture neutral target"),
        ],
    };
}
