using AwAUI.UI;
using UI = AwAUI.UI;

namespace AwA.FluentUI.Docs;

/// <summary>
/// Paged reference browser. Rendering all 315 entries at once costs a full-tree layout on every scroll
/// frame, which is unusable in the interpreter; one page of 60 entries keeps scrolling responsive.
/// </summary>
internal sealed partial class DocsControlsBrowser : UI.Component
{
    public const int PageSize = 30;

    readonly UI.State<int> _page = new(0);
    readonly string _filter;
    readonly Action<DocsApp.Doc, string?> _go;

    public DocsControlsBrowser(string filter, Action<DocsApp.Doc, string?> go)
    {
        _filter = filter;
        _go = go;
    }

    protected override UI.Node Build()
    {
        var query = _filter.Trim();
        var matches = DocsCatalog.Controls
            .Where(c => query.Length == 0
                || c.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
                || c.Category.Contains(query, StringComparison.OrdinalIgnoreCase))
            .OrderBy(c => Array.IndexOf(DocsCatalog.Categories, c.Category))
            .ThenBy(c => c.Name, StringComparer.Ordinal)
            .ToArray();

        var pages = Math.Max(1, (matches.Length + PageSize - 1) / PageSize);
        var page = Math.Clamp(_page.Peek(), 0, pages - 1);
        var slice = matches.Skip(page * PageSize).Take(PageSize).ToArray();

        var sections = new NodeList();
        foreach (var group in slice.GroupBy(c => c.Category))
        {
            sections.Add(new UI.Text($"{group.Key} · {group.Count()}") { Class = "docs-h3" });
            sections.Add(new UI.Div
            {
                Class = "docs-grid",
                Children = [.. group.Select(c => new UI.Button
                {
                    Key = c.Name, Class = "docs-card-link", AriaLabel = c.Name,
                    OnClick = _ => _go(DocsApp.Doc.Control, c.Name),
                    Children = [new UI.Text(c.Name), new UI.Text(c.Kind) { Class = "docs-muted" }]
                })]
            });
        }

        var body = new UI.Div
        {
            Class = "docs-article",
            Children = [
                new UI.Text("控件目录") { Class = "docs-h1" },
                new UI.Text(matches.Length == 0
                        ? $"共 {DocsCatalog.Controls.Count} 个公开类型、{DocsCatalog.Categories.Length} 个分类。"
                        : $"共 {DocsCatalog.Controls.Count} 个公开类型、{DocsCatalog.Categories.Length} 个分类；当前显示第 {page + 1}/{pages} 页（{matches.Length} 个匹配）。")
                    { Class = "docs-lede" },
                query.Length > 0 ? new UI.Text($"筛选：{query}") { Class = "docs-muted" } : null,
                new UI.Div { Children = sections },
                pages > 1 ? Pager(page, pages) : null,
                new UI.Text("提示：控件多时分页渲染，滚动才不会每个滚轮事件都重排整棵树。") { Class = "docs-muted" }
            ]
        };

        return body;
    }

    UI.Div Pager(int page, int pages) => new()
    {
        Class = "docs-demo-row",
        Style = "margin-top:16px",
        Children = [
            new UI.Button("← 上一页")
            {
                Disabled = page == 0,
                OnClick = _ => _page.Value = Math.Max(0, page - 1),
            },
            new UI.Text($"{page + 1} / {pages}") { Class = "docs-chip" },
            new UI.Button("下一页 →")
            {
                Disabled = page >= pages - 1,
                OnClick = _ => _page.Value = Math.Min(pages - 1, page + 1),
            }
        ]
    };
}
