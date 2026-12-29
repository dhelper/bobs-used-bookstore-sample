using Bookstore.Domain.Customers;

namespace Bookstore.Data.Tests.Builders;

public class CustomerBuilder
{
    private string sub = "sub-1";
    private string? username = "user";
    private string? firstName = "Jane";
    private string? lastName = "Doe";
    private string? email = "jane@example.com";

    public Customer Build() => new(sub)
    {
        Username = username,
        FirstName = firstName,
        LastName = lastName,
        Email = email
    };

    public CustomerBuilder WithSub(string value) { sub = value; return this; }
    public CustomerBuilder WithUsername(string? value) { username = value; return this; }
    public CustomerBuilder WithFirstName(string? value) { firstName = value; return this; }
    public CustomerBuilder WithLastName(string? value) { lastName = value; return this; }
    public CustomerBuilder WithEmail(string? value) { email = value; return this; }
}
