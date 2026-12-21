using AwA.FluentUI;
using AwA.FluentUI.QuickStart;
using AwAUI;
using AwAUI.Desktop;
using AwAUI.Platform;
using AwAUI.UI;

return AwAppBuilder.Create()
    .ConfigureHost(host => host.UseFluentUI())
    .Run<PreferencesApp>(args);

public sealed class PreferencesApp : Application
{
    public override void OnFrameworkInitializationCompleted()
    {
        if (Lifetime is not DesktopApplicationLifetime desktop) return;
        desktop.MainWindow = new Window(new WindowOptions
        {
            Title = "AwA.FluentUI · 通知偏好",
            Size = new Size(520, 320),
            MinWidth = 340,
            MinHeight = 290,
        })
        {
            Content = new StackPanel
            {
                Padding = 24,
                Spacing = 16,
                Children =
                [
                    new AwA.FluentUI.TextBlock
                    {
                        Text = "通知偏好",
                        Style = "font-size:24px;font-weight:600",
                    },
                    new NotificationPreferences(),
                ],
            },
        };
    }
}