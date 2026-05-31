using System.Text.Json;
using AdaptiveRCA.Data;
using AdaptiveRCA.Models;
using AdaptiveRCA.Models.DB;
using AdaptiveRCA.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace AdaptiveRCA.Services;

public class KanbanService : IKanbanService
{
    private readonly RcaDbContext _db;

    public KanbanService(RcaDbContext db) => _db = db;

    public async Task<KanbanTaskItem> DispatchTaskAsync(KanbanTaskItem task)
    {
        var record = new KanbanTaskRecord
        {
            TaskId = task.TaskId,
            Agent = task.Agent,
            CaseId = task.CaseId,
            InputJson = JsonSerializer.Serialize(task.Input),
            Priority = task.Priority,
            Status = KanbanTaskStatus.Queued,
            CreatedAt = DateTime.UtcNow
        };
        _db.KanbanTasks.Add(record);
        await _db.SaveChangesAsync();

        // Simulate async agent execution for PoC
        _ = Task.Run(async () => await SimulateExecutionAsync(task.TaskId));

        task.Status = KanbanTaskStatus.Queued;
        return task;
    }

    public async Task<KanbanTaskItem?> GetTaskStatusAsync(string taskId)
    {
        var record = await _db.KanbanTasks.FindAsync(taskId);
        return record == null ? null : MapToItem(record);
    }

    public async Task<List<KanbanTaskItem>> GetTasksByCaseAsync(Guid caseId)
    {
        var records = await _db.KanbanTasks
            .Where(t => t.CaseId == caseId)
            .OrderBy(t => t.CreatedAt)
            .ToListAsync();
        return records.Select(MapToItem).ToList();
    }

    public async Task<List<KanbanTaskItem>> GetAllTasksAsync(int page = 1, int pageSize = 20)
    {
        var records = await _db.KanbanTasks
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
        return records.Select(MapToItem).ToList();
    }

    private async Task SimulateExecutionAsync(string taskId)
    {
        await Task.Delay(TimeSpan.FromSeconds(Random.Shared.Next(3, 10)));

        var record = await _db.KanbanTasks.FindAsync(taskId);
        if (record == null) return;

        record.Status = KanbanTaskStatus.Running;
        await _db.SaveChangesAsync();

        await Task.Delay(TimeSpan.FromSeconds(Random.Shared.Next(5, 20)));

        record.Status = KanbanTaskStatus.Done;
        record.ResultJson = JsonSerializer.Serialize(GenerateSimulatedResult(record.Agent));
        record.CompletedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    private static Dictionary<string, object> GenerateSimulatedResult(string agent) => agent switch
    {
        "analytical-tool"       => new() { ["summary"] = "統計分析完成：量測值偏離 baseline 1.8σ，近 7 天呈下降趨勢", ["trend"] = "declining", ["sigma"] = 1.8 },
        "causal-graph-drafting" => new() { ["summary"] = "因果圖延伸完成：新增 2 個高信心節點，吸嘴劣化路徑強化",       ["new_nodes"] = 2 },
        "knowledge-retrieval"   => new() { ["summary"] = "找到 3 筆高相關歷史案例，建議參考 CASE-2024-031",          ["hit_count"] = 3 },
        _                       => new() { ["summary"] = "Agent 執行完成" }
    };

    private static KanbanTaskItem MapToItem(KanbanTaskRecord r) => new()
    {
        TaskId = r.TaskId,
        Agent = r.Agent,
        CaseId = r.CaseId,
        Priority = r.Priority,
        Status = r.Status,
        CreatedAt = r.CreatedAt,
        CompletedAt = r.CompletedAt,
        Result = string.IsNullOrEmpty(r.ResultJson)
            ? null
            : JsonSerializer.Deserialize<Dictionary<string, object>>(r.ResultJson)
    };
}
