using Core.Entities.Books;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configuration;

public sealed class BookConfiguration : IEntityTypeConfiguration<Book>
{
    public void Configure(EntityTypeBuilder<Book> builder)
    {
        builder.ToTable("Books");
        builder.HasKey(book => book.Id);
        builder.Property(book => book.Title).HasMaxLength(Book.MaxTitleLength).IsRequired();
        builder.Property(book => book.Author).HasMaxLength(Book.MaxAuthorLength).IsRequired();
    }
}
