using GloboTicket.Application.Common;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace GloboTicket.Application.Features.Tenants.Activate
{
    public class ActivateTenantHandler:IRequestHandler<ActivateTenantCommand, Result<bool>>
    {
        private readonly Contracts.Persistence.ITenantRepository tenantRepository;
        public ActivateTenantHandler(Contracts.Persistence.ITenantRepository tenantRepository)
        {
            this.tenantRepository = tenantRepository;
        }
        public async Task<Result<bool>> Handle(ActivateTenantCommand request, CancellationToken cancellationToken)
        {
            var result = await tenantRepository.ChangeTenantStatusAsync(request.ID, Domain.Enums.TenantStatus.Active, cancellationToken);
            return result;
        }
    
    }
}
