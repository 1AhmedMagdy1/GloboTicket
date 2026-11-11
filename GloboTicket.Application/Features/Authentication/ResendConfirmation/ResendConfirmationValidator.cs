using FluentValidation;

namespace GloboTicket.Application.Features.Authentication.ResendConfirmation;

public sealed class ResendConfirmationValidator : AbstractValidator<ResendConfirmationCommand>
{
    public ResendConfirmationValidator() => RuleFor(x => x.Email).NotEmpty().EmailAddress();
}
