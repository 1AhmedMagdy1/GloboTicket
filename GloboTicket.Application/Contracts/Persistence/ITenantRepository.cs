using GloboTicket.Application.Common;
using GloboTicket.Application.DTOS.Tenants;
using GloboTicket.Application.Features.Tenants.GetTenants;
using GloboTicket.Domain.Entities;
using GloboTicket.Domain.Enums;
namespace GloboTicket.Application.Contracts.Persistence
{
    public interface ITenantRepository
    {
        public Task<bool> IsTenantUnique(string tenantName,string Email,string ContactPhone,CancellationToken cancellationToken);
        public  bool CreateTenant(Tenant tenant);

        public Task<Pagination<TenantDTO>> GetTenants(int page,int size,TenantStatus? status,string? searchQuery, SortDirection sortDirection,CancellationToken cancellationToken);
    }
}
