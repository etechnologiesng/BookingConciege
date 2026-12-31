using BookingConcierge.Domain;
using BookingConcierge.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BookingConcierge.Application.Tests;

public class EfBookingStoreTests
{
    [Fact]
    public void SaveInsertsNewConversationsAndUpdatesOnlyTheMatchingCompany()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        var id = Guid.CreateVersion7();
        var firstCompany = Guid.CreateVersion7();
        var secondCompany = Guid.CreateVersion7();

        using (var db = new AppDbContext(options))
        {
            db.Database.EnsureCreated();
            var store = new EfBookingStore(db);
            store.Save(new Conversation
            {
                Id = id, CompanyId = firstCompany, Messages = [new("assistant", "First company greeting")]
            });
            store.Save(new Conversation
            {
                Id = id, CompanyId = secondCompany, Messages = [new("assistant", "Second company greeting")]
            });
        }

        using (var db = new AppDbContext(options))
        {
            var store = new EfBookingStore(db);
            var conversation = store.Load(firstCompany, id);
            conversation.Messages.Add(new("user", "I'd like an estimate."));
            store.Save(conversation);
        }

        using (var db = new AppDbContext(options))
        {
            var store = new EfBookingStore(db);
            Assert.Equal(2, db.Conversations.Count());
            Assert.Equal("I'd like an estimate.", store.Load(firstCompany, id).Messages[1].Text);
            Assert.Equal("Second company greeting", Assert.Single(store.Load(secondCompany, id).Messages).Text);
        }
    }
}
