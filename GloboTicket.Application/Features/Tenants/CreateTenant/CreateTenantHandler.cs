using Dapper;
using FluentValidation;
using GloboTicket.Application.Common;
using GloboTicket.Application.Contracts.Persistence;
using GloboTicket.Application.ExtensionMethods;
using GloboTicket.Application.Features.Tenants.createTenant;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace GloboTicket.Application.Features.Tenants.CreateTenant
{
    public class CreateTenantHandler(IValidator<CreateTenantCommand> validator
        , ITenantRepository tenantRepository
        , IUserRepository userRepository,
        IUnitOfWork unitOfWork
        ) : IRequestHandler<CreateTenantCommand, Result<bool>>
    {
        public async Task<Result<bool>> Handle(CreateTenantCommand request, CancellationToken cancellationToken)
        {
            var InputValidationResult = await validator.ValidateAsync(request);
            if (!InputValidationResult.IsValid)
            {
                var error = InputValidationResult.Errors?.FirstOrDefault()?.ToErrorResult();
                return Result<bool>.ValidationError(error!);
            }

            if (!await tenantRepository.IsTenantUnique(request.Name, request.ContactEmail, request.ContactPhone, cancellationToken))
            {
                return Result<bool>.Conflict("Tenant with the same name, email, or phone number already exists.");
            }
            if (await userRepository.ExistsByEmailAsync(request.ContactEmail, cancellationToken))
            {
                return Result<bool>.Conflict("User with the same Admin email already exists.");
            }
            await unitOfWork.BeginTransactionAsync(cancellationToken);
            var tenant = new Domain.Entities.Tenant
            {
                Name = request.Name,
                Description = request.Description,
                LogoID = request.LogoID,
                ContactPhone = request.ContactPhone,
                ContactEmail = request.ContactEmail
            };
            tenantRepository.CreateTenant(tenant);
            await unitOfWork.SaveChangesAsync(cancellationToken);
         var UserCreataionresult=   await userRepository.AddUserAsync(request.AdminFirstName, request.AdminLastName, request.AdminEmail, request.Password, tenant.ID,request.AdminProfileID ,cancellationToken);
            //await QueueConfirmationEmailAsync(user, cancellationToken);
            if(!UserCreataionresult.IsSuccess)
            {
                await unitOfWork.RollbackTransactionAsync(cancellationToken);
                return UserCreataionresult;
            }
            await unitOfWork.CommitTransactionAsync(cancellationToken);
            return Result<bool>.Success(true, ResultType.Created, "");
        }
    }
}
