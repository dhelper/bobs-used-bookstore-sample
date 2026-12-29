using Bookstore.Data.Tests.Builders;
using Bookstore.Domain.ReferenceData;
using Microsoft.EntityFrameworkCore;

namespace Bookstore.Data.Tests;

public class ApplicationDbContextTests : SqliteTestBase
{
    [Fact]
    public void SeedData_ContainsReferenceDataOfEveryType()
    {
        using var context = NewContext();

        var types = context.ReferenceData.Select(x => x.DataType).Distinct().ToList();

        Assert.Equal(Enum.GetValues<ReferenceDataType>().Length, types.Count);
    }

    [Fact]
    public void SavedBook_CanBeReadBackWithItsLookups()
    {
        var book = new BookBuilder().WithName("Dune").WithAuthor("Herbert").WithPrice(9.99m).Build();
        using (var context = NewContext())
        {
            context.Book.Add(book);
            context.SaveChanges();
        }

        using var readContext = NewContext();
        var saved = readContext.Book
            .Include(x => x.Publisher).Include(x => x.BookType).Include(x => x.Genre).Include(x => x.Condition)
            .Single(x => x.Id == book.Id);

        Assert.Equal("Dune", saved.Name);
        Assert.Equal("Herbert", saved.Author);
        Assert.Equal("Arcadia Books", saved.Publisher.Text);
        Assert.Equal("Hardcover", saved.BookType.Text);
        Assert.Equal("Biographies", saved.Genre.Text);
        Assert.Equal("New", saved.Condition.Text);
    }

    [Fact]
    public void SavedBook_PreservesOptionalFieldsAndStock()
    {
        var book = new BookBuilder().WithYear(null).WithSummary(null).WithCoverImageUrl(null).WithQuantity(0).Build();
        using (var context = NewContext())
        {
            context.Book.Add(book);
            context.SaveChanges();
        }

        using var readContext = NewContext();
        var saved = readContext.Book.Single(x => x.Id == book.Id);

        Assert.Null(saved.Year);
        Assert.Null(saved.Summary);
        Assert.Null(saved.CoverImageUrl);
        Assert.False(saved.IsInStock);
    }

    [Fact]
    public void SavingBook_WithUnknownPublisher_ViolatesForeignKey()
    {
        using var context = NewContext();
        context.Book.Add(new BookBuilder().WithPublisherId(9999).Build());

        Assert.Throws<DbUpdateException>(() => context.SaveChanges());
    }

    [Fact]
    public void DeletingReferenceData_UsedByBook_IsRestricted()
    {
        using (var context = NewContext())
        {
            context.Book.Add(new BookBuilder().WithPublisherId(15).Build());
            context.SaveChanges();
        }

        using var deleteContext = NewContext();
        var publisher = deleteContext.ReferenceData.Single(x => x.Id == 15);
        deleteContext.ReferenceData.Remove(publisher);

        Assert.Throws<DbUpdateException>(() => deleteContext.SaveChanges());
    }

    [Fact]
    public void ReducingStock_IsPersisted()
    {
        var book = new BookBuilder().WithQuantity(3).Build();
        using (var context = NewContext())
        {
            context.Book.Add(book);
            context.SaveChanges();
        }

        using (var updateContext = NewContext())
        {
            updateContext.Book.Single(x => x.Id == book.Id).ReduceStockLevel(10);
            updateContext.SaveChanges();
        }

        using var readContext = NewContext();
        Assert.Equal(0, readContext.Book.Single(x => x.Id == book.Id).Quantity);
    }

    [Fact]
    public void Customer_SubMustBeUnique()
    {
        using var context = NewContext();
        context.Customer.Add(new CustomerBuilder().WithSub("same").Build());
        context.Customer.Add(new CustomerBuilder().WithSub("same").WithUsername("other").Build());

        Assert.Throws<DbUpdateException>(() => context.SaveChanges());
    }

    [Fact]
    public void Customers_WithDifferentSubs_AreSaved()
    {
        using (var context = NewContext())
        {
            context.Customer.Add(new CustomerBuilder().WithSub("a").Build());
            context.Customer.Add(new CustomerBuilder().WithSub("b").WithFirstName("John").Build());
            context.SaveChanges();
        }

        using var readContext = NewContext();
        Assert.Equal(2, readContext.Customer.Count());
        Assert.Equal("John Doe", readContext.Customer.Single(x => x.Sub == "b").FullName);
    }
}
