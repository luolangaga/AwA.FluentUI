using System.Collections.ObjectModel;
using AwAUI.UI;

namespace AwA.FluentUI.Gallery;

internal sealed class BreadcrumbAcceptanceFixture : Component
{
    private sealed record Folder(string Label)
    {
        public override string ToString() => Label;
    }

    private readonly ObservableCollection<Folder> _folders =
        [new("Home"), new("Folder1"), new("Folder2"), new("Folder3")];

    protected override Node Build() => new Div
    {
        Style = "width:376px;",
        Children =
        [
            new BreadcrumbBar
            {
                ItemsSource = _folders,
                ItemTemplate = value => new Text(((Folder)value!).Label),
                ItemClicked = index =>
                {
                    while (_folders.Count > index + 1)
                        _folders.RemoveAt(_folders.Count - 1);
                },
            },
        ],
    };
}
