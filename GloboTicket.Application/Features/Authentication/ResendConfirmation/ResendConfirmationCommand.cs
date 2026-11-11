using GloboTicket.Application.Common;
using MediatR;

namespace GloboTicket.Application.Features.Authentication.ResendConfirmation;

public sealed record ResendConfirmationCommand : IRequest<Result<bool>>
{
    public string Email { get; init; } = string.Empty;
}
