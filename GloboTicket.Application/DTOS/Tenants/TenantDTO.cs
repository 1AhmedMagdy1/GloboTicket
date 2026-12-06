using GloboTicket.Domain.Entities;
using GloboTicket.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace GloboTicket.Application.DTOS.Tenants
{
    public class TenantDTO
    {
        public TenantDTO(Tenant tenant)
        {
            ID = tenant.ID;
            Name = tenant.Name;
            Description = tenant.Description;
            LogoID = tenant.LogoID;
            ContactPhone = tenant.ContactPhone;
            ContactEmail = tenant.ContactEmail;
            Status = tenant.Status;
            JoinedAt = tenant.CreatedAt;
        }
        public int ID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? LogoID { get; set; }
        public string ContactPhone { get; set; } = string.Empty;
        public string ContactEmail { get; set; } = string.Empty;
        public TenantStatus Status { get; set; }
        public DateTimeOffset JoinedAt { get; set; }
    }
}
