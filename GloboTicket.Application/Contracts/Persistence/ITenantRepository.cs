using GloboTicket.Application.Common;
using GloboTicket.Application.DTOS.Tenants;
using GloboTicket.Application.Features.Tenants.GetTenants;
using GloboTicket.Application.Features.Tenants.UpdateTenant;
using GloboTicket.Domain.Entities;
using GloboTicket.Domain.Enums;
namespace GloboTicket.Application.Contracts.Persistence
{
    public interface ITenantRepository
    {
        public Task<bool> IsTenantUnique(string tenantName,string Email,string ContactPhone,CancellationToken cancellationToken);
        public  bool CreateTenant(Tenant tenant);

        public Task<Pagination<TenantDTO>> GetTenants(int page,int size,TenantStatus? status,string? searchQuery, SortDirection sortDirection,CancellationToken cancellationToken);
        public Task<TenantDTO?> GetTenantByID(int id, CancellationToken cancellationToken);
        public Task<Tenant?> GetTenantEntityByID(int id, CancellationToken cancellationToken);
    
        public Task<Result<bool>> UpdateTenantAsync(Tenant tenant,UpdateTenantCommand updateTenant ,CancellationToken cancellationToken);
        public Task<Result<bool>> ChangeTenantStatusAsync(int tenantID, TenantStatus status,CancellationToken cancellationToken);
    }
}
