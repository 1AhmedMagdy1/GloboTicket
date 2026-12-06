using GloboTicket.Application.Common;
using GloboTicket.Application.DTOS.Tenants;
using GloboTicket.Domain.Enums;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace GloboTicket.Application.Features.Tenants.GetTenants
{
    public class GetTenantsQuery:IRequest<Result<Pagination<TenantDTO>>>
    {
        public int Page { get; set; }
        public int Size { get; set; }
        public TenantStatus? Status { get; set; }
        public string? SearchTerm { get; set; }
        public SortDirection SortDirection { get; set; } = SortDirection.Desc;
    }
}
