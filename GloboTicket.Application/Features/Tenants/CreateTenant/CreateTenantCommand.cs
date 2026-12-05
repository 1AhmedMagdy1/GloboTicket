using GloboTicket.Application.Common;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Input;

namespace GloboTicket.Application.Features.Tenants.createTenant
{
    public sealed class CreateTenantCommand:IRequest<Result<bool>>
    {
        //Tenant Info
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? LogoID { get; set; }
        public string ContactPhone { get; set; } = string.Empty;
        public string ContactEmail { get; set; } = string.Empty;


        //Tenant Admin Info
        public string AdminFirstName { get; set; } = string.Empty;
        public string AdminLastName { get; set; } = string.Empty;
        public string AdminEmail { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string? AdminProfileID { get; set; }
    }
}
