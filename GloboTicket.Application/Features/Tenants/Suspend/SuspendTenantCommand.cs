using GloboTicket.Application.Common;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace GloboTicket.Application.Features.Tenants.Suspend
{
    public sealed class SuspendTenantCommand:IRequest<Result<bool>>
    {
        public SuspendTenantCommand(int id)
        {
            ID = id;
        }
        public int ID { get; set; }
    }
    
}
