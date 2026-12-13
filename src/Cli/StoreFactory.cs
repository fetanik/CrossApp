using Core;
using Core.Abstractions;
using Core.Domain;
using Core.Storage;

namespace Cli;

public sealed record StoreConfiguration(
    ILibraryStore Store,
    string BaseStoreName,
    bool CacheEnabled,
    string? FilePath);

public static class StoreFactory
{
    public static StoreConfiguration Create(
        string[] args,
        string? filePath = null,
        string? format = null)
    {
        ArgumentNullException.ThrowIfNull(args);

        bool useFile =
            args.Any(
                arg => arg.Equals(
                    "--file",
                    StringComparison.OrdinalIgnoreCase));

        bool useCache =
            args.Any(
                arg => arg.Equals(
                    "--cache",
                    StringComparison.OrdinalIgnoreCase));

        string? dataPath = null;

        ILibraryStore baseStore;

        if (useFile)
        {
            dataPath = string.IsNullOrWhiteSpace(filePath)
                ? Path.Combine(
                    AppContext.BaseDirectory,
                    "data",
                    "library.json")
                : filePath;

            baseStore = new FileLibraryStore(
                dataPath,
                string.IsNullOrWhiteSpace(format) ? "json" : format);
        }
        else
        {
            IReadOnlyList<BookCopy> copies =
                SampleData.Copies();

            baseStore =
                new InMemoryLibraryStore(
                    copies,
                    SampleData.Loans(copies));
        }

        ILibraryStore store =
            useCache
                ? new CachingLibraryStore(
                    baseStore,
                    Console.WriteLine)
                : baseStore;

        return new StoreConfiguration(
            store,
            baseStore.GetType().Name,
            useCache,
            dataPath);
    }
}
