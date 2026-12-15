namespace Core.Models;

public interface IEntityModel<out TKey>
{
    TKey Id { get; }
}
