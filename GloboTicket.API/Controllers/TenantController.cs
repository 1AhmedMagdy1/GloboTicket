using GloboTicket.Application.Features.Tenants.createTenant;
using GloboTicket.Application.Features.Tenants.GetTenants;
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
    }
}
