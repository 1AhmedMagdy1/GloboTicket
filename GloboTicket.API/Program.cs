
using GloboTicket.API.Services;
using GloboTicket.Application.Contracts.Identity.Authorization.Behaviours;
using GloboTicket.Application.Contracts.Services;
using GloboTicket.Application.Features.Authentication.CustomerRegister;
using GloboTicket.Infrastructure;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using FluentValidation;
using Scalar.AspNetCore;
namespace GloboTicket.API
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddInfrastructure(builder.Configuration);
            builder.Services.AddControllers();
            builder.Services.AddHttpContextAccessor();
            // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
            builder.Services.AddOpenApi();
            builder.Services.AddMediatR(cfg => {
                cfg.RegisterServicesFromAssemblyContaining<CustomerRegisterCommand>();
                cfg.RegisterServicesFromAssemblyContaining<Program>();

                cfg.AddOpenBehavior(typeof(AuthorizationBehaviour<,>));
                });
            builder.Services.AddValidatorsFromAssembly(typeof(CustomerRegisterCommand).Assembly);

            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.AddPolicy("email-auth", httpContext =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown-client",
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 5,
                            Window = TimeSpan.FromMinutes(1),
                            QueueLimit = 0,
                            AutoReplenishment = true
                        }));
            });

            builder.Services.AddScoped<ICurrentUserService,CurrentUserService>();
            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
                app.MapScalarApiReference();
            }

            app.UseHttpsRedirection();
            app.UseRouting();
            app.UseRateLimiter();
            app.UseAuthentication();
            app.UseAuthorization();


            app.MapControllers();

            app.Run();
        }
    }
}
