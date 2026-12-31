using Microsoft.EntityFrameworkCore;

namespace BookingConcierge.Infrastructure;

public static class DatabaseInitializer
{
    public static void Initialize(AppDbContext db)
    {
        var databasePath = db.Database.GetDbConnection().DataSource;
        var directory = Path.GetDirectoryName(Path.GetFullPath(databasePath));
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        db.Database.EnsureCreated();

        EnsureCompanyContentColumns(db);
        EnsureConversationAccessColumn(db);

        var seededCompanies = DemoCompanySeedData.Create();
        var existingCompanies = db.Companies.ToArray();
        foreach (var seed in seededCompanies)
        {
            var existing = existingCompanies.FirstOrDefault(company => company.Name == seed.Name);
            if (existing is null)
            {
                db.Companies.Add(seed);
                continue;
            }

            var services = seed.Services.Select(service =>
            {
                var existingService = existing.Services.FirstOrDefault(item => item.Name == service.Name);
                return existingService is null ? service : service with { Id = existingService.Id };
            }).ToArray();
            db.Entry(existing).CurrentValues.SetValues(seed with { Id = existing.Id, Services = services });
        }
        db.SaveChanges();
    }

    private static void EnsureConversationAccessColumn(AppDbContext db)
    {
        var connection = db.Database.GetDbConnection();
        var wasOpen = connection.State == System.Data.ConnectionState.Open;
        if (!wasOpen) db.Database.OpenConnection();
        try
        {
            using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA table_info('Conversations')";
            using var reader = command.ExecuteReader();
            var hasOwnerTokenHash = false;
            while (reader.Read())
                if (string.Equals(reader.GetString(1), "OwnerTokenHash", StringComparison.OrdinalIgnoreCase))
                    hasOwnerTokenHash = true;
            reader.Close();

            if (!hasOwnerTokenHash)
                db.Database.ExecuteSqlRaw("ALTER TABLE Conversations ADD COLUMN OwnerTokenHash TEXT NOT NULL DEFAULT ''");
        }
        finally
        {
            if (!wasOpen) db.Database.CloseConnection();
        }
    }

    private static void EnsureCompanyContentColumns(AppDbContext db)
    {
        var connection = db.Database.GetDbConnection();
        var wasOpen = connection.State == System.Data.ConnectionState.Open;
        if (!wasOpen) db.Database.OpenConnection();
        try
        {
            using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA table_info('Companies')";
            using var reader = command.ExecuteReader();
            var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            while (reader.Read()) columns.Add(reader.GetString(1));
            reader.Close();

            if (!columns.Contains("Description"))
                db.Database.ExecuteSqlRaw("ALTER TABLE Companies ADD COLUMN Description TEXT NOT NULL DEFAULT ''");
            if (!columns.Contains("WorkingHours"))
                db.Database.ExecuteSqlRaw("ALTER TABLE Companies ADD COLUMN WorkingHours TEXT NOT NULL DEFAULT '[]'");
            if (!columns.Contains("Policies"))
                db.Database.ExecuteSqlRaw("ALTER TABLE Companies ADD COLUMN Policies TEXT NOT NULL DEFAULT '[]'");
        }
        finally
        {
            if (!wasOpen) db.Database.CloseConnection();
        }
    }
}
