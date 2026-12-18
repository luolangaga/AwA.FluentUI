using AwA.FluentUI.Gallery;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

public sealed class InteractionTests : IDisposable
{
    readonly ManualUIClock _clock = new();
    readonly UIRoot _root;

    public InteractionTests() => _root = new UIRoot { Clock = _clock };

    void Mount(Node node)
    {
        _root.Mount(node);
        Flush();
    }

    void Flush()
    {
        // Anchored portals can request another frame once their owner has been measured.
        _root.RunFrame();
        _root.RunFrame();
    }

    public void Dispose()
    {
        _root.Unmount();
        _root.RunFrame();
        Assert.Equal(0, _clock.PendingCount);
    }

    [Theory]
    [InlineData(nameof(ProgressBar))]
    [InlineData(nameof(ProgressRing))]
    [InlineData(nameof(InfoBadge))]
    [InlineData(nameof(InfoBar))]
    [InlineData(nameof(InfoBarPanel))]
    [InlineData(nameof(Expander))]
    [InlineData(nameof(ExpanderBase))]
    [InlineData(nameof(SettingsCard))]
    [InlineData(nameof(ContentDialog))]
    [InlineData(nameof(Popup))]
    [InlineData(nameof(Flyout))]
    [InlineData(nameof(FlyoutAnimation))]
    [InlineData(nameof(TeachingTip))]
    [InlineData(nameof(ToolTip))]
    [InlineData(nameof(ToolTipService))]
    [InlineData(nameof(FocusVisual))]
    public void FeedbackExampleMountsAndReleasesItsTimers(string name)
    {
        var example = Assert.Single(GalleryCatalog.All, entry => entry.Name == name);
        Mount(example.Create());
        _clock.Advance(TimeSpan.FromMilliseconds(50));
        Flush();
        Assert.NotEmpty(_root.RootElement.Children);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ExpanderMountsBodyOnlyWhenExpanded(bool expanded)
    {
        var expander = new Expander("header", "body") { DefaultIsExpanded = !expanded };
        Mount(expander);
        Assert.Equal(!expanded, _root.RootElement.TextContent.Contains("body"));
        if (expanded) expander.Expand(); else expander.Collapse();
        Flush();
        Assert.Equal(expanded, _root.RootElement.TextContent.Contains("body"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void InfoBarOnlyReportsClosedWhenDismissalIsAccepted(bool cancel)
    {
        var closed = new List<InfoBarCloseReason>();
        var bar = new InfoBar("notice") { Closing = e => e.Cancel = cancel, Closed = closed.Add };
        Mount(bar);
        bar.Close();
        Flush();
        Assert.Equal(cancel, _root.RootElement.TextContent.Contains("notice"));
        if (cancel) Assert.Empty(closed);
        else Assert.Equal(InfoBarCloseReason.Programmatic, Assert.Single(closed));
    }

    [Fact]
    public void ShowingDialogKeepsResultPendingUntilDismissal()
    {
        var dialog = new ContentDialog { Title = "confirm", PrimaryButtonText = "ok" };
        Mount(dialog);
        var result = dialog.ShowAsync();
        Flush();
        Assert.Contains("confirm", _root.RootElement.TextContent);
        Assert.False(result.IsCompleted);
    }

    [Fact]
    public void CanceledDialogCloseKeepsDialogAndTaskAlive()
    {
        var dialog = new ContentDialog { Title = "confirm", Closing = e => e.Cancel = true };
        Mount(dialog);
        var result = dialog.ShowAsync();
        Flush();
        dialog.Hide();
        Flush();
        Assert.Contains("confirm", _root.RootElement.TextContent);
        Assert.False(result.IsCompleted);
    }

    [Fact]
    public async Task DialogCompletesWithAcceptedResult()
    {
        var dialog = new ContentDialog { Title = "confirm", PrimaryButtonText = "ok" };
        Mount(dialog);
        var result = dialog.ShowAsync();
        Flush();
        dialog.Hide(ContentDialogResult.Primary);
        Flush();
        Assert.True(result.IsCompletedSuccessfully);
        Assert.Equal(ContentDialogResult.Primary, await result);
        Assert.DoesNotContain("confirm", _root.RootElement.TextContent);
    }

    [Theory]
    [InlineData(4999, true)]
    [InlineData(5000, false)]
    public void ToolTipIsVisibleUntilItsDeadline(int milliseconds, bool visible)
    {
        var tip = new ToolTip(new AwAUI.UI.Button { Children = ["owner"] }, "hint");
        Mount(tip);
        tip.Show();
        Flush();
        Assert.Contains("hint", _root.RootElement.TextContent);
        _clock.Advance(TimeSpan.FromMilliseconds(milliseconds));
        Flush();
        Assert.Equal(visible, _root.RootElement.TextContent.Contains("hint"));
    }

    [Fact]
    public void FlyoutCanOpenAndDismissWithoutRemovingTheTrigger()
    {
        var flyout = new Flyout("trigger", "options");
        Mount(flyout);
        Assert.DoesNotContain("options", _root.RootElement.TextContent);
        flyout.Show();
        Flush();
        Assert.Contains("options", _root.RootElement.TextContent);
        flyout.Hide();
        Flush();
        Assert.DoesNotContain("options", _root.RootElement.TextContent);
        Assert.Contains("trigger", _root.RootElement.TextContent);
    }
}
