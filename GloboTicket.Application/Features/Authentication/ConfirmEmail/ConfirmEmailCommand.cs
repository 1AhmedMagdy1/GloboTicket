using GloboTicket.Application.Common;
using MediatR;

namespace GloboTicket.Application.Features.Authentication.ConfirmEmail;

public sealed record ConfirmEmailCommand : IRequest<Result<bool>>
{
    public string Email { get; init; } = string.Empty;
    public string Token { get; init; } = string.Empty;
}
