using Microsoft.EntityFrameworkCore;

namespace BookingConcierge.Infrastructure;

public static class DatabaseInitializer
{
    public static void Initialize(AppDbContext db)
    {
        var databasePath = db.Database.GetDbConnection().DataSource;
        if (!string.IsNullOrEmpty(databasePath))
        {
            var directory = Path.GetDirectoryName(Path.GetFullPath(databasePath));
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        }
        db.Database.EnsureCreated();

        EnsureCompanyContentColumns(db);
        EnsureConversationAccessColumn(db);

        if (!db.Companies.Any())
        {
            db.Companies.AddRange(DemoCompanySeedData.Create());
            db.SaveChanges();
        }
        else
        {
            var existingNames = db.Companies.Select(company => company.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var additions = DemoCompanySeedData.CreateAdditions()
                .Where(company => !existingNames.Contains(company.Name))
                .ToArray();
            if (additions.Length > 0)
            {
                db.Companies.AddRange(additions);
                db.SaveChanges();
            }

            // Add new demo questions to existing demo services without replacing
            // questions, prices, or descriptions that may have been customized.
            var seededCompanies = DemoCompanySeedData.Create();
            foreach (var existingCompany in db.Companies.ToList())
            {
                var seededCompany = seededCompanies.SingleOrDefault(item =>
                    item.Name.Equals(existingCompany.Name, StringComparison.OrdinalIgnoreCase));
                if (seededCompany is null) continue;

                var updatedServices = existingCompany.Services.Select(existingService =>
                {
                    var seededService = seededCompany.Services.SingleOrDefault(item =>
                        item.Name.Equals(existingService.Name, StringComparison.OrdinalIgnoreCase));
                    if (seededService is null) return existingService;

                    var questionDefinitionChanged = false;
                    var adjustedExistingQuestions = existingService.Questions.Select(existingQuestion =>
                    {
                        var seededQuestion = seededService.Questions.SingleOrDefault(question =>
                            question.Id.Equals(existingQuestion.Id, StringComparison.OrdinalIgnoreCase));
                        // Carry the seeded dog-size multiplier into an older demo database
                        // only when its option pricing still matches the seeded definition.
                        if (seededQuestion?.AdjustmentMultiplierQuestionId is not null &&
                            existingQuestion.Type == seededQuestion.Type &&
                            existingQuestion.Options.SequenceEqual(seededQuestion.Options))
                        {
                            questionDefinitionChanged |= existingQuestion.AdjustmentMultiplierQuestionId !=
                                seededQuestion.AdjustmentMultiplierQuestionId;
                            return existingQuestion with
                            {
                                AdjustmentMultiplierQuestionId = seededQuestion.AdjustmentMultiplierQuestionId
                            };
                        }
                        return existingQuestion;
                    }).ToArray();

                    var knownIds = adjustedExistingQuestions.Select(question => question.Id)
                        .ToHashSet(StringComparer.OrdinalIgnoreCase);
                    var missingQuestions = seededService.Questions.Where(question => !knownIds.Contains(question.Id)).ToArray();
                    if (!questionDefinitionChanged && missingQuestions.Length == 0) return existingService;
                    return existingService with { Questions = [.. adjustedExistingQuestions, .. missingQuestions] };
                }).ToArray();

                if (updatedServices.Where((service, index) => !ReferenceEquals(service, existingCompany.Services[index])).Any())
                    db.Entry(existingCompany).CurrentValues.SetValues(existingCompany with { Services = updatedServices });
            }

            db.SaveChanges();
        }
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
