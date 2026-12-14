using System.ComponentModel.DataAnnotations;
using Core.Entities.Books;
using Core.Errors;

namespace Core.Models.Books;

public sealed class BookWriteModel
{
    [Required(ErrorMessageResourceType = typeof(ValidationMessages),
        ErrorMessageResourceName = nameof(ValidationMessages.Required))]
    [StringLength(Book.MaxTitleLength, ErrorMessageResourceType = typeof(ValidationMessages),
        ErrorMessageResourceName = nameof(ValidationMessages.MaxLength))]
    public required string Title { get; init; }

    [Required(ErrorMessageResourceType = typeof(ValidationMessages),
        ErrorMessageResourceName = nameof(ValidationMessages.Required))]
    [StringLength(Book.MaxAuthorLength, ErrorMessageResourceType = typeof(ValidationMessages),
        ErrorMessageResourceName = nameof(ValidationMessages.MaxLength))]
    public required string Author { get; init; }
}
