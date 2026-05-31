using System.ComponentModel.DataAnnotations;
using AdaptiveRCA.Models.Enums;

namespace AdaptiveRCA.Models.DB;

public class KanbanTaskRecord
{
    [Key, MaxLength(64)]
    public string TaskId { get; set; } = string.Empty;

    [Required, MaxLength(64)]
    public string Agent { get; set; } = string.Empty;

    public Guid CaseId { get; set; }

    public string InputJson { get; set; } = "{}";

    [MaxLength(16)]
    public string Priority { get; set; } = "normal";

    public KanbanTaskStatus Status { get; set; } = KanbanTaskStatus.Queued;

    public string ResultJson { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
