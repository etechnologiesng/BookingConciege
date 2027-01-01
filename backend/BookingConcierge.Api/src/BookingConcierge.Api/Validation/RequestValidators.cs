using BookingConcierge.Api.Contracts;
using FluentValidation;

namespace BookingConcierge.Api.Validation;

public sealed class SendMessageRequestValidator : AbstractValidator<SendMessageRequest>
{
    public SendMessageRequestValidator()
    {
        RuleFor(request => request.Text)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(text => !string.IsNullOrWhiteSpace(text))
            .WithMessage("Enter a message between 1 and 2,000 characters.")
            .MaximumLength(2000)
            .WithMessage("Enter a message between 1 and 2,000 characters.");
    }
}

public sealed class ConfirmBookingRequestValidator : AbstractValidator<ConfirmBookingRequest>
{
    public ConfirmBookingRequestValidator()
    {
        RuleFor(request => request.ProposalId)
            .NotEqual(Guid.Empty)
            .WithMessage("ProposalId must be a valid GUID.");
    }
}
