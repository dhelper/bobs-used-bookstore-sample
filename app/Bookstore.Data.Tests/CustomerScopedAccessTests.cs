using Bookstore.Data.Repositories;
using Bookstore.Domain.Addresses;
using Bookstore.Domain.Customers;
using Bookstore.Domain.Offers;
using Bookstore.Domain.Orders;
using Bookstore.Domain.ReferenceData;
using Microsoft.EntityFrameworkCore;

namespace Bookstore.Data.Tests
{
    // Regression tests for the IDOR fix (a6b63ca): repository reads must be scoped to the signed-in customer.
    public class CustomerScopedAccessTests : IDisposable
    {
        private const string AliceSub = "alice-sub";
        private const string BobSub = "bob-sub";

        private readonly ApplicationDbContext dbContext;
        private readonly Order aliceOrder;
        private readonly Address aliceAddress;
        private readonly Offer aliceOffer;

        public CustomerScopedAccessTests()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            dbContext = new ApplicationDbContext(options);

            // Offers need reference data rows; the seed data is not loaded because its rows have no RowVersion.
            dbContext.ReferenceData.AddRange(
                WithRowVersion(new ReferenceDataItem(ReferenceDataType.BookType, "Hardcover") { Id = 1 }),
                WithRowVersion(new ReferenceDataItem(ReferenceDataType.Condition, "New") { Id = 2 }),
                WithRowVersion(new ReferenceDataItem(ReferenceDataType.Genre, "History") { Id = 3 }),
                WithRowVersion(new ReferenceDataItem(ReferenceDataType.Publisher, "Press") { Id = 4 }));

            var alice = WithRowVersion(new Customer(AliceSub));
            var bob = WithRowVersion(new Customer(BobSub));
            dbContext.Customer.AddRange(alice, bob);
            dbContext.SaveChanges();

            aliceAddress = WithRowVersion(new Address(alice, "1 Main St", null, "Town", "ST", "US", "11111"));
            dbContext.Address.Add(aliceAddress);
            dbContext.SaveChanges();

            aliceOrder = WithRowVersion(new Order(alice.Id, aliceAddress.Id));
            dbContext.Orders.Add(aliceOrder);
            aliceOffer = WithRowVersion(new Offer(alice.Id, "Book", "Author", "12345678", 1, 2, 3, 4, 10m));
            dbContext.Offer.Add(aliceOffer);
            dbContext.SaveChanges();
        }

        // The in-memory provider does not generate [Timestamp] values, so set one by hand.
        private static T WithRowVersion<T>(T entity) where T : Bookstore.Domain.Entity
        {
            entity.RowVersion = [1];
            return entity;
        }

        public void Dispose() => dbContext.Dispose();

        [Fact]
        public async Task OrderGetWithDetails_ReturnsOrder_When_CallerOwnsOrder()
        {
            var result = await ((IOrderRepository)new OrderRepository(dbContext)).GetWithDetailsAsync(aliceOrder.Id, AliceSub);

            Assert.NotNull(result);
            Assert.Equal(aliceOrder.Id, result.Id);
        }

        [Fact]
        public async Task OrderGetWithDetails_ReturnsNull_When_CallerDoesNotOwnOrder()
        {
            var result = await ((IOrderRepository)new OrderRepository(dbContext)).GetWithDetailsAsync(aliceOrder.Id, BobSub);

            Assert.Null(result);
        }

        [Fact]
        public async Task OrderGetBySub_ReturnsOnlyOwnersOrder()
        {
            var repository = (IOrderRepository)new OrderRepository(dbContext);

            Assert.NotNull(await repository.GetAsync(aliceOrder.Id, AliceSub));
            Assert.Null(await repository.GetAsync(aliceOrder.Id, BobSub));
        }

        [Fact]
        public async Task OrderListBySub_ReturnsOnlyOwnersOrders()
        {
            var repository = (IOrderRepository)new OrderRepository(dbContext);

            Assert.Single(await repository.ListAsync(AliceSub));
            Assert.Empty(await repository.ListAsync(BobSub));
        }

        [Fact]
        public async Task AddressGet_ReturnsAddress_When_CallerOwnsAddress()
        {
            var result = await ((IAddressRepository)new AddressRepository(dbContext)).GetAsync(AliceSub, aliceAddress.Id);

            Assert.NotNull(result);
            Assert.Equal(aliceAddress.Id, result.Id);
        }

        [Fact]
        public async Task AddressGet_ReturnsNull_When_CallerDoesNotOwnAddress()
        {
            var result = await ((IAddressRepository)new AddressRepository(dbContext)).GetAsync(BobSub, aliceAddress.Id);

            Assert.Null(result);
        }

        [Fact]
        public async Task AddressList_ReturnsOnlyOwnersAddresses()
        {
            var repository = (IAddressRepository)new AddressRepository(dbContext);

            Assert.Single(await repository.ListAsync(AliceSub));
            Assert.Empty(await repository.ListAsync(BobSub));
        }

        [Fact]
        public async Task AddressDelete_DoesNothing_When_CallerDoesNotOwnAddress()
        {
            var repository = (IAddressRepository)new AddressRepository(dbContext);

            await repository.DeleteAsync(BobSub, aliceAddress.Id);

            Assert.True(aliceAddress.IsActive);
        }

        [Fact]
        public async Task AddressDelete_DeactivatesAddress_When_CallerOwnsAddress()
        {
            var repository = (IAddressRepository)new AddressRepository(dbContext);

            await repository.DeleteAsync(AliceSub, aliceAddress.Id);

            Assert.False(aliceAddress.IsActive);
        }

        [Fact]
        public async Task OfferList_ReturnsOnlyOwnersOffers()
        {
            var repository = (IOfferRepository)new OfferRepository(dbContext);

            var own = await repository.ListAsync(AliceSub);

            Assert.Equal(aliceOffer.Id, Assert.Single(own).Id);
            Assert.Empty(await repository.ListAsync(BobSub));
        }
    }
}
