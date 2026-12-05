using GloboTicket.Application.Common;
using GloboTicket.Application.DTOS.Authentitcation.Login;
using GloboTicket.Application.Features.Authentication.CustomerRegister;
using GloboTicket.Application.Features.Authentication.Login;
using GloboTicket.Application.Features.Authentication.RefreshToken;
using GloboTicket.Application.Features.Authentication.RevokeRefreshToken;
using GloboTicket.Application.Features.Authentication.ConfirmEmail;
using GloboTicket.Application.Features.Authentication.ResendConfirmation;
using GloboTicket.Application.Features.Authentication.ForgotPassword;
using GloboTicket.Application.Features.Authentication.ResetPassword;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Win32;
using System.Diagnostics;

namespace GloboTicket.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly ISender sender;

        public AuthController(ISender sender)
        {
            this.sender = sender;
        }
        [HttpPost("Register")]
        [EnableRateLimiting("email-auth")]
        public async Task<IActionResult> Register(CustomerRegisterCommand register, CancellationToken cancellationToken)
        {
           
            var Result = (await sender.Send(register, cancellationToken)).ToOperationResult();
            return StatusCode(Result.StatusCode, Result);
        }

        [HttpPost("confirm-email")]
        [EnableRateLimiting("email-auth")]
        public async Task<IActionResult> ConfirmEmail(ConfirmEmailCommand command, CancellationToken cancellationToken)
        {
            var result = await sender.Send(command, cancellationToken);
            if (!result.IsSuccess)
                return BadRequest(new { message = "The confirmation link is invalid or has expired." });

            return Ok(new { message = "Email confirmed." });
        }

        [HttpPost("resend-confirmation")]
        [EnableRateLimiting("email-auth")]
        public async Task<IActionResult> ResendConfirmation(ResendConfirmationCommand command, CancellationToken cancellationToken)
        {
            await sender.Send(command, cancellationToken);
            return Accepted();
        }

        [HttpPost("forgot-password")]
        [EnableRateLimiting("email-auth")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordCommand command, CancellationToken cancellationToken)
        {
            await sender.Send(command, cancellationToken);
            return Accepted();
        }

        [HttpPost("reset-password")]
        [EnableRateLimiting("email-auth")]
        public async Task<IActionResult> ResetPassword(ResetPasswordCommand command, CancellationToken cancellationToken)
        {
            var result = await sender.Send(command, cancellationToken);
            if (!result.IsSuccess)
            {
                if (result.Error?.ErrorCode == "PASSWORD_POLICY")
                    return BadRequest(new { message = result.Message });

                return BadRequest(new { message = "The password reset link is invalid or has expired." });
            }

            return Ok(new { message = "Password reset successfully." });
        }
        [HttpPost("Login")]
        public async Task<IActionResult> Login(LoginCommand loginCommand, CancellationToken cancellationToken)
        {
            var Result = (await sender.Send(loginCommand, cancellationToken)).ToOperationResult();
            if (!Result.IsSuccess)
                return StatusCode(Result.StatusCode, Result);


            Response.Cookies.Append("Refresh", Result.Data!.RefreshToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.None,
                Expires = DateTimeOffset.UtcNow.AddHours(2),
                Path = "/api/Auth/refresh"

            });
            var res = Result.Data;
            var loginResponse = new LoginResponseDTO
            {
                Uid = res.Uid,
                AccessToken = res.AccessToken,
                Roles = res.Roles,
                RefreshTokenExpirationDate = res.RefreshTokenExpirationDate
            };
            return Ok(loginResponse);



        }
        [HttpPost("refresh")]

        public async Task<IActionResult> RefreshTokenAsync(CancellationToken cancellationToken)
        {
            var refreshToken = Request.Cookies["Refresh"];
            if (refreshToken is null)
                return Unauthorized();

            var command = new RefreshTokenCommand { RefreshToken = refreshToken };
            var result = (await sender.Send(command)).ToOperationResult();

            if (!result.IsSuccess) return StatusCode(result.StatusCode, result);

            Response.Cookies.Append("Refresh", result.Data!.RefreshToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.None,
                Expires = DateTimeOffset.UtcNow.AddHours(2),
                Path = "api/auth/refresh"
            });
            var res = result.Data;
            var loginResponse = new LoginResponseDTO
            {
                Uid = res.Uid,
                AccessToken = res.AccessToken,
                Roles = res.Roles,
                RefreshTokenExpirationDate = res.RefreshTokenExpirationDate
            };
            return Ok(loginResponse);
        }
        [HttpPost]
        public async Task<IActionResult> Revoke(CancellationToken cancellationToken)
        {
            var refreshToken = Request.Cookies["Refresh"];
            if (refreshToken is null)
                return Unauthorized();
            var command = new RevokeCommand { RefreshToken = refreshToken };
            var result = (await sender.Send(command)).ToOperationResult();
            return StatusCode(result.StatusCode, result);

        }
    }
}
