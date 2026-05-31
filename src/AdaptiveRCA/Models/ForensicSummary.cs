using AdaptiveRCA.Models.Enums;

namespace AdaptiveRCA.Models;

public class ForensicSummary
{
    public double? BaselineDelta { get; set; }
    public List<CausalNodeResult> CausalCandidates { get; set; } = new();
    public List<KnowledgeHitResult> KnowledgeHits { get; set; } = new();
    public double EvidenceScore { get; set; }
    public ComplexitySignal ComplexitySignal { get; set; }
    public bool CrossLine { get; set; }
    public bool HasMaintenanceRecord { get; set; }
    public int RecentMaintenanceDays { get; set; }
    public int AffectedBatchCount { get; set; }
}

public class CausalNodeResult
{
    public string Id { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public double Confidence { get; set; }
    public int Depth { get; set; }
    public string EvidenceType { get; set; } = "historical";
}

public class KnowledgeHitResult
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Excerpt { get; set; } = string.Empty;
    public double Relevance { get; set; }
}

public class BaselineResult
{
    public double Mean { get; set; }
    public double StdDev { get; set; }
    public double BaselineMean { get; set; }
    public double BaselineStdDev { get; set; }
    public double DeltaSigma { get; set; }
    public int SampleCount { get; set; }
}

public class MaintenanceLog
{
    public string LogId { get; set; } = string.Empty;
    public string EquipmentId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime PerformedAt { get; set; }
    public int DaysAgo => (DateTime.UtcNow - PerformedAt).Days;
}
