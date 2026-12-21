namespace AwA.FluentUI.Gallery;

// Store catalog identities only. Search text, demo input and generated code stay in memory.
internal sealed class GalleryHistory
{
    const int RecentLimit = 6;
    readonly string _path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "AwA.FluentUI.Gallery", "history.txt");
    public List<GalleryEntry> Favorites { get; } = [];
    public List<GalleryEntry> Recent { get; } = [];

    public GalleryHistory()
    {
        try
        {
            if (!File.Exists(_path)) return;
            foreach (var line in File.ReadLines(_path))
            {
                var fields = line.Split('\t');
                if (fields.Length != 3) continue;
                var entries = fields[0] switch { "favorite" => Favorites, "recent" when Recent.Count < RecentLimit => Recent, _ => null };
                if (entries == null) continue;
                var item = GalleryCatalog.All.FirstOrDefault(e => e.Category == fields[1] && e.Name == fields[2]);
                if (item != null && !entries.Contains(item)) entries.Add(item);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* Use session history only. */ }
    }

    public void Visit(GalleryEntry item)
    {
        if (Recent.FirstOrDefault() == item) return;
        Recent.Remove(item);
        Recent.Insert(0, item);
        if (Recent.Count > RecentLimit) Recent.RemoveAt(RecentLimit);
        Save();
    }

    public void Toggle(GalleryEntry item)
    {
        if (!Favorites.Remove(item)) Favorites.Insert(0, item);
        Save();
    }

    public void ClearRecent()
    {
        if (Recent.Count == 0) return;
        Recent.Clear();
        Save();
    }

    public void ClearFavorites()
    {
        if (Favorites.Count == 0) return;
        Favorites.Clear();
        Save();
    }

    void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllLines(_path, Favorites.Select(e => $"favorite\t{e.Category}\t{e.Name}")
                .Concat(Recent.Select(e => $"recent\t{e.Category}\t{e.Name}")));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* Read-only profile. */ }
    }
}
