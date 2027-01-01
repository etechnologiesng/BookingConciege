using BookingConcierge.Domain;
using BookingConcierge.Infrastructure;
using BookingConcierge.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BookingConcierge.Application.Tests;

public class EfBookingStoreTests
{
    [Fact]
    public void InitializationPreservesEditedCompanyAndCatalog()
    {
        using var connection = new SqliteConnection($"Data Source=dashboard-{Guid.NewGuid():N};Mode=Memory;Cache=Shared");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        Guid companyId;
        using (var db = new AppDbContext(options))
        {
            DatabaseInitializer.Initialize(db);
            var company = db.Companies.Single(item => item.Name == "Tidy & Co.");
            companyId = company.Id;
            var extra = new Service(Guid.CreateVersion7(), "Custom service", "Custom work", 45, 60, [], []);
            db.Entry(company).CurrentValues.SetValues(company with
            {
                Name = "Updated company",
                Services = [.. company.Services, extra]
            });
            db.SaveChanges();
        }

        using (var db = new AppDbContext(options))
        {
            DatabaseInitializer.Initialize(db);
            var company = db.Companies.Single(item => item.Id == companyId);
            Assert.Equal("Updated company", company.Name);
            Assert.Contains(company.Services, service => service.Name == "Custom service");
            Assert.Equal(5, db.Companies.Count());
        }
    }

    [Fact]
    public void InitializationAddsGroomingBusinessToExistingCatalogAndListsItFirst()
    {
        using var connection = new SqliteConnection($"Data Source=grooming-{Guid.NewGuid():N};Mode=Memory;Cache=Shared");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        var seeds = DemoCompanySeedData.Create();

        using (var db = new AppDbContext(options))
        {
            db.Database.EnsureCreated();
            db.Companies.AddRange(seeds.Skip(1));
            db.SaveChanges();
            DatabaseInitializer.Initialize(db);
            DatabaseInitializer.Initialize(db);

            var companies = new EfBookingStore(db).GetCompanies();
            Assert.Equal("Paws & Polish Grooming", companies[0].Name);
            Assert.Equal(5, companies.Length);
        }
    }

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
