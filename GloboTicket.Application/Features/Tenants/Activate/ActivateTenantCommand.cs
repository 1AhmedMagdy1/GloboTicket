using GloboTicket.Application.Common;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace GloboTicket.Application.Features.Tenants.Activate
{
    public sealed class ActivateTenantCommand : IRequest<Result<bool>>
    {
        public ActivateTenantCommand(int id)
        {
            ID = id;
        }
        public int ID { get; set; }
    }
}
