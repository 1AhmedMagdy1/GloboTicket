using GloboTicket.Application.Common;
using GloboTicket.Application.DTOS.Tenants;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace GloboTicket.Application.Features.Tenants.UpdateTenant
{
    public sealed class UpdateTenantCommand:IRequest<Result<bool>>
    {
        public UpdateTenantCommand()
        {
            
        }
        public UpdateTenantCommand(int ID, UpdateTenantRequestDTO updateTenant)
        {
            Id = ID;
            Name = updateTenant.Name;
            Description = updateTenant.Description;
            ContactEmail = updateTenant.ContactEmail;
            ContactPhone = updateTenant.ContactPhone;
            LogoID = updateTenant.LogoID;
        }
        public int Id { get; set; }
        public string? Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? ContactEmail { get; set; } = string.Empty;
        public string? ContactPhone { get; set; } = string.Empty;
        public string? LogoID { get; set; }

    }
}
