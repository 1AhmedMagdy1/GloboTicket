using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using GloboTicket.Application.Contracts.Persistence;
using GloboTicket.Application.Contracts.Services;
using GloboTicket.Application.Contracts.Email;
using GloboTicket.Infrastructure.Email;
using GloboTicket.Infrastructure.Email.Outbox;
using GloboTicket.Infrastructure.Persistence;
using GloboTicket.Infrastructure.Persistence.Identity;
using GloboTicket.Infrastructure.Persistence.Identity.CustomValidator;
using GloboTicket.Infrastructure.Persistence.Identity.TokenOptions;
using GloboTicket.Infrastructure.Persistence.Repositories;
using GloboTicket.Infrastructure.Persistence.Services;
using Microsoft.AspNetCore.DataProtection;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Razor.Templating.Core;
using GloboTicket.Infrastructure.Persistence.Interceptors;
namespace GloboTicket.Infrastructure
{
    public static class dependancyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services,IConfiguration configuration)
        {
            services.AddDbContext<ApplicationDbContext>
                ((sp,options) => {
                    options.UseNpgsql(configuration.GetConnectionString("DefaultConnection"));
                    
                   options.AddInterceptors(sp.GetRequiredService<AuditableSaveChangesInterceptor>());
                });

            services.AddSingleton(TimeProvider.System);
            services.AddDataProtection();
            services.AddSingleton<IValidateOptions<EmailClientOptions>, EmailClientOptionsValidator>();
            services.AddSingleton<IValidateOptions<SmtpOptions>, SmtpOptionsValidator>();
            services.AddOptions<EmailClientOptions>()
                .Bind(configuration.GetSection(EmailClientOptions.SectionName))
                .ValidateOnStart();
            services.AddOptions<SmtpOptions>()
                .Bind(configuration.GetSection(SmtpOptions.SectionName))
                .ValidateOnStart();
            services.AddScoped<IEmailLinkBuilder>(serviceProvider => new EmailLinkBuilder(
                serviceProvider.GetRequiredService<IOptions<EmailClientOptions>>().Value));
            services.AddScoped<IEmailOutbox, EmailOutboxWriter>();
            services.AddScoped<IEmailTemplateRenderer, EmailTemplateRenderer>();
            services.AddScoped<IEmailSender, MailKitEmailSender>();
            services.AddScoped<EmailOutboxDispatcher>();
            services.AddScoped<EmailOutboxDeliveryJob>();
            services.AddRazorTemplating();

            services.AddOptions<JwtOptions>()
                .Bind(configuration.GetSection(JwtOptions.SectionName));
                
            var jwtOptions = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()??
             throw new InvalidOperationException(
                "JWT configuration is missing.");
           
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            }).AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateAudience = true,
                    ValidateIssuer = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidAudience = jwtOptions.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
                    ValidateLifetime= true,
                    ClockSkew=TimeSpan.FromMinutes(0)
                };
            });

            services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.SignIn.RequireConfirmedEmail = true;
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
            });

            services.AddIdentity<ApplicationUser, IdentityRole>().
                AddEntityFrameworkStores<ApplicationDbContext>()
                .AddPasswordValidator<CustomPasswordValidator>()
                .AddDefaultTokenProviders();

            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<ICategoryRepository, CategoryRepository>();
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped<IAuthService, AuthService>();

            services.AddHangfire(config =>
            config.UsePostgreSqlStorage(options=>
            options.UseNpgsqlConnection(configuration.GetConnectionString("DefaultConnection"))));


            services.AddHangfireServer();
            services.AddHostedService<EmailOutboxRecurringJobRegistrar>();
            services.AddScoped<ITenantRepository, TenantRepository>();
            return services;
        }
    }
}
