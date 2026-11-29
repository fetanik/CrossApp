using System.Text;
using System.Text.Json;
using Core.Abstractions;
using Core.Domain;
using Core.Dto;
using Core.Exceptions;
using Core.Storage;

namespace Cli;

public static class CatalogCommands
{
    public static int Export(ILibraryStore store, string path, string format)
    {
        ArgumentNullException.ThrowIfNull(store);

        LibraryStateDto state = LibraryStateMapping.Capture(
            store.ListCopies(),
            store.ListLoans());

        ILibraryStateFormat writer = LibraryStateFormats.For(format);
        AtomicFileWriter.WriteAllText(path, writer.Write(state));

        Console.WriteLine($"Експортовано до: {path}");
        Console.WriteLine($"Примірників: {state.Copies.Count}");
        Console.WriteLine($"Видач: {state.Loans.Count}");
        Console.WriteLine($"Формат: {format}");
        return 0;
    }

    public static int Import(string path, string format)
    {
        if (!File.Exists(path))
        {
            Console.WriteLine($"Файл не знайдено: {path}");
            return 1;
        }

        try
        {
            string content = File.ReadAllText(path, Encoding.UTF8);
            LibraryStateDto state = LibraryStateFormats.For(format).Read(content);
            (IReadOnlyList<BookCopy> copies, IReadOnlyList<Loan> loans) =
                LibraryStateMapping.Materialize(state);

            Console.WriteLine($"Імпортовано з: {path}");
            Console.WriteLine($"Примірників: {copies.Count}");
            Console.WriteLine($"Видач: {loans.Count}");

            if (copies.Count > 0)
            {
                Console.WriteLine($"Приклад: {copies[0].Title}");
            }

            return 0;
        }
        catch (JsonException ex)
        {
            Console.WriteLine($"Помилка читання JSON: {ex.Message}");
            return 1;
        }
        catch (FormatException ex)
        {
            Console.WriteLine($"Помилка читання CSV: {ex.Message}");
            return 1;
        }
        catch (Exception ex) when (ex is DomainException or ArgumentException or InvalidOperationException)
        {
            Console.WriteLine($"Дані відхилено: {ex.Message}");
            return 1;
        }
    }
}
