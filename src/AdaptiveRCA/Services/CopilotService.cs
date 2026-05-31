using System.Text;
using AdaptiveRCA.Data;
using AdaptiveRCA.Models;
using AdaptiveRCA.Models.DB;
using AdaptiveRCA.Models.Enums;
using AdaptiveRCA.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace AdaptiveRCA.Services;

public class CopilotService : ICopilotService
{
    private readonly IForensicService _forensic;
    private readonly IAssessService _assess;
    private readonly IKanbanService _kanban;
    private readonly RcaDbContext _db;

    public CopilotService(
        IForensicService forensic, IAssessService assess,
        IKanbanService kanban, RcaDbContext db)
    {
        _forensic = forensic;
        _assess = assess;
        _kanban = kanban;
        _db = db;
    }

    public async Task<AssessmentPayload> AssessAsync(AnomalyInputViewModel input)
    {
        // Step 2: Quick forensics
        var lotIds = input.LotIds?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var summary = await _forensic.BuildForensicSummaryAsync(
            input.AnomalyDescription,
            input.EquipmentId,
            input.LineId,
            input.TimeRangeStart,
            input.TimeRangeEnd,
            lotIds);

        // Step 5: Determine path
        var path = SelectPath(summary);

        var payload = new AssessmentPayload
        {
            CaseId = Guid.NewGuid(),
            ForensicSummary = summary,
            EvidenceScore = summary.EvidenceScore,
            Path = path,
        };

        // Step 6: Generate output by path
        switch (path)
        {
            case RcaPath.A:
                BuildPathA(payload, summary, input);
                break;
            case RcaPath.B:
                await BuildPathB(payload, summary, input);
                break;
            case RcaPath.C:
                BuildPathC(payload, summary, input);
                break;
        }

        // Step 7: Guardrail validation
        payload = await _assess.ValidateAsync(payload);

        // Step 8: Persist to DB
        await PersistCaseAsync(payload, input);

        return payload;
    }

    private static RcaPath SelectPath(ForensicSummary summary)
    {
        if (summary.CrossLine || summary.ComplexitySignal == ComplexitySignal.High)
            return RcaPath.C;
        if (summary.EvidenceScore >= 0.7 && summary.ComplexitySignal == ComplexitySignal.Low)
            return RcaPath.A;
        return RcaPath.B;
    }

    private static void BuildPathA(AssessmentPayload p, ForensicSummary s, AnomalyInputViewModel input)
    {
        p.Band = BandLevel.A;
        p.Action = AssessmentAction.ProvideCandidates;
        p.RequiresApproval = false;

        var candidates = s.CausalCandidates
            .Take(3)
            .Select((c, i) => new RootCauseCandidate
            {
                Description = c.Label,
                EvidenceBasis = BuildEvidenceBasis(c, s),
                SuggestedCheck = SuggestCheck(c.Id)
            }).ToList();

        p.PathAOutput = new PathAOutput
        {
            Path = RcaPath.A,
            Candidates = candidates,
            ConfidenceLevel = s.EvidenceScore >= 0.8 ? "high" : "medium",
            NextAction = "verify_on_site"
        };

        p.FinalAnswer = BuildPathAAnswer(candidates, s, input);
    }

    private async Task BuildPathB(AssessmentPayload p, ForensicSummary s, AnomalyInputViewModel input)
    {
        p.Band = BandLevel.B;
        p.Action = AssessmentAction.EscalateMultiagent;
        p.RequiresApproval = false;

        var tasks = new[]
        {
            new KanbanTaskItem { Agent = "analytical-tool",       CaseId = p.CaseId, Priority = "high",   Input = new() { ["type"] = "statistical_analysis", ["equipment_id"] = input.EquipmentId ?? "" } },
            new KanbanTaskItem { Agent = "causal-graph-drafting", CaseId = p.CaseId, Priority = "normal", Input = new() { ["type"] = "causal_extension",    ["description"] = input.AnomalyDescription } },
            new KanbanTaskItem { Agent = "knowledge-retrieval",   CaseId = p.CaseId, Priority = "normal", Input = new() { ["type"] = "deep_retrieval",       ["query"] = input.AnomalyDescription } },
        };

        var dispatched = new List<KanbanTaskItem>();
        foreach (var t in tasks)
            dispatched.Add(await _kanban.DispatchTaskAsync(t));

        p.KanbanTasks = dispatched;
        p.FinalAnswer = BuildPathBAnswer(s, dispatched, input);
    }

    private static void BuildPathC(AssessmentPayload p, ForensicSummary s, AnomalyInputViewModel input)
    {
        p.Band = BandLevel.C;
        p.Action = AssessmentAction.CreateWorkflowDraft;
        p.RequiresApproval = true;

        var draft = new WorkflowDraftModel
        {
            DraftId = Guid.NewGuid(),
            Title = $"RCA 調查：{input.AnomalyDescription[..Math.Min(40, input.AnomalyDescription.Length)]}",
            Description = $"針對 {input.EquipmentId ?? "未指定設備"} 的複雜異常，產生多步驟調查 workflow。",
            Status = WorkflowStatus.PendingApproval,
            RequiresApproval = true,
            Tasks = new List<WorkflowTaskItem>
            {
                new() { Step = 1, Agent = "analytical-tool",       Description = "比對各線別近 14 天 baseline 差異，產出統計報告", DependsOn = new(), EstimatedDuration = "5m" },
                new() { Step = 2, Agent = "knowledge-retrieval",   Description = "查詢歷史類似跨線別異常案例與 SOP",             DependsOn = new(), EstimatedDuration = "3m" },
                new() { Step = 3, Agent = "causal-graph-drafting", Description = "依 Step 1/2 結果更新因果圖，標記高信心節點", DependsOn = new List<int> { 1, 2 }, EstimatedDuration = "5m" },
            }
        };

        if (s.HasMaintenanceRecord)
        {
            draft.Tasks.Add(new WorkflowTaskItem
            {
                Step = 4, Agent = "analytical-tool",
                Description = "分析保養前後設備參數變化，確認復歸狀態",
                DependsOn = new List<int> { 1 },
                EstimatedDuration = "4m"
            });
        }

        p.WorkflowDraft = draft;
        p.FinalAnswer = BuildPathCAnswer(draft, s, input);
    }

