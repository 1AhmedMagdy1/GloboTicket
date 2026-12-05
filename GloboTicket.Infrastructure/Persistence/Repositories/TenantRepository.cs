using GloboTicket.Application.Common;
using GloboTicket.Application.Contracts.Persistence;
using GloboTicket.Application.Features.Tenants.createTenant;
using GloboTicket.Domain.Entities;
using Microsoft.EntityFrameworkCore;

using System;
using System.Collections.Generic;
using System.Text;

namespace GloboTicket.Infrastructure.Persistence.Repositories
{
    public class TenantRepository(ApplicationDbContext dbContext) : ITenantRepository
    {
        public  bool CreateTenant(Tenant tenant)
        {
           
            dbContext.Tenants.Add(tenant);
            return true;
        }

        public async Task<bool> IsTenantUnique(string tenantName, string Email, string ContactPhone,CancellationToken cancellationToken)
        {
            tenantName = tenantName.Trim();
            Email = Email.Trim();
            ContactPhone = ContactPhone.Trim();
            var Exists= await dbContext.Tenants.AnyAsync(t=>t.Name == tenantName || t.ContactEmail == Email || t.ContactPhone == ContactPhone,cancellationToken);
           return !Exists;
        }
    }
}
