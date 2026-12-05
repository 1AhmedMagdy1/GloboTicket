using GloboTicket.Application.Common;
using GloboTicket.Application.Features.Tenants.createTenant;
using GloboTicket.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace GloboTicket.Application.Contracts.Persistence
{
    public interface ITenantRepository
    {
        public Task<bool> IsTenantUnique(string tenantName,string Email,string ContactPhone,CancellationToken cancellationToken);
        public  bool CreateTenant(Tenant tenant);
    }
}
