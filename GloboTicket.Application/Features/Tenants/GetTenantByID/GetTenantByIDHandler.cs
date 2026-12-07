using GloboTicket.Application.Common;
using GloboTicket.Application.Contracts.Persistence;
using GloboTicket.Application.Contracts.Services;
using GloboTicket.Application.DTOS.Tenants;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace GloboTicket.Application.Features.Tenants.GetTenantByID
{
    public class GetTenantByIDHandler(ITenantRepository tenantRepository, ICurrentUserService currentUserService) : IRequestHandler<GetTenantByIDQuery, Result<TenantDTO>>
    {
        public async Task<Result<TenantDTO>> Handle(GetTenantByIDQuery request, CancellationToken cancellationToken)
        {
           var currentUserTenantId = currentUserService.GetCurrentUserTenantID();
            if(!currentUserTenantId.HasValue||(currentUserTenantId.HasValue&&currentUserTenantId.Value!=request.Id))
                return Result<TenantDTO>.Forbidden("You are not authorized to access this resource");

            var tenant = await tenantRepository.GetTenantByID(request.Id, cancellationToken);
            if (tenant == null)
            {
                return Result<TenantDTO>.NotFound("Tenant not found");
            }
            return Result<TenantDTO>.Success(tenant, ResultType.OK);
        }
    }
}
