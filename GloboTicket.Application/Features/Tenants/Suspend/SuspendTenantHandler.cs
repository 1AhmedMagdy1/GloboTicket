using GloboTicket.Application.Common;
using GloboTicket.Application.Contracts.Persistence;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace GloboTicket.Application.Features.Tenants.Suspend
{
    public class SuspendTenantHandler(ITenantRepository tenantRepository) : IRequestHandler<SuspendTenantCommand, Result<bool>>
    {
        public async Task<Result<bool>> Handle(SuspendTenantCommand request, CancellationToken cancellationToken)
        {
            return await tenantRepository.ChangeTenantStatusAsync(request.ID, Domain.Enums.TenantStatus.Suspended, cancellationToken);
        }
    }
}
