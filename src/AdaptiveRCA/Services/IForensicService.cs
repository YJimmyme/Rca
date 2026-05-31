using AdaptiveRCA.Models;

namespace AdaptiveRCA.Services;

public interface IForensicService
{
    Task<BaselineResult?> GetBaselineStatsAsync(string equipmentId, DateTime? start, DateTime? end);
    Task<List<CausalNodeResult>> QueryCausalGraphAsync(IEnumerable<string> keywords);
    Task<List<KnowledgeHitResult>> RetrieveKnowledgeAsync(string description);
    Task<List<MaintenanceLog>> FetchMaintenanceLogAsync(string equipmentId, int days = 14);
    Task<ForensicSummary> BuildForensicSummaryAsync(
        string description, string? equipmentId, string? lineId,
        DateTime? start, DateTime? end, string[]? lotIds);
}
