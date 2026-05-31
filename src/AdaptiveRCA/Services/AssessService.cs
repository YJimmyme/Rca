using System.Text.RegularExpressions;
using AdaptiveRCA.Models;
using AdaptiveRCA.Models.Enums;

namespace AdaptiveRCA.Services;

public partial class AssessService : IAssessService
{
    private static readonly string[] ForbiddenPatterns =
    [
        @"node_id:\s*[A-Z0-9_]+",
        @"\bevidence_score\b",
        @"\bcausal_path\b",
        @"\bpath_[abc]\b",
        @"sqlite://",
        @"knowledge_id:\s*[A-Z0-9]+",
        @"\bassessment_id\b",
        @"\bEvidenceScore\s*[:=]\s*[\d.]+"
    ];

    private static readonly HashSet<AssessmentAction> ValidActions =
    [
        AssessmentAction.ProvideCandidates,
        AssessmentAction.EscalateMultiagent,
        AssessmentAction.CreateWorkflowDraft,
        AssessmentAction.RequestMoreInfo
    ];

    private static readonly Dictionary<RcaPath, AssessmentAction[]> PathActions = new()
    {
        [RcaPath.A] = [AssessmentAction.ProvideCandidates, AssessmentAction.RequestMoreInfo],
        [RcaPath.B] = [AssessmentAction.EscalateMultiagent, AssessmentAction.RequestMoreInfo],
        [RcaPath.C] = [AssessmentAction.CreateWorkflowDraft, AssessmentAction.RequestMoreInfo],
    };

    public async Task<AssessmentPayload> ValidateAsync(AssessmentPayload payload)
    {
        await Task.CompletedTask;

        payload.ValidationErrors.Clear();

        // [1] Band legality
        if (!Enum.IsDefined(payload.Band))
        {
            payload.ValidationErrors.Add("非法 Band 值");
            payload.IsValid = false;
        }

        // [2] Action legality (path-action consistency)
        if (PathActions.TryGetValue(payload.Path, out var allowed) && !allowed.Contains(payload.Action))
        {
            payload.ValidationErrors.Add($"Path {payload.Path} 不允許 Action {payload.Action}");
            payload.IsValid = false;
        }

        // [3] Approval flag enforcement for Path C
        if (payload.Path == RcaPath.C && !payload.RequiresApproval)
        {
            payload.RequiresApproval = true;
        }

        // [4] Evidence sufficiency: Path A must have score >= 0.5
        if (payload.Path == RcaPath.A && payload.EvidenceScore < 0.5)
        {
            payload.Path = RcaPath.B;
            payload.Band = BandLevel.B;
            payload.Action = AssessmentAction.EscalateMultiagent;
            payload.ValidationErrors.Add("Path A 證據不足 (score < 0.5)，已自動降級為 Path B");
        }

        // [5] Leak detection on final_answer
        payload.FinalAnswer = ScanAndSanitize(payload.FinalAnswer, payload.ValidationErrors);

        payload.IsValid = payload.IsValid && !payload.ValidationErrors.Any(e =>
            e.Contains("非法") || e.Contains("不允許"));

        return payload;
    }

    private static string ScanAndSanitize(string text, List<string> errors)
    {
        foreach (var pattern in ForbiddenPatterns)
        {
            var regex = new Regex(pattern, RegexOptions.IgnoreCase);
            if (regex.IsMatch(text))
            {
                errors.Add($"洩漏偵測：命中禁止模式 [{pattern}]，已遮蔽");
                text = regex.Replace(text, "[REDACTED]");
            }
        }
        return text;
    }
}
