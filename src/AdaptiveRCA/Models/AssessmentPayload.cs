using AdaptiveRCA.Models.Enums;

namespace AdaptiveRCA.Models;

public class AssessmentPayload
{
    public Guid AssessmentId { get; set; } = Guid.NewGuid();
    public Guid CaseId { get; set; }
    public RcaPath Path { get; set; }
    public BandLevel Band { get; set; }
    public AssessmentAction Action { get; set; }
    public double EvidenceScore { get; set; }
    public bool RequiresApproval { get; set; }
    public string FinalAnswer { get; set; } = string.Empty;
    public ForensicSummary ForensicSummary { get; set; } = new();
    public PathAOutput? PathAOutput { get; set; }
    public WorkflowDraftModel? WorkflowDraft { get; set; }
    public List<KanbanTaskItem> KanbanTasks { get; set; } = new();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<string> ValidationErrors { get; set; } = new();
    public bool IsValid { get; set; } = true;
}

public class PathAOutput
{
    public RcaPath Path { get; set; } = RcaPath.A;
    public List<RootCauseCandidate> Candidates { get; set; } = new();
    public string ConfidenceLevel { get; set; } = "medium";
    public string NextAction { get; set; } = "verify_on_site";
}

public class RootCauseCandidate
{
    public string Description { get; set; } = string.Empty;
    public List<string> EvidenceBasis { get; set; } = new();
    public string SuggestedCheck { get; set; } = string.Empty;
}

public class WorkflowDraftModel
{
    public Guid DraftId { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<WorkflowTaskItem> Tasks { get; set; } = new();
    public bool RequiresApproval { get; set; } = true;
    public WorkflowStatus Status { get; set; } = WorkflowStatus.PendingApproval;
}

public class WorkflowTaskItem
{
    public int Step { get; set; }
    public string Agent { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Dictionary<string, string> Inputs { get; set; } = new();
    public List<int> DependsOn { get; set; } = new();
    public string EstimatedDuration { get; set; } = "5m";
}

public class KanbanTaskItem
{
    public string TaskId { get; set; } = Guid.NewGuid().ToString("N")[..12];
    public string Agent { get; set; } = string.Empty;
    public Guid CaseId { get; set; }
    public Dictionary<string, object> Input { get; set; } = new();
    public string Priority { get; set; } = "normal";
    public KanbanTaskStatus Status { get; set; } = KanbanTaskStatus.Queued;
    public Dictionary<string, object>? Result { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
}
