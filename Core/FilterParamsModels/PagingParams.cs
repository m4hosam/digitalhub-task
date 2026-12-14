using System.ComponentModel.DataAnnotations;
using Core.Errors;

namespace Core.FilterParamsModels;

public sealed class PagingParams : IValidatableObject
{
    public const int MaxPageSize = 100;

    [Range(1, int.MaxValue, ErrorMessageResourceType = typeof(ValidationMessages),
        ErrorMessageResourceName = nameof(ValidationMessages.Range))]
    public int PageNumber { get; set; } = 1;

    [Range(1, MaxPageSize, ErrorMessageResourceType = typeof(ValidationMessages),
        ErrorMessageResourceName = nameof(ValidationMessages.Range))]
    public int PageSize { get; set; } = 10;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if ((PageNumber - 1L) * PageSize > int.MaxValue)
        {
            yield return new ValidationResult(ValidationMessages.PageOffset, [nameof(PageNumber)]);
        }
    }
}
