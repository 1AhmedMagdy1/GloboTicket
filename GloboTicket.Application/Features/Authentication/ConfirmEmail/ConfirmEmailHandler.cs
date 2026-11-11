using FluentValidation;
using GloboTicket.Application.Common;
using GloboTicket.Application.Contracts.Persistence;
using GloboTicket.Application.Contracts.Services;
using MediatR;

namespace GloboTicket.Application.Features.Authentication.ConfirmEmail;

public sealed class ConfirmEmailHandler : IRequestHandler<ConfirmEmailCommand, Result<bool>>
{
    private const string InvalidTokenMessage = "The confirmation link is invalid or has expired.";
    private readonly IAuthService _authService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<ConfirmEmailCommand> _validator;

    public ConfirmEmailHandler(IAuthService authService, IUnitOfWork unitOfWork, IValidator<ConfirmEmailCommand> validator)
    {
        _authService = authService;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<Result<bool>> Handle(ConfirmEmailCommand request, CancellationToken cancellationToken)
    {
        if (!_validator.Validate(request).IsValid)
            return Result<bool>.Failure(false, ResultType.Validation, InvalidTokenMessage);

        return await UnitOfWorkTransaction.ExecuteAsync(
            _unitOfWork,
            () => _authService.ConfirmEmailAsync(request.Email, request.Token, cancellationToken),
            cancellationToken);
    }
}
