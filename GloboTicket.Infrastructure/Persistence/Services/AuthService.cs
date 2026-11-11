using GloboTicket.Application.Common;
using GloboTicket.Application.Contracts.Identity;
using GloboTicket.Application.Contracts.Email;
using GloboTicket.Application.Contracts.Persistence;
using GloboTicket.Application.Contracts.Services;
using GloboTicket.Application.DTOS.UserManagement;
using GloboTicket.Application.Features.Authentication.CustomerRegister;
using GloboTicket.Application.Features.Authentication.Login;
using GloboTicket.Infrastructure.Persistence.Identity;
using GloboTicket.Infrastructure.Persistence.Identity.TokenOptions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace GloboTicket.Infrastructure.Persistence.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepository;
        private readonly UserManager<ApplicationUser> userManager;
        private readonly IOptions<JwtOptions> jwtSettings;
   
        private readonly ApplicationDbContext context;
        private readonly IEmailOutbox emailOutbox;
        private readonly IEmailLinkBuilder emailLinkBuilder;
        public AuthService(IUserRepository userRepository, UserManager<ApplicationUser> userManager, IOptions<JwtOptions> jwtSettings, ApplicationDbContext context, IEmailOutbox emailOutbox, IEmailLinkBuilder emailLinkBuilder)
        {
            _userRepository = userRepository;
            this.userManager = userManager;
            this.jwtSettings = jwtSettings;
            this.context = context;
            this.emailOutbox = emailOutbox;
            this.emailLinkBuilder = emailLinkBuilder;
        }

        public Task<string> GenerateJwtToken(UserInfo userInfo, CancellationToken cancellationToken)
        {
          var claims = new List<Claim>
            {
                new Claim("uid",userInfo.ID),
                new Claim(ClaimTypes.Email,userInfo.Email),
            };
            if (userInfo.Roles.Contains(SystemRolesEnum.TenantAdmin))
                claims.Add(new Claim("tid", userInfo.TenantID.ToString()!));

            foreach (var role in userInfo.Roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role.ToString()));
            }

            var signingkey =new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Value.SigningKey));
            var signingCredentials = new SigningCredentials(signingkey,SecurityAlgorithms.Sha256);
            var securityToken = new JwtSecurityToken(
                issuer: jwtSettings.Value.Issuer,
                audience: jwtSettings.Value.Audience,
                signingCredentials: signingCredentials,
                expires: DateTime.Now.AddMinutes(5)
                );

            var token = new JwtSecurityTokenHandler().WriteToken(securityToken);
            


            return Task.FromResult(token);
        }

        public async Task<Tuple<string, DateTimeOffset>> AddRefreshTokenAsync(string uid, CancellationToken cancellationToken)
        {
            var token = RandomStringGenerator.GenerateRandomString();
            var TokenBytes = Encoding.UTF8.GetBytes(token);
            var NormalizedToken = WebEncoders.Base64UrlEncode(TokenBytes);

            var HashedToken =Convert.ToBase64String( SHA256.HashData(TokenBytes));
            var refreshToken = new RefreshToken
            {
                TokenHash = HashedToken,
                UserID = uid,
                CreatedAt = DateTimeOffset.UtcNow,
                ExpiresAt=DateTimeOffset.UtcNow.AddHours(2)
                
            };
            context.RefreshTokens.Add(refreshToken);
            return new Tuple<string, DateTimeOffset>(
            NormalizedToken,
            refreshToken.ExpiresAt
        );

        }

        public async Task<Result<bool>> RegisterCustomerAsync(CustomerRegisterCommand command,CancellationToken cancellationToken)
        {
            var user = new ApplicationUser
            {
                FirstName = command.FirstName.Trim(),
                LastName = command.LastName.Trim(),
                Email = command.Email.Trim(),
                UserName = command.Email.Trim(),
                CreatedAt = DateTimeOffset.UtcNow
            };

            var createResult = await userManager.CreateAsync(user, command.Password);
            if (!createResult.Succeeded)
                return IdentityFailure(createResult);

            await QueueConfirmationEmailAsync(user, cancellationToken);
            return Result<bool>.Success(true, ResultType.Created, "User created successfully");
        }

        public async Task<Result<bool>> RequestEmailConfirmationAsync(string email, CancellationToken cancellationToken)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user is null || user.EmailConfirmed)
                return Result<bool>.Success(true, ResultType.Accepted);

            await QueueConfirmationEmailAsync(user, cancellationToken);
            return Result<bool>.Success(true, ResultType.Accepted);
        }

        public async Task<Result<bool>> RequestPasswordResetAsync(string email, CancellationToken cancellationToken)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user is null)
                return Result<bool>.Success(true, ResultType.Accepted);

            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            var link = emailLinkBuilder.BuildPasswordResetLink(user.Email!, token);
            await emailOutbox.EnqueueAsync(new OutboundEmail(
                EmailTemplateType.ResetPassword,
                user.Email!,
                GetDisplayName(user),
                link), cancellationToken);

            return Result<bool>.Success(true, ResultType.Accepted);
        }

        public async Task<Result<bool>> ConfirmEmailAsync(string email, string token, CancellationToken cancellationToken)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user is null || user.EmailConfirmed)
                return InvalidEmailToken();

            if (!TryDecodeEmailToken(token, out var decodedToken))
                return InvalidEmailToken();

            var result = await userManager.ConfirmEmailAsync(user, decodedToken);
            return result.Succeeded ? Result<bool>.Success(true, ResultType.OK, "Email confirmed") : InvalidEmailToken();
        }

        public async Task<Result<bool>> ResetPasswordAsync(string email, string token, string newPassword, CancellationToken cancellationToken)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user is null)
                return InvalidPasswordToken();

            if (!TryDecodeEmailToken(token, out var decodedToken))
                return InvalidPasswordToken();

            var result = await userManager.ResetPasswordAsync(user, decodedToken, newPassword);
            if (!result.Succeeded)
            {
                if (result.Errors.Any(error => error.Code.Contains("Token", StringComparison.OrdinalIgnoreCase)))
                    return InvalidPasswordToken();

                var errors = string.Join(" ", result.Errors.Select(error => error.Description));
                return Result<bool>.Failure(false, ResultType.Validation, errors,
                    new ErrorResult("PASSWORD_POLICY", errors));
            }

            var activeRefreshTokens = await context.RefreshTokens
                .Where(refreshToken => refreshToken.UserID == user.Id && refreshToken.RevokedAt == null)
                .ToListAsync(cancellationToken);
            var now = DateTimeOffset.UtcNow;
            foreach (var refreshToken in activeRefreshTokens)
                refreshToken.RevokedAt = now;

            return Result<bool>.Success(true, ResultType.OK, "Password reset successfully");
        }

        private async Task QueueConfirmationEmailAsync(ApplicationUser user, CancellationToken cancellationToken)
        {
            var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
            var link = emailLinkBuilder.BuildConfirmationLink(user.Email!, token);
            await emailOutbox.EnqueueAsync(new OutboundEmail(
                EmailTemplateType.ConfirmEmail,
                user.Email!,
                GetDisplayName(user),
                link), cancellationToken);
        }

        private static bool TryDecodeEmailToken(string token, out string decodedToken)
        {
            try
            {
                decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
                return true;
            }
            catch (FormatException)
            {
                decodedToken = string.Empty;
                return false;
            }
            catch (ArgumentException)
            {
                decodedToken = string.Empty;
                return false;
            }
        }

        private static string GetDisplayName(ApplicationUser user) => string.Join(' ', new[]
        {
            SanitizeDisplayNamePart(user.FirstName),
            SanitizeDisplayNamePart(user.LastName)
        }.Where(name => name.Length > 0));

        private static string SanitizeDisplayNamePart(string? value) => string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : new string(value.Select(character => char.IsControl(character) ? ' ' : character).ToArray()).Trim();

        private static Result<bool> IdentityFailure(IdentityResult result)
        {
            var message = string.Join(" ", result.Errors.Select(error => error.Description));
            return Result<bool>.Failure(false, ResultType.Validation, message,
                new ErrorResult("IDENTITY_VALIDATION", message));
        }

        private static Result<bool> InvalidEmailToken() =>
            Result<bool>.Failure(false, ResultType.Authorization, "The confirmation link is invalid or has expired.",
                new ErrorResult("INVALID_OR_EXPIRED_TOKEN", "The confirmation link is invalid or has expired."));

        private static Result<bool> InvalidPasswordToken() =>
            Result<bool>.Failure(false, ResultType.Authorization, "The password reset link is invalid or has expired.",
                new ErrorResult("INVALID_OR_EXPIRED_TOKEN", "The password reset link is invalid or has expired."));

        public async Task<bool> ValidateLoginCredentials(string email, string password, CancellationToken cancellationToken)
        {
            var user =await userManager.FindByEmailAsync(email);
            if(user == null)
            {
                return false;
            }
            return await userManager.CheckPasswordAsync(user, password);
        }

        public async Task<Result<LogincommandResult>> RefreshToken(string HasToken, CancellationToken cancellationToken)
        {
           
           

          var RefreshTokenEntity= await context.RefreshTokens.FirstOrDefaultAsync(r => r.TokenHash == HasToken);

            if(RefreshTokenEntity is null)
                return Result<LogincommandResult>.UnAuthorized();

            RefreshTokenEntity.RevokedAt = DateTimeOffset.UtcNow;//Revoke the current refresh token

            //generate new refresh token
            var userInfo =await _userRepository.GetUserById(RefreshTokenEntity.UserID, cancellationToken);

            if(!userInfo.IsSuccess)
                return Result<LogincommandResult>.UnAuthorized();

            var accessToken =await GenerateJwtToken(userInfo.Data!, cancellationToken);

            var RefreshTokenResult = await AddRefreshTokenAsync(RefreshTokenEntity.UserID, cancellationToken);
            if(RefreshTokenResult is null)
                return Result<LogincommandResult>.UnAuthorized();

            var result = new LogincommandResult
            {
                Uid = userInfo.Data!.ID,
                AccessToken = accessToken,
                RefreshToken = RefreshTokenResult.Item1,
                RefreshTokenExpirationDate = RefreshTokenResult.Item2,
                Roles = userInfo.Data.Roles.Select(r => r.ToString()).ToList()
            };
           
            return Result<LogincommandResult>.Success(result,ResultType.OK, "Token Refreshed Successfully");
        }

        public async Task<Result<bool>> RevokeRefreshTokenAsync(string HashToken, CancellationToken cancellationToken = default)
        {
            var RefreshTokenEntity = await context.RefreshTokens.FirstAsync(r => r.TokenHash == HashToken);
            if (RefreshTokenEntity is null)
                return Result<bool>.UnAuthorized();
            RefreshTokenEntity.RevokedAt = DateTimeOffset.UtcNow;
            return Result<bool>.Success(true,ResultType.OK);
        }
    }
}
