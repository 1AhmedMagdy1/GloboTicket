using System;
using System.Collections.Generic;
using System.Text;

namespace GloboTicket.Application.DTOS.Tenants
{
    public class UpdateTenantRequestDTO
    {
        public string? Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? ContactEmail { get; set; } = string.Empty;
        public string? ContactPhone { get; set; } = string.Empty;
        public string? LogoID { get; set; }
    }
}
