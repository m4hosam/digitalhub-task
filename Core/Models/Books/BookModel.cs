namespace Core.Models.Books;

public sealed record BookModel(
    int Id,
    string Title,
    string Author,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    Guid Version) : IEntityModel<int>;
