using AwA.FluentUI;
using UI = AwAUI.UI;

namespace AwA.FluentUI.QuickStart;

// An editable draft and the applied value are intentionally separate.
internal sealed partial class NotificationPreferences : UI.Component
{
    readonly UI.State<bool> _draft = new(true);
    readonly UI.State<bool> _applied = new(true);
    readonly UI.State<string> _feedback = new("");

    protected override UI.Node Build()
    {
        bool dirty = _draft.Value != _applied.Value;
        string current = _applied.Value ? "开启" : "关闭";
        return new StackPanel
        {
            Spacing = 12,
            Children =
            [
                new SettingsCard
                {
                    Header = "桌面通知",
                    Description = "控制此示例中的通知偏好",
                    Content = new ToggleSwitch
                    {
                        Id = "quickstart-notifications",
                        AriaLabel = "桌面通知",
                        OnContent = "",
                        OffContent = "",
                        IsOn = _draft.Value,
                        IsOnChanged = value =>
                        {
                            _draft.Value = value;
                            _feedback.Value = "";
                        },
                    },
                },
                new UI.Div
                {
                    Style = "display:flex;gap:8px;flex-wrap:wrap",
                    Children =
                    [
                        new Button
                        {
                            Content = "保存",
                            Id = "quickstart-apply",
                            IsAccent = true,
                            IsEnabled = dirty,
                            OnClick = _ =>
                            {
                                _applied.Value = _draft.Value;
                                _feedback.Value = "已保存";
                            },
                        },
                        new Button
                        {
                            Content = "撤销更改",
                            Id = "quickstart-revert",
                            IsEnabled = dirty,
                            OnClick = _ =>
                            {
                                _draft.Value = _applied.Value;
                                _feedback.Value = "已撤销更改";
                            },
                        },
                    ],
                },
                new TextBlock
                {
                    Text = dirty ? $"有未保存的更改。当前生效：{current}。"
                        : _feedback.Value.Length == 0 ? $"当前生效：{current}。"
                        : $"{_feedback.Value}。当前生效：{current}。",
                    Id = "quickstart-status",
                    Attributes = new() { ["aria-live"] = "polite" },
                    Style = "white-space:normal",
                },
            ],
        };
    }
}