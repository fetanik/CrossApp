using Core.Domain;
using Core.Exceptions;
using Core.Services;
using Core.Storage;

namespace Core.Tests;

public class BookRemovalTests
{
    [Fact]
    public void AddBook_DuplicateId_ThrowsDomainException()
    {
        var service = new LendingService(new InMemoryLibraryStore());

        service.AddBook("9786170000101", "Кобзар", 1840, "Тарас Шевченко", "demo-copy");

        DomainException ex = Assert.Throws<DomainException>(() =>
            service.AddBook("9786170000102", "Інша", 2001, "Автор", "demo-copy"));

        Assert.Contains("уже існує", ex.Message);
        Assert.Single(service.AllBooks());
    }

    [Fact]
    public void RemoveBook_IssuedCopy_ThrowsDomainExceptionAndKeepsCopy()
    {
        var store = new InMemoryLibraryStore();
        var service = new LendingService(store);
        BookCopy copy = service.AddBook("9786170000999", "Видана", 2001, "Автор");
        service.IssueCopy(copy.Id, "R-001");

        DomainException ex = Assert.Throws<DomainException>(() => service.RemoveBook(copy.Id));

        Assert.Contains("не можна видалити", ex.Message);
        Assert.NotNull(store.GetCopyById(copy.Id));
        Assert.True(store.GetCopyById(copy.Id)!.IsIssued);
    }

    [Fact]
    public void RemoveBook_AvailableCopy_RemovesIt()
    {
        var store = new InMemoryLibraryStore();
        var service = new LendingService(store);
        BookCopy copy = service.AddBook("9786170000888", "Вільна", 1999, "Автор");

        bool removed = service.RemoveBook(copy.Id);

        Assert.True(removed);
        Assert.Null(store.GetCopyById(copy.Id));
        Assert.False(service.RemoveBook(copy.Id));
    }
}
