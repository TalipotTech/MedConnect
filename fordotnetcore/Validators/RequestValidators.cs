using FluentValidation;
using MedConnect.Api.Services;

namespace MedConnect.Api.Validators;

public class CreatePatientRequestValidator : AbstractValidator<CreatePatientRequest>
{
    public CreatePatientRequestValidator()
    {
        RuleFor(x => x.Phone)
            .NotEmpty()
            .WithMessage("Phone number is required")
            .Matches(@"^\+?[1-9]\d{1,14}$")
            .WithMessage("Invalid phone number format");
        
        RuleFor(x => x.FullName)
            .NotEmpty()
            .WithMessage("Full name is required")
            .MaximumLength(100)
            .WithMessage("Name cannot exceed 100 characters");
        
        RuleFor(x => x.DateOfBirth)
            .LessThan(DateTime.UtcNow)
            .When(x => x.DateOfBirth.HasValue)
            .WithMessage("Date of birth must be in the past");
        
        RuleFor(x => x.Gender)
            .Must(g => string.IsNullOrEmpty(g) || new[] { "Male", "Female", "Other" }.Contains(g))
            .WithMessage("Gender must be Male, Female, or Other");
    }
}

public class SharePrescriptionRequestValidator : AbstractValidator<SharePrescriptionRequest>
{
    public SharePrescriptionRequestValidator()
    {
        RuleFor(x => x.PrescriptionId)
            .GreaterThan(0)
            .WithMessage("Invalid prescription ID");
        
        RuleFor(x => x.PharmacyId)
            .GreaterThan(0)
            .WithMessage("Invalid pharmacy ID");
        
        RuleFor(x => x.DeliveryAddress)
            .MaximumLength(500)
            .When(x => !string.IsNullOrEmpty(x.DeliveryAddress))
            .WithMessage("Delivery address cannot exceed 500 characters");
    }
}
