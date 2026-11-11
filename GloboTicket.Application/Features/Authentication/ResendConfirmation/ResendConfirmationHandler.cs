using FluentValidation;
using GloboTicket.Application.Common;
using GloboTicket.Application.Contracts.Persistence;
using GloboTicket.Application.Contracts.Services;
using MediatR;

namespace GloboTicket.Application.Features.Authentication.ResendConfirmation;

public sealed class ResendConfirmationHandler : IRequestHandler<ResendConfirmationCommand, Result<bool>>
{
    private const string GenericResponse = "If the account is eligible, an email will be sent shortly.";
    private readonly IAuthService _authService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<ResendConfirmationCommand> _validator;

    public ResendConfirmationHandler(IAuthService authService, IUnitOfWork unitOfWork, IValidator<ResendConfirmationCommand> validator)
    {
        _authService = authService;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<Result<bool>> Handle(ResendConfirmationCommand request, CancellationToken cancellationToken)
    {
        if (!_validator.Validate(request).IsValid)
            return Result<bool>.Success(true, ResultType.Accepted, GenericResponse);

        var result = await UnitOfWorkTransaction.ExecuteAsync(
            _unitOfWork,
            () => _authService.RequestEmailConfirmationAsync(request.Email, cancellationToken),
            cancellationToken);
        return result.IsSuccess ? Result<bool>.Success(true, ResultType.Accepted, GenericResponse) : result;
    }
}
