namespace Core.Entities.Books;

public sealed class Book : TransactionEntityBase
{
    public const int MaxTitleLength = 200;
    public const int MaxAuthorLength = 100;

    public required string Title { get; set; }
    public required string Author { get; set; }
}
