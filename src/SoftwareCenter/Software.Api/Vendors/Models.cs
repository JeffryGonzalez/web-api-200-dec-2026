using System.ComponentModel.DataAnnotations;

namespace Software.Api.Vendors;

public record VendorDetailsModel
{
    public Guid Id { get; set; }
    public required string Name { get; init; }
    public required string Url { get; init; }
    public required VendorPointOfContact PointOfContact { get; init; }
}

[AtLeastOneOf(nameof(Email), nameof(Phone))]
public record VendorPointOfContact
{
    [Required]
    public string Name { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Phone { get; init;  } = string.Empty;


}

public record VendorCreateModel
{
    [MinLength(5), MaxLength(100)]
    public required string Name { get; init;  }
    [Url]
    [Required]
    public string Url { get; init; } = string.Empty;
    [Required]
    public required VendorPointOfContact PointOfContact { get; init; } 
}

public record VendorSummaryModel
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required string Url { get; init; }
}

public record VendorSummary
{
    public required IReadOnlyList<VendorSummaryModel> Vendors { get; init; }
    public required int Page  { get; init; }
    public required int PageSize { get; init; } 
}


[AttributeUsage(AttributeTargets.Class)]
public class AtLeastOneOfAttribute(params string[] propertyNames) : ValidationAttribute
{
    public string[] PropertyNames { get; } = propertyNames;

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        var hasOne = PropertyNames.Any(name =>
            !string.IsNullOrWhiteSpace(value?.GetType().GetProperty(name)?.GetValue(value) as string));

        return hasOne
            ? ValidationResult.Success
            : new ValidationResult($"We need at least one of: {string.Join(", ", PropertyNames)}.", PropertyNames);
    }
}