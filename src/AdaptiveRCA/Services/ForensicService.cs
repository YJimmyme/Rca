using System.Text.Json;
using AdaptiveRCA.Data;
using AdaptiveRCA.Models;
using AdaptiveRCA.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace AdaptiveRCA.Services;

public class ForensicService : IForensicService
{
    private readonly RcaDbContext _db;

    public ForensicService(RcaDbContext db)
    {
        _db = db;
    }

    public async Task<BaselineResult?> GetBaselineStatsAsync(string equipmentId, DateTime? start, DateTime? end)
    {
        var baselines = await _db.EquipmentBaselines
            .Where(b => b.EquipmentId == equipmentId &&
                        (!start.HasValue || b.MeasuredAt >= start.Value) &&
                        (!end.HasValue || b.MeasuredAt <= end.Value))
            .ToListAsync();

        if (!baselines.Any()) return null;

        var vacuum = baselines.FirstOrDefault(b => b.ParameterName == "vacuum_pressure");
        if (vacuum == null) return null;

        return new BaselineResult
        {
            Mean = vacuum.Mean,
            StdDev = vacuum.StdDev,
            BaselineMean = vacuum.BaselineMean,
            BaselineStdDev = vacuum.BaselineStdDev,
            DeltaSigma = Math.Abs((vacuum.Mean - vacuum.BaselineMean) / (vacuum.BaselineStdDev + 0.001)),
            SampleCount = vacuum.SampleCount
        };
    }

    public async Task<List<CausalNodeResult>> QueryCausalGraphAsync(IEnumerable<string> keywords)
    {
        var allNodes = await _db.CausalNodes
            .Include(n => n.CauseEdges)
            .ThenInclude(e => e.EffectNode)
            .ToListAsync();

        var results = new List<CausalNodeResult>();

        foreach (var node in allNodes)
        {
            var nodeKeywords = JsonSerializer.Deserialize<List<string>>(node.Keywords) ?? new();
            var matchScore = keywords.Count(kw =>
                nodeKeywords.Any(nk => nk.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                                       kw.Contains(nk, StringComparison.OrdinalIgnoreCase)));

            if (matchScore > 0)
            {
                var maxEdgeWeight = node.CauseEdges.Any()
                    ? node.CauseEdges.Max(e => e.Weight)
                    : 0.5;

                results.Add(new CausalNodeResult
                {
                    Id = node.Id,
                    Label = node.Label,
                    Confidence = Math.Min(1.0, matchScore * 0.3 + maxEdgeWeight * 0.5),
                    Depth = node.CauseEdges.Count,
                    EvidenceType = node.Category == "equipment" ? "statistical" : "historical"
                });
            }
        }

        return results.OrderByDescending(r => r.Confidence).Take(5).ToList();
    }

    public async Task<List<KnowledgeHitResult>> RetrieveKnowledgeAsync(string description)
    {
        var items = await _db.KnowledgeItems.ToListAsync();
        var words = description.Split(' ', '、', '，', ',', '\n').Where(w => w.Length >= 2).ToArray();

        var results = new List<KnowledgeHitResult>();

        foreach (var item in items)
        {
            var tags = JsonSerializer.Deserialize<List<string>>(item.Tags) ?? new();
            var score = words.Count(w =>
                item.Title.Contains(w, StringComparison.OrdinalIgnoreCase) ||
                item.Content.Contains(w, StringComparison.OrdinalIgnoreCase) ||
                tags.Any(t => t.Contains(w, StringComparison.OrdinalIgnoreCase)));

            if (score > 0)
            {
                results.Add(new KnowledgeHitResult
                {
                    Id = item.Id,
                    Title = item.Title,
                    Excerpt = item.Content.Length > 120 ? item.Content[..120] + "…" : item.Content,
                    Relevance = Math.Min(1.0, score * 0.25)
                });
            }
        }

        return results.OrderByDescending(r => r.Relevance).Take(4).ToList();
    }

    public async Task<List<MaintenanceLog>> FetchMaintenanceLogAsync(string equipmentId, int days = 14)
    {
        await Task.CompletedTask;

        // Simulated maintenance log for PoC
        var logs = new List<MaintenanceLog>();
        if (equipmentId is "MC-A01" or "MC-B02")
        {
            logs.Add(new MaintenanceLog
            {
                LogId = $"PM-{equipmentId}-001",
                EquipmentId = equipmentId,
                Description = "定期預防保養（PM）：清潔吸嘴、更換過濾器、校正各軸",
                PerformedAt = DateTime.UtcNow.AddDays(-7)
            });
        }
        return logs.Where(l => l.DaysAgo <= days).ToList();
    }

    public async Task<ForensicSummary> BuildForensicSummaryAsync(
        string description, string? equipmentId, string? lineId,
        DateTime? start, DateTime? end, string[]? lotIds)
    {
        var keywords = ExtractKeywords(description);

        var baselineTask = equipmentId != null
            ? GetBaselineStatsAsync(equipmentId, start, end)
            : Task.FromResult<BaselineResult?>(null);

        var causalTask = QueryCausalGraphAsync(keywords);
        var knowledgeTask = RetrieveKnowledgeAsync(description);
        var maintenanceTask = equipmentId != null
            ? FetchMaintenanceLogAsync(equipmentId)
            : Task.FromResult(new List<MaintenanceLog>());

        await Task.WhenAll(baselineTask, causalTask, knowledgeTask, maintenanceTask);

        var baseline = await baselineTask;
        var causal = await causalTask;
        var knowledge = await knowledgeTask;
        var maintenance = await maintenanceTask;

        var crossLine = description.Contains("線別") || description.Contains("跨線") ||
                        !string.IsNullOrEmpty(lineId) && description.Contains("多條");
        var batchCount = lotIds?.Length ?? 0;
        var hasMaintenanceRecord = maintenance.Any();
        var recentMaintenanceDays = maintenance.Any() ? maintenance.Min(m => m.DaysAgo) : 999;

        var evidenceScore = CalculateEvidenceScore(baseline, causal, knowledge, crossLine, batchCount);
        var complexity = CalculateComplexity(hasMaintenanceRecord, crossLine, batchCount, causal, knowledge, recentMaintenanceDays);

        return new ForensicSummary
        {
            BaselineDelta = baseline?.DeltaSigma,
            CausalCandidates = causal,
            KnowledgeHits = knowledge,
            EvidenceScore = evidenceScore,
            ComplexitySignal = complexity,
            CrossLine = crossLine,
            HasMaintenanceRecord = hasMaintenanceRecord,
            RecentMaintenanceDays = recentMaintenanceDays == 999 ? 0 : recentMaintenanceDays,
            AffectedBatchCount = batchCount
        };
    }

    private static IEnumerable<string> ExtractKeywords(string description)
    {
        var stopWords = new HashSet<string> { "的", "是", "了", "在", "有", "和", "與", "或", "但", "不", "可能", "應該", "需要" };
        return description
            .Split(' ', '、', '，', ',', '。', '？', '！', '\n', '\r')
            .Select(w => w.Trim())
            .Where(w => w.Length >= 2 && !stopWords.Contains(w))
            .Distinct();
    }

    private static double CalculateEvidenceScore(
        BaselineResult? baseline, List<CausalNodeResult> causal,
        List<KnowledgeHitResult> knowledge, bool crossLine, int batchCount)
    {
        double score = 0;
        if (baseline != null) score += baseline.DeltaSigma > 1.5 ? 0.3 : 0.15;
        if (causal.Count >= 3) score += 0.3;
        else if (causal.Count >= 1) score += 0.15;
        if (knowledge.Count >= 2) score += 0.25;
        else if (knowledge.Count >= 1) score += 0.12;
        if (!crossLine) score += 0.1;
        if (batchCount > 0 && batchCount <= 3) score += 0.05;
        return Math.Min(1.0, score);
    }

    private static ComplexitySignal CalculateComplexity(
        bool hasMaintenanceRecord, bool crossLine, int batchCount,
        List<CausalNodeResult> causal, List<KnowledgeHitResult> knowledge,
        int recentMaintenanceDays)
    {
        int score = 0;
        if (hasMaintenanceRecord && recentMaintenanceDays <= 7) score += 1;
        if (crossLine) score += 2;
        if (causal.Any(c => c.Depth > 3)) score += 1;
        if (batchCount > 5) score += 1;
        if (knowledge.Count < 2) score += 1;
        return score switch { >= 4 => ComplexitySignal.High, >= 2 => ComplexitySignal.Medium, _ => ComplexitySignal.Low };
    }
}
