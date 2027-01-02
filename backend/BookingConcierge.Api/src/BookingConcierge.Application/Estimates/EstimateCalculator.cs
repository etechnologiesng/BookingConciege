using BookingConcierge.Domain;

namespace BookingConcierge.Application.Estimates;

public static class EstimateCalculator
{
    public static Estimate Calculate(Company company, CalculateEstimateInput input)
    {
        var service = company.Services.Single(item => item.Id == input.ServiceId);
        var items = new List<LineItem> { new("Base service", service.BasePrice) };
        foreach (var question in service.Questions)
        {
            if (!input.Answers.TryGetValue(question.Id, out var answer) || string.IsNullOrWhiteSpace(answer))
                continue;

            if (question.Type == "number")
            {
                var value = decimal.Parse(answer, System.Globalization.NumberStyles.Number,
                    System.Globalization.CultureInfo.InvariantCulture);
                items.Add(new($"{answer} × {question.Id}", value * question.PricePerUnit));
            }
            else if (question.Type == "select")
            {
                var option = question.Options.Single(item => item.Value.Equals(answer, StringComparison.OrdinalIgnoreCase));
                items.Add(new($"{question.Id}: {option.Label}", option.PriceAdjustment));
            }
            else
            {
                items.Add(new($"{question.Id}: {answer}", 0));
            }
        }

        return new(service.Id, service.Name, new(input.Answers, StringComparer.OrdinalIgnoreCase),
            items.ToArray(), items.Sum(item => item.Amount), input.CustomerName.Trim(), input.CustomerEmail.Trim());
    }
}
