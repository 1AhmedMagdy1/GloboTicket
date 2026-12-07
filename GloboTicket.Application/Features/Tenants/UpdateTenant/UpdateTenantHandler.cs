using FluentValidation;
using GloboTicket.Application.Common;
using GloboTicket.Application.Contracts.Persistence;
using GloboTicket.Application.Contracts.Services;
using GloboTicket.Application.ExtensionMethods;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace GloboTicket.Application.Features.Tenants.UpdateTenant
{
    public class UpdateTenantHandler : IRequestHandler<UpdateTenantCommand, Result<bool>>
    {
        private readonly ITenantRepository tenantRepository;
        private readonly ICurrentUserService currentUserService;
        private  IValidator<UpdateTenantCommand> validator;
        public UpdateTenantHandler(ITenantRepository tenantRepository, ICurrentUserService currentUserService, IValidator<UpdateTenantCommand> validator)
        {
            this.tenantRepository = tenantRepository;
            this.currentUserService = currentUserService;
            this.validator = validator;
        }
        public async Task<Result<bool>> Handle(UpdateTenantCommand request, CancellationToken cancellationToken)
        {
            if (!Eligible(request.Id))
                return Result<bool>.Forbidden();


            
            var validationResult = await validator.ValidateAsync(request, cancellationToken);

            if (!validationResult.IsValid)
                return Result<bool>.ValidationError(validationResult.Errors.First().ToErrorResult());
            


            var tenant = await tenantRepository.GetTenantEntityByID(request.Id, cancellationToken);

            if (tenant == null)
            {
                return Result<bool>.NotFound("Tenant not found.");
            }

            var updateResult = await tenantRepository.UpdateTenantAsync(tenant, request, cancellationToken);
            return updateResult;
        }

        private bool Eligible(int id)
        {
            var currentUserTenantId = currentUserService.GetCurrentUserTenantID();
            return currentUserTenantId.HasValue && currentUserTenantId.Value == id;
        }
    }
}