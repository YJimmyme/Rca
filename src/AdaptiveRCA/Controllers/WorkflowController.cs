using AdaptiveRCA.Data;
using AdaptiveRCA.Models.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using AdaptiveRCA.Models;

namespace AdaptiveRCA.Controllers;

public class WorkflowController : Controller
{
    private readonly RcaDbContext _db;

    public WorkflowController(RcaDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Index(string? status)
    {
        var query = _db.WorkflowDrafts.AsQueryable();

        if (Enum.TryParse<WorkflowStatus>(status, out var parsedStatus))
            query = query.Where(w => w.Status == parsedStatus);

        var drafts = await query
            .OrderByDescending(w => w.CreatedAt)
            .ToListAsync();

        ViewBag.CurrentStatus = status;
        ViewBag.StatusOptions = Enum.GetValues<WorkflowStatus>();
        return View(drafts);
    }

    [HttpGet]
    public async Task<IActionResult> Detail(Guid id)
    {
        var draft = await _db.WorkflowDrafts.FindAsync(id);
        if (draft == null) return NotFound();

        var tasks = JsonSerializer.Deserialize<List<WorkflowTaskItem>>(draft.TasksJson)
                    ?? new List<WorkflowTaskItem>();

        ViewBag.Tasks = tasks;
        return View(draft);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(Guid id)
    {
        var draft = await _db.WorkflowDrafts.FindAsync(id);
        if (draft == null) return NotFound();

        if (draft.Status != WorkflowStatus.PendingApproval)
        {
            TempData["Error"] = "此 Workflow 狀態不允許核准操作。";
            return RedirectToAction("Detail", new { id });
        }

        draft.Status     = WorkflowStatus.Approved;
        draft.ApprovedBy = "engineer@example.com";
        draft.ApprovedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Workflow 已核准，任務將由 Agent Pool 執行。";
        return RedirectToAction("Detail", new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(Guid id, string? reason)
    {
        var draft = await _db.WorkflowDrafts.FindAsync(id);
        if (draft == null) return NotFound();

        if (draft.Status != WorkflowStatus.PendingApproval)
        {
            TempData["Error"] = "此 Workflow 狀態不允許拒絕操作。";
            return RedirectToAction("Detail", new { id });
        }

        draft.Status = WorkflowStatus.Rejected;
        await _db.SaveChangesAsync();

        TempData["Warning"] = $"Workflow 已拒絕。{(string.IsNullOrEmpty(reason) ? "" : $"原因：{reason}")}";
        return RedirectToAction("Index");
    }
}
