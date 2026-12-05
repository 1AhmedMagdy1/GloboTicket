using GloboTicket.Application.Features.Tenants.createTenant;
using MediatR;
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
    }
}
