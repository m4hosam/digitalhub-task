using System.ComponentModel.DataAnnotations;
using Core.Entities.Books;
using Core.Errors;

namespace Core.Models.Books;

public sealed class BookWriteModel
{
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.Required))]
    [StringLength(Book.MaxTitleLength, ErrorMessageResourceType = typeof(ErrorMessages),
        ErrorMessageResourceName = nameof(ErrorMessages.MaxLength))]
    public required string Title { get; init; }

    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.Required))]
    [StringLength(Book.MaxAuthorLength, ErrorMessageResourceType = typeof(ErrorMessages),
        ErrorMessageResourceName = nameof(ErrorMessages.MaxLength))]
    public required string Author { get; init; }
}
