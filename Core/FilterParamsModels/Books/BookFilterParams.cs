using System.ComponentModel.DataAnnotations;
using Core.Entities.Books;
using Core.Errors;

namespace Core.FilterParamsModels.Books;

public sealed class BookFilterParams : BaseFilterParams
{
    [StringLength(Book.MaxTitleLength, ErrorMessageResourceType = typeof(ErrorMessages),
        ErrorMessageResourceName = nameof(ErrorMessages.MaxLength))]
    public string? Title { get; set; }

    [StringLength(Book.MaxAuthorLength, ErrorMessageResourceType = typeof(ErrorMessages),
        ErrorMessageResourceName = nameof(ErrorMessages.MaxLength))]
    public string? Author { get; set; }
}
