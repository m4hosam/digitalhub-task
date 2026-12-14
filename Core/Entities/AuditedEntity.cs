using System.ComponentModel.DataAnnotations;

namespace Core.Entities;

public abstract class AuditedEntity<TKey> : IAuditedEntity where TKey : notnull
{
    public TKey Id { get; set; } = default!;
    public DateTime CreatedAtUtc { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public string? UpdatedBy { get; set; }

    [ConcurrencyCheck]
    public Guid Version { get; set; }
}
