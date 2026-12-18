using AwAUI.UI;

namespace AwA.FluentUI.Gallery;

internal sealed class InfoBarAcceptanceFixture(bool longMessage = false) : Component
{
    readonly State<bool> _open = new(true);
    readonly State<InfoBarSeverity> _severity = new(InfoBarSeverity.Informational);
    protected override Node Build() => new Div
    {
        Style = longMessage ? "position:relative;width:838px;height:190px;" : "position:relative;width:694.5px;height:145px;",
        Children =
        [
            new AwA.FluentUI.InfoBar("Title", longMessage ? "A long essential app message for your users to be informed of, acknowledge, or take action on. Lorem ipsum dolor sit amet, consectetur adipiscing elit. Proin dapibus dolor vitae justo rutrum, ut lobortis nibh mattis. Aenean id elit commodo, semper felis nec." : "Essential app message for your users to be informed of, acknowledge, or take action on.")
            {
                AriaLabel = "InfoBar fixture",
                Style = longMessage ? "width:838px;" : "width:694.5px;",
                IsOpen = _open.Value,
                Severity = _severity.Value,
                IsOpenChanged = value => _open.Value = value,
                CloseButtonLabel = "Close fixture",
            },
            new AwA.FluentUI.Button("Cycle severity fixture")
            {
                OnClick = _ => _severity.Value = (InfoBarSeverity)(((int)_severity.Peek() + 1) % 4),
                Style = longMessage ? "position:absolute;left:205px;top:155px;" : "position:absolute;left:205px;top:100px;",
            },
            new AwA.FluentUI.CheckBox
            {
                Content = "Fixture Is Open",
                IsChecked = _open.Value,
                IsCheckedChanged = value => _open.Value = value == true,
                Style = longMessage ? "position:absolute;left:0;top:155px;" : "position:absolute;left:0;top:100px;",
            },
        ],
    };
}
