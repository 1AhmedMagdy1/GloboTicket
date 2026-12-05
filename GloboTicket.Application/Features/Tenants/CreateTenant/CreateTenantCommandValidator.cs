using GloboTicket.Application.Features.Tenants.createTenant;
using MediatR;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Text;
using FluentValidation;
using GloboTicket.Application.Helpers;
namespace GloboTicket.Application.Features.Tenants.CreateTenant
{
    internal class CreateTenantCommandValidator : AbstractValidator<CreateTenantCommand>
    {
        public CreateTenantCommandValidator()
        {
            {
                RuleFor(x => x.Name).NotEmpty().WithMessage("Tenant name is required.").WithErrorCode("TenantNameRequired");
                RuleFor(x => x.ContactPhone).NotEmpty().WithMessage("Contact phone is required.").WithErrorCode("ContactPhoneRequired");
                RuleFor(x => x.ContactEmail)
                    .NotEmpty()
                    .WithMessage("Contact email is required.")
                    .WithErrorCode("ContactEmailRequired")
                    .EmailAddress()
                    .WithMessage("Contact email must be a valid email address.")
                    .WithErrorCode("ContactEmailInvalid");

                RuleFor(x => x.AdminFirstName).NotEmpty().WithMessage("Admin first name is required.").WithErrorCode("AdminFirstNameRequired");
                RuleFor(x => x.AdminLastName).NotEmpty().WithMessage("Admin last name is required.").WithErrorCode("AdminLastNameRequired");

                RuleFor(x => x.AdminEmail)
                    .NotEmpty().
                    WithMessage("Admin email is required.")
                    .WithErrorCode("AdminEmailRequired")
                    .EmailAddress()
                    .WithMessage("Admin email must be a valid email address.")
                    .WithErrorCode("AdminEmailInvalid");

                RuleFor(x => x.Password).NotEmpty()
                    .WithMessage("Password is required.")
                    .WithErrorCode("PasswordRequired")
                    .Must(PasswordFormatValidator.IsPasswordValid)
                    .WithMessage("Password must contain at least one lowercase letter, one uppercase letter, one special character, and one digit.")
                    .WithErrorCode("PasswordInvalid");
            }

        }
    }
}
