using GloboTicket.Application.DTOS.Tenants;
using GloboTicket.Application.Features.Tenants.Activate;
using GloboTicket.Application.Features.Tenants.createTenant;
using GloboTicket.Application.Features.Tenants.GetTenantByID;
using GloboTicket.Application.Features.Tenants.GetTenants;
using GloboTicket.Application.Features.Tenants.Suspend;
using GloboTicket.Application.Features.Tenants.UpdateTenant;
using GloboTicket.Infrastructure.Persistence.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace GloboTicket.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TenantController(IMediator mediator) : ControllerBase
    {
        [HttpPost]
        public async Task<IActionResult> Tenant([FromBody] CreateTenantCommand command, CancellationToken cancellationToken)
        {
            var result = (await mediator.Send(command, cancellationToken)).ToOperationResult();
            return StatusCode(result.StatusCode, result);

        }
        [HttpGet]
        [Authorize(Roles =Roles.SystemAdmin)]
        public async Task<IActionResult> GetTenants(GetTenantsQuery query, CancellationToken cancellationToken)
        {
            var result = (await mediator.Send(query, cancellationToken)).ToOperationResult();
            return StatusCode(result.StatusCode, result);
        }
        [HttpGet("{id:int}")]
        [Authorize(Roles =Roles.SystemAdmin+","+Roles.TenantAdmin)]
        public async Task<IActionResult> GetTenant([FromRoute]GetTenantByIDQuery query, CancellationToken cancellationToken)
        {
            var result = (await mediator.Send(query, cancellationToken)).ToOperationResult();
            return StatusCode(result.StatusCode, result);
        }
        [HttpPut("{id:int}")]
        [Authorize(Roles =Roles.TenantAdmin)]
        public async Task<IActionResult> UpdateTenant([FromRoute] int id, [FromBody] UpdateTenantRequestDTO updateTenant, CancellationToken cancellationToken)
        {
            
            var result = (await mediator.Send(new UpdateTenantCommand(id, updateTenant), cancellationToken)).ToOperationResult();
            return StatusCode(result.StatusCode, result);
        }
        [HttpPut("{ID:int}/suspend")]
        public async Task<IActionResult>Suspend([FromRoute]int ID,CancellationToken cancellationToken)
        {
            var result=(await mediator.Send(new SuspendTenantCommand(ID), cancellationToken)).ToOperationResult();
            return StatusCode(result.StatusCode, result);
        }
        [HttpPut("{ID:int}/Activate")]
        public async Task<IActionResult>Activate([FromRoute]int ID,CancellationToken cancellationToken)
        {
            var result=(await mediator.Send(new ActivateTenantCommand(ID), cancellationToken)).ToOperationResult();
            return StatusCode(result.StatusCode, result);
        }

    }
}
