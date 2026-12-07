using GloboTicket.Application.Common;
using GloboTicket.Application.DTOS.Tenants;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace GloboTicket.Application.Features.Tenants.GetTenantByID
{
    public class GetTenantByIDQuery:IRequest<Result<TenantDTO>>
    {
       public int Id { get; set; }
    }
}