    private static List<string> BuildEvidenceBasis(CausalNodeResult c, ForensicSummary s)
    {
        var basis = new List<string>();
        if (s.BaselineDelta.HasValue && s.BaselineDelta > 1.0)
            basis.Add($"量測值偏離 baseline {s.BaselineDelta:F1}σ");
        if (s.HasMaintenanceRecord)
            basis.Add($"{s.RecentMaintenanceDays} 天前有保養紀錄");
        var hit = s.KnowledgeHits.FirstOrDefault();
        if (hit != null)
            basis.Add($"知識庫：{hit.Title}");
        basis.Add($"因果圖信心度 {c.Confidence:P0}");
        return basis;
    }

    private static string SuggestCheck(string nodeId) => nodeId switch
    {
        "vacuum_low"       => "現場確認真空壓力值，比對保養前後讀值",
        "nozzle_wear"      => "檢查吸嘴端面磨損狀況，必要時更換",
        "maintenance_diff" => "確認保養後復歸測試是否達標（連續 20 次無誤）",
        "vacuum_pump_fail" => "確認真空泵浦運作狀態與壓力輸出",
        "pick_error"       => "比對 pick error 發生時序與設備參數",
        _                  => "查閱相關 SOP 並進行現場確認"
    };

    private static string BuildPathAAnswer(List<RootCauseCandidate> candidates, ForensicSummary s, AnomalyInputViewModel input)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"依目前取證結果（取證充分度 {s.EvidenceScore:P0}），最可能的根因方向為：");
        sb.AppendLine();
        for (int i = 0; i < candidates.Count; i++)
        {
            var c = candidates[i];
            sb.AppendLine($"{i + 1}. **{c.Description}**");
            sb.AppendLine($"   佐證：{string.Join("；", c.EvidenceBasis)}");
            sb.AppendLine($"   建議確認：{c.SuggestedCheck}");
            sb.AppendLine();
        }
        sb.AppendLine("請現場確認後回報結果，或選擇升級多代理交叉驗證。");
        return sb.ToString();
    }

    private static string BuildPathBAnswer(ForensicSummary s, List<KanbanTaskItem> tasks, AnomalyInputViewModel input)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"初步取證顯示取證充分度為 {s.EvidenceScore:P0}，複雜度為 {s.ComplexitySignal}，單一路徑尚不足以確認根因。");
        sb.AppendLine();
        sb.AppendLine("已啟動多代理交叉驗證：");
        foreach (var t in tasks)
            sb.AppendLine($"- **{t.Agent}** — 任務 {t.TaskId}（{t.Status}）");
        sb.AppendLine();
        sb.AppendLine("各 agent 完成後將整合結果，提供更精確的根因候選清單。");
        return sb.ToString();
    }

    private static string BuildPathCAnswer(WorkflowDraftModel draft, ForensicSummary s, AnomalyInputViewModel input)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"此異常複雜度較高（{s.ComplexitySignal}）{(s.CrossLine ? "，且涉及跨線別" : "")}，已產生調查 Workflow 草案。");
        sb.AppendLine();
        sb.AppendLine($"**草案標題：** {draft.Title}");
        sb.AppendLine();
        sb.AppendLine("**調查步驟：**");
        foreach (var t in draft.Tasks)
            sb.AppendLine($"  Step {t.Step}. [{t.Agent}] {t.Description}（預計 {t.EstimatedDuration}）");
        sb.AppendLine();
        sb.AppendLine("⚠️ 此 Workflow 需人工核准後才能執行。請至 Workflow 管理頁面進行核准。");
        return sb.ToString();
    }

    private async Task PersistCaseAsync(AssessmentPayload payload, AnomalyInputViewModel input)
    {
        var rcaCase = new RcaCase
        {
            CaseId = payload.CaseId,
            AnomalyDescription = input.AnomalyDescription,
            PathTaken = payload.Path.ToString(),
            EquipmentId = input.EquipmentId ?? string.Empty,
            LineId = input.LineId ?? string.Empty,
            AssessmentJson = JsonSerializer.Serialize(payload),
            CreatedAt = DateTime.UtcNow
        };
        _db.RcaCases.Add(rcaCase);

        if (payload.WorkflowDraft != null)
        {
            var draft = new WorkflowDraftRecord
            {
                DraftId = payload.WorkflowDraft.DraftId,
                CaseId = payload.CaseId,
                Title = payload.WorkflowDraft.Title,
                Description = payload.WorkflowDraft.Description,
                TasksJson = JsonSerializer.Serialize(payload.WorkflowDraft.Tasks),
                Status = WorkflowStatus.PendingApproval,
                CreatedAt = DateTime.UtcNow
            };
            _db.WorkflowDrafts.Add(draft);
        }

        await _db.SaveChangesAsync();
    }
}
