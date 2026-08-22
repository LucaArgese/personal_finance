using PersonalFinance.Infrastructure.Imports;

namespace PersonalFinance.Infrastructure.IntegrationTests;

[TestClass]
public sealed class LocalImportFileStoreTests
{
    [TestMethod]
    public async Task SavePublishesOpaqueCompleteFileAndRepeatedDeleteIsSafe()
    {
        // Scenario: a CSV stream is saved beneath an isolated guarded root; readers see complete bytes under an opaque name and cleanup is safely repeatable.
        await using var directory = TemporaryImportDirectory.Create();
        var store = new LocalImportFileStore(directory.Path);
        var expected = "header,value\r\nexample,42"u8.ToArray();

        var reference = await store.SaveAsync(new MemoryStream(expected), CancellationToken.None);
        using var copy = new MemoryStream();
        await using (var content = await store.OpenReadAsync(reference, CancellationToken.None))
        {
            await content.CopyToAsync(copy);
        }

        Assert.IsTrue(Guid.TryParseExact(System.IO.Path.GetFileNameWithoutExtension(reference), "N", out _));
        CollectionAssert.AreEqual(expected, copy.ToArray());
        Assert.IsEmpty(Directory.GetFiles(directory.Path, "*.uploading"));
        await store.DeleteAsync(reference, CancellationToken.None);
        await store.DeleteAsync(reference, CancellationToken.None);
        Assert.IsEmpty(Directory.GetFiles(directory.Path));
    }

    [TestMethod]
    public async Task ReferencesCannotTraverseRootOrCollideWithUserFilenames()
    {
        // Scenario: hostile and user-controlled path values are supplied; only generated GUID leaf references are accepted and two saves cannot collide.
        await using var directory = TemporaryImportDirectory.Create();
        var store = new LocalImportFileStore(directory.Path);
        var first = await store.SaveAsync(new MemoryStream("one"u8.ToArray()), CancellationToken.None);
        var second = await store.SaveAsync(new MemoryStream("two"u8.ToArray()), CancellationToken.None);

        await Assert.ThrowsExactlyAsync<ArgumentException>(() => store.OpenReadAsync("../statement.csv", CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => store.DeleteAsync("family-statement.csv", CancellationToken.None));
        Assert.AreNotEqual(first, second);
        Assert.HasCount(2, Directory.GetFiles(directory.Path, "*.csv"));
    }

    private sealed class TemporaryImportDirectory : IAsyncDisposable
    {
        private const string RequiredMarker = "PersonalFinance_ImportTest_";
        private TemporaryImportDirectory(string path) => Path = path;
        public string Path { get; }

        public static TemporaryImportDirectory Create()
        {
            var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"{RequiredMarker}{Guid.NewGuid():N}");
            Directory.CreateDirectory(path);
            return new TemporaryImportDirectory(path);
        }

        public ValueTask DisposeAsync()
        {
            var fullPath = System.IO.Path.GetFullPath(Path);
            if (!System.IO.Path.GetFileName(fullPath).StartsWith(RequiredMarker, StringComparison.Ordinal) || !fullPath.StartsWith(System.IO.Path.GetFullPath(System.IO.Path.GetTempPath()), StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Refusing to delete an unguarded import test directory.");
            }
            Directory.Delete(fullPath, recursive: true);
            return ValueTask.CompletedTask;
        }
    }
}
