using FluentValidation;
using GloboTicket.Application.Common;
using GloboTicket.Application.Contracts.Persistence;
using GloboTicket.Application.Contracts.Services;
using MediatR;

namespace GloboTicket.Application.Features.Authentication.ForgotPassword;

public sealed class ForgotPasswordHandler : IRequestHandler<ForgotPasswordCommand, Result<bool>>
{
    private const string GenericResponse = "If the account is eligible, an email will be sent shortly.";
    private readonly IAuthService _authService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<ForgotPasswordCommand> _validator;

    public ForgotPasswordHandler(IAuthService authService, IUnitOfWork unitOfWork, IValidator<ForgotPasswordCommand> validator)
    {
        _authService = authService;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<Result<bool>> Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
    {
        if (!_validator.Validate(request).IsValid)
            return Result<bool>.Success(true, ResultType.Accepted, GenericResponse);

        var result = await UnitOfWorkTransaction.ExecuteAsync(
            _unitOfWork,
            () => _authService.RequestPasswordResetAsync(request.Email, cancellationToken),
            cancellationToken);
        return result.IsSuccess ? Result<bool>.Success(true, ResultType.Accepted, GenericResponse) : result;
    }
}
