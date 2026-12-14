namespace Core.Models;

public sealed record EntityUpdate<TKey, TWrite>(TKey Id, Guid Version, TWrite Value) where TKey : notnull;
