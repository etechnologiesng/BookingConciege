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
                var billableUnits = Math.Max(0, value - question.IncludedUnits);
                var amount = billableUnits * question.PricePerUnit;
                var charge = question.PricePerUnit > 0
                    ? $" ({billableUnits:0.##} x ${question.PricePerUnit:0.00})"
                    : string.Empty;
                items.Add(new($"{question.Prompt}: {answer}{charge}", amount));
            }
            else if (question.Type == "select")
            {
                var option = question.Options.Single(item => item.Value.Equals(answer, StringComparison.OrdinalIgnoreCase));
                var multiplier = question.AdjustmentMultiplierQuestionId is not null &&
                    input.Answers.TryGetValue(question.AdjustmentMultiplierQuestionId, out var multiplierAnswer) &&
                    decimal.TryParse(multiplierAnswer, System.Globalization.NumberStyles.Number,
                        System.Globalization.CultureInfo.InvariantCulture, out var parsedMultiplier)
                    ? parsedMultiplier
                    : 1m;
                var adjustment = option.PriceAdjustment * multiplier;
                var multiplierText = multiplier != 1 && option.PriceAdjustment != 0
                    ? $" ({multiplier:0.##} x ${option.PriceAdjustment:0.00})"
                    : string.Empty;
                items.Add(new($"{question.Prompt}: {option.Label}{multiplierText}", adjustment));
            }
            else
            {
                items.Add(new($"{question.Prompt}: {answer}", 0));
            }
        }

        return new(service.Id, service.Name, new(input.Answers, StringComparer.OrdinalIgnoreCase),
            items.ToArray(), items.Sum(item => item.Amount), input.CustomerName.Trim(), input.CustomerEmail.Trim());
    }
}
