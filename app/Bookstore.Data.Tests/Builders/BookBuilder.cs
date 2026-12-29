using Bookstore.Domain.Books;

namespace Bookstore.Data.Tests.Builders;

// Defaults point at ids seeded by ApplicationDbContext (Publisher 15, BookType 1, Genre 8, Condition 4).
public class BookBuilder
{
    private string name = "test";
    private string author = "author";
    private string isbn = "12345678";
    private int publisherId = 15;
    private int bookTypeId = 1;
    private int genreId = 8;
    private int conditionId = 4;
    private decimal price = 5;
    private int quantity = 6;
    private int? year = 2000;
    private string? summary = "book summary";
    private string? coverImageUrl = "http://cover.dummy";

    public Book Build() => new(name, author, isbn, publisherId, bookTypeId, genreId, conditionId, price, quantity,
        year, summary, coverImageUrl);

    public BookBuilder WithName(string value) { name = value; return this; }
    public BookBuilder WithAuthor(string value) { author = value; return this; }
    public BookBuilder WithIsbn(string value) { isbn = value; return this; }
    public BookBuilder WithPublisherId(int value) { publisherId = value; return this; }
    public BookBuilder WithBookTypeId(int value) { bookTypeId = value; return this; }
    public BookBuilder WithGenreId(int value) { genreId = value; return this; }
    public BookBuilder WithConditionId(int value) { conditionId = value; return this; }
    public BookBuilder WithPrice(decimal value) { price = value; return this; }
    public BookBuilder WithQuantity(int value) { quantity = value; return this; }
    public BookBuilder WithYear(int? value) { year = value; return this; }
    public BookBuilder WithSummary(string? value) { summary = value; return this; }
    public BookBuilder WithCoverImageUrl(string? value) { coverImageUrl = value; return this; }
}
