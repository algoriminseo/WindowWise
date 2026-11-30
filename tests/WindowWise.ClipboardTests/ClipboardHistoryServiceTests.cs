using WindowWise.Services;

namespace WindowWise.ClipboardTests;

public sealed class ClipboardHistoryServiceTests : IDisposable
{
    private readonly DirectoryInfo _tempDirectory =
        Directory.CreateTempSubdirectory("WindowWise.ClipboardTests-");

    [Fact]
    public void Add_SameTextTwice_StoresOneItem()
    {
        var history = OpenHistory();

        history.Add("Hello World");
        history.Add("Hello World");

        Assert.Equal("Hello World", Assert.Single(history.Items).Content);
        Assert.Equal("Hello World", Assert.Single(OpenHistory().Items).Content);
    }

    [Fact]
    public void Search_ReturnsOnlyMatchingItems()
    {
        var history = OpenHistory();
        history.Add("extra food");
        history.Add("reserved food");

        history.Search("extra");

        Assert.Equal("extra food", Assert.Single(history.FilteredItems).Content);
    }

    [Fact]
    public void Clear_PreservesFavoriteAfterReload()
    {
        var history = OpenHistory();
        history.Add("keep this");
        history.ToggleFavorite(Assert.Single(history.Items).Id);
        history.Add("remove this");

        history.Clear();

        Assert.Equal("keep this", Assert.Single(history.Items).Content);

        var reloadedItem = Assert.Single(OpenHistory().Items);
        Assert.Equal("keep this", reloadedItem.Content);
        Assert.True(reloadedItem.IsFavorite);
    }

    private ClipboardHistoryService OpenHistory()
    {
        var dbPath = Path.Combine(_tempDirectory.FullName, "history.db");
        return new ClipboardHistoryService(new ClipboardHistoryRepository(dbPath, pooling: false));
    }

    public void Dispose()
    {
        _tempDirectory.Delete(recursive: true);
    }
}
