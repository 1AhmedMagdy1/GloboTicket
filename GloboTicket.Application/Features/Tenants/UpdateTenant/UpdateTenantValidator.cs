using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;

namespace GloboTicket.Application.Features.Tenants.UpdateTenant
{
    public class UpdateTenantValidator:AbstractValidator<UpdateTenantCommand>
    {
        public UpdateTenantValidator()
        {

            RuleFor(x => x.Name)
              .MaximumLength(100).WithMessage("Tenant name must not exceed 100 characters.").WithErrorCode("TenantNameMaxLength")
              .When(x => !string.IsNullOrEmpty(x.Name));

            RuleFor(x => x.ContactPhone)
               .MaximumLength(15).WithMessage("Contact phone must not exceed 15 characters.").WithErrorCode("ContactPhoneMaxLength")
               .When(x => !string.IsNullOrEmpty(x.ContactPhone));

            RuleFor(x => x.ContactEmail)
                .EmailAddress()
                .WithMessage("Contact email must be a valid email address.")
                .WithErrorCode("ContactEmailInvalid")
                .When(x => !string.IsNullOrEmpty(x.ContactEmail));
            RuleFor(x => x.ContactEmail)
                .MaximumLength(100).WithMessage("Contact email must not exceed 100 characters.").WithErrorCode("ContactEmailMaxLength")
                .When(x => !string.IsNullOrEmpty(x.ContactEmail));


            RuleFor(x => x.Description)
                .MaximumLength(500).WithMessage("Description must not exceed 500 characters.").WithErrorCode("DescriptionMaxLength")
                .When(x => !string.IsNullOrEmpty(x.Description));
        }
    }
    
    
}
