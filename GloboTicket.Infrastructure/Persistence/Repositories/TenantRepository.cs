using GloboTicket.Application.Common;
using GloboTicket.Application.Contracts.Persistence;
using GloboTicket.Application.DTOS.Tenants;
using GloboTicket.Application.Features.Tenants.createTenant;
using GloboTicket.Application.Features.Tenants.UpdateTenant;
using GloboTicket.Domain.Entities;
using GloboTicket.Domain.Enums;
using Microsoft.EntityFrameworkCore;

using System;
using System.Collections.Generic;
using System.Text;

namespace GloboTicket.Infrastructure.Persistence.Repositories
{
    public class TenantRepository(ApplicationDbContext dbContext) : ITenantRepository
    {
        public async Task<Result<bool>> ChangeTenantStatusAsync(int tenantID, TenantStatus status, CancellationToken cancellationToken)
        {

            var tenant = dbContext.Tenants.FirstOrDefault(t => t.ID == tenantID);
            if (tenant == null)
                return Result<bool>.NotFound("Tenant not found.");


            if (tenant.Status == status)
                return Result<bool>.Conflict($"Tenant is already in the {status.ToString()} status.");

            tenant.Status = status;
            await dbContext.SaveChangesAsync(cancellationToken);
            return Result<bool>.Success(true, ResultType.NoContent);
        }

        public  bool CreateTenant(Tenant tenant)
        {
           
            dbContext.Tenants.Add(tenant);
            return true;
        }

        public Task<TenantDTO?> GetTenantByID(int id, CancellationToken cancellationToken)
        {
            var tenant = dbContext.Tenants.AsNoTracking().Select(t=>new TenantDTO(t)).FirstOrDefaultAsync(cancellationToken);
            return tenant;
        }

        public Task<Tenant?> GetTenantEntityByID(int id, CancellationToken cancellationToken)
        {
            return dbContext.Tenants.FirstOrDefaultAsync(t => t.ID == id, cancellationToken);
        }

        public async Task<Pagination<TenantDTO>> GetTenants(int page, int size, TenantStatus? status, string? searchQuery,SortDirection sortDirection, CancellationToken cancellationToken)
        {
            var query= dbContext.Tenants.AsNoTracking().AsQueryable();
            if (status.HasValue)
            {
                query = query.Where(t => t.Status == status.Value);
            }
            if (!string.IsNullOrEmpty(searchQuery))
            {
                query = query.Where(t => t.Name.StartsWith(searchQuery) || t.ContactEmail.StartsWith(searchQuery) || t.ContactPhone.StartsWith(searchQuery));
            }
            var total = await query.CountAsync(cancellationToken);


            query=sortDirection==SortDirection.Asc?query.OrderBy(t=>t.CreatedAt):query.OrderByDescending(t => t.CreatedAt);
            var tenants = await query
                
                .Skip((page - 1) * size)
                .Take(size)
                .Select(t=>new TenantDTO(t))                
                .ToListAsync(cancellationToken);
            
            var pagination = new Pagination<TenantDTO>(page, size, tenants, total);
            return pagination;
        }

        public async Task<bool> IsTenantUnique(string tenantName, string Email, string ContactPhone,CancellationToken cancellationToken)
        {
            tenantName = tenantName.Trim();
            Email = Email.Trim();
            ContactPhone = ContactPhone.Trim();
            var Exists= await dbContext.Tenants.AnyAsync(t=>t.Name == tenantName || t.ContactEmail == Email || t.ContactPhone == ContactPhone,cancellationToken);
           return !Exists;
        }

        

        public async Task<Result<bool>> UpdateTenantAsync(Tenant tenant, UpdateTenantCommand updateTenant, CancellationToken cancellationToken)
        {
            tenant.Name = updateTenant.Name ?? tenant.Name;
            tenant.Description = updateTenant.Description ?? tenant.Description;
            tenant.ContactEmail = updateTenant.ContactEmail ?? tenant.ContactEmail;
            tenant.ContactPhone = updateTenant.ContactPhone ?? tenant.ContactPhone;
            tenant.LogoID = updateTenant.LogoID ?? tenant.LogoID;
            await dbContext.SaveChangesAsync(cancellationToken);
            return  Result<bool>.Success(true,ResultType.NoContent);
        }
    }
}
