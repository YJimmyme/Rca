using System.ComponentModel.DataAnnotations;
using AdaptiveRCA.Models.Enums;

namespace AdaptiveRCA.Models.DB;

public class WorkflowDraftRecord
{
    [Key]
    public Guid DraftId { get; set; } = Guid.NewGuid();

    public Guid CaseId { get; set; }

    [Required, MaxLength(256)]
    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string TasksJson { get; set; } = "[]";

    public WorkflowStatus Status { get; set; } = WorkflowStatus.PendingApproval;

    [MaxLength(128)]
    public string CreatedBy { get; set; } = "copilot";

    [MaxLength(128)]
    public string ApprovedBy { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
}
