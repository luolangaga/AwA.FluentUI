using AwAUI.UI;

namespace AwA.FluentUI.Gallery;

internal sealed class ToggleButtonAcceptanceFixture : Component
{
    readonly State<bool> _disabled = new(false);

    protected override Node Build() => new Div
    {
        Style = "position:relative;width:220px;height:104px;",
        Children =
        [
            new AwA.FluentUI.ToggleButton("ToggleButton")
            {
                AriaLabel = "Fixture ToggleButton",
                IsEnabled = !_disabled.Value,
                Style = "width:107px;",
            },
            new AwA.FluentUI.CheckBox
            {
                Content = "Fixture Disable toggle",
                IsChecked = _disabled.Value,
                IsCheckedChanged = value => _disabled.Value = value == true,
                Style = "position:absolute;left:0;top:68px;",
            },
        ],
    };
}
