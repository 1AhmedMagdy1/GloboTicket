using GloboTicket.Application.Common;
using MediatR;

namespace GloboTicket.Application.Features.Authentication.ResetPassword;

public sealed record ResetPasswordCommand : IRequest<Result<bool>>
{
    public string Email { get; init; } = string.Empty;
    public string Token { get; init; } = string.Empty;
    public string NewPassword { get; init; } = string.Empty;
}
