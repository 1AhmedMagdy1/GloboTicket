using GloboTicket.Application.Common;
using GloboTicket.Application.Contracts.Persistence;
using GloboTicket.Application.DTOS.Tenants;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace GloboTicket.Application.Features.Tenants.GetTenants
{
    public class GetTenantsHandler(ITenantRepository tenantRepository) : IRequestHandler<GetTenantsQuery, Result<Pagination<TenantDTO>>>
    {
        public async Task<Result<Pagination<TenantDTO>>> Handle(GetTenantsQuery request, CancellationToken cancellationToken)
        {
          int  page = request.Page < 1 ? 1 : request.Page;
          int size = request.Size < 1 ? 10 : request.Size>200?100:request.Size;
            if (request.Size < 0 || request.Size > 200) size = 10;
         var result =await tenantRepository.GetTenants(page, size, request.Status, request.SearchTerm?.Trim(), request.SortDirection, cancellationToken);
            return Result<Pagination<TenantDTO>>.Success(result,ResultType.OK);
        }
    }
}
