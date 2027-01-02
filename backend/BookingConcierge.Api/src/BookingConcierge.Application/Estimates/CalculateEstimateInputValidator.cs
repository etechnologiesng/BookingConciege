using System.Globalization;
using BookingConcierge.Domain;
using FluentValidation;

namespace BookingConcierge.Application.Estimates;

public sealed class CalculateEstimateInputValidator : AbstractValidator<CalculateEstimateInput>
{
    public CalculateEstimateInputValidator(Company company)
    {
        RuleFor(input => input.ServiceId)
            .NotEqual(Guid.Empty)
            .Must(serviceId => company.Services.Any(service => service.Id == serviceId))
            .WithMessage("Choose a service offered by this company.");

        RuleFor(input => input.CustomerName)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(input => input.CustomerEmail)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(320);

        RuleFor(input => input.Answers)
            .NotNull()
            .Custom((answers, context) =>
            {
                var service = company.Services.FirstOrDefault(item => item.Id == context.InstanceToValidate.ServiceId);
                if (service is null || answers is null) return;

                foreach (var answer in answers.Keys.Where(key => service.Questions.All(question => question.Id != key)))
                    context.AddFailure($"Answers[{answer}]", "This answer does not belong to the selected service.");

                foreach (var question in service.Questions)
                {
                    if (!answers.TryGetValue(question.Id, out var value) || string.IsNullOrWhiteSpace(value))
                    {
                        if (question.Required)
                            context.AddFailure($"Answers[{question.Id}]", $"Please answer: {question.Prompt}");
                        continue;
                    }

                    if (question.Type == "number" &&
                        (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var number) ||
                         (question.Min is not null && number < question.Min) ||
                         (question.Max is not null && number > question.Max)))
                    {
                        context.AddFailure($"Answers[{question.Id}]", $"Enter a number between {question.Min} and {question.Max}.");
                    }
                    else if (question.Type == "select" &&
                             question.Options.All(option => !option.Value.Equals(value, StringComparison.OrdinalIgnoreCase)))
                    {
                        context.AddFailure($"Answers[{question.Id}]", $"Choose one of the listed options for: {question.Prompt}");
                    }
                }
            });
    }
}
