using AdaptiveRCA.Models.Enums;

namespace AdaptiveRCA.Models.ViewModels;

public class AssessmentResultViewModel
{
    public AssessmentPayload Payload { get; set; } = new();
    public string PathLabel => Payload.Path switch
    {
        RcaPath.A => "Path A：快速候選根因",
        RcaPath.B => "Path B：多代理交叉驗證",
        RcaPath.C => "Path C：Agentic Workflow 草案",
        _ => "未知路徑"
    };
    public string BandBadgeClass => Payload.Band switch
    {
        BandLevel.A => "bg-success",
        BandLevel.B => "bg-warning text-dark",
        BandLevel.C => "bg-danger",
        _ => "bg-secondary"
    };
    public string PathBadgeClass => Payload.Path switch
    {
        RcaPath.A => "bg-success",
        RcaPath.B => "bg-warning text-dark",
        RcaPath.C => "bg-danger",
        _ => "bg-secondary"
    };
    public string EvidenceScorePercent => $"{Payload.EvidenceScore * 100:F0}%";
    public string EvidenceBarClass => Payload.EvidenceScore switch
    {
        >= 0.7 => "bg-success",
        >= 0.5 => "bg-warning",
        _ => "bg-danger"
    };
    public AnomalyInputViewModel? OriginalInput { get; set; }
}
