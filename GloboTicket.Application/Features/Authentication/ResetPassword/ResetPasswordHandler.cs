using FluentValidation;
using GloboTicket.Application.Common;
using GloboTicket.Application.Contracts.Persistence;
using GloboTicket.Application.Contracts.Services;
using MediatR;

namespace GloboTicket.Application.Features.Authentication.ResetPassword;

public sealed class ResetPasswordHandler : IRequestHandler<ResetPasswordCommand, Result<bool>>
{
    private const string InvalidTokenMessage = "The password reset link is invalid or has expired.";
    private readonly IAuthService _authService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<ResetPasswordCommand> _validator;

    public ResetPasswordHandler(IAuthService authService, IUnitOfWork unitOfWork, IValidator<ResetPasswordCommand> validator)
    {
        _authService = authService;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public Task<Result<bool>> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        if (!_validator.Validate(request).IsValid)
            return Task.FromResult(Result<bool>.Failure(false, ResultType.Validation, InvalidTokenMessage));

        return UnitOfWorkTransaction.ExecuteAsync(
            _unitOfWork,
            () => _authService.ResetPasswordAsync(request.Email, request.Token, request.NewPassword, cancellationToken),
            cancellationToken);
    }
}
