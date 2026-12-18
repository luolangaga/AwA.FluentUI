using AwAUI.UI;

namespace AwA.FluentUI;

/// <summary>
/// A menu row with a default action and a submenu, like WinUI's SplitMenuFlyoutItem. The label runs the
/// primary action; the chevron opens <see cref="Items"/>.
/// </summary>
public sealed class SplitMenuFlyoutItem : MenuFlyoutItem
{
    public SplitMenuFlyoutItem(string text = "", Action? click = null, params MenuFlyoutItem[] items)
        : base(text, click)
    {
        Items = items;
    }

    public IReadOnlyList<MenuFlyoutItem> Items { get; set; }

    /// <summary>Text of the chevron entry that opens the submenu.</summary>
    public string MoreText { get; set; } = "更多选项";
}
