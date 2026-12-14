using System.ComponentModel.DataAnnotations;
using Core.Errors;

namespace Core.FilterParamsModels;

public class PagingAndSortingParams : IValidatableObject
{
    public const int MaxPageSize = 100;

    [Range(1, int.MaxValue, ErrorMessageResourceType = typeof(ErrorMessages),
        ErrorMessageResourceName = nameof(ErrorMessages.Range))]
    public int PageNumber { get; set; } = 1;

    [Range(1, MaxPageSize, ErrorMessageResourceType = typeof(ErrorMessages),
        ErrorMessageResourceName = nameof(ErrorMessages.Range))]
    public int PageSize { get; set; } = 10;

    [StringLength(50, ErrorMessageResourceType = typeof(ErrorMessages),
        ErrorMessageResourceName = nameof(ErrorMessages.MaxLength))]
    public string? OrderBy { get; set; }

    [RegularExpression("(?i)^(asc|desc)$", ErrorMessageResourceType = typeof(ErrorMessages),
        ErrorMessageResourceName = nameof(ErrorMessages.SortDirection))]
    public string? SortDir { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if ((PageNumber - 1L) * PageSize > int.MaxValue)
        {
            yield return new ValidationResult(ErrorMessages.PageOffset, [nameof(PageNumber)]);
        }
    }
}
