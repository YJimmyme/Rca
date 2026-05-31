using AdaptiveRCA.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AdaptiveRCA.Controllers;

public class HomeController : Controller
{
    private readonly RcaDbContext _db;

    public HomeController(RcaDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var stats = new
        {
            TotalCases      = await _db.RcaCases.CountAsync(),
            PathACount      = await _db.RcaCases.CountAsync(c => c.PathTaken == "A"),
            PathBCount      = await _db.RcaCases.CountAsync(c => c.PathTaken == "B"),
            PathCCount      = await _db.RcaCases.CountAsync(c => c.PathTaken == "C"),
            PendingWorkflows = await _db.WorkflowDrafts.CountAsync(w => w.Status == Models.Enums.WorkflowStatus.PendingApproval),
            PendingTasks    = await _db.KanbanTasks.CountAsync(t => t.Status == Models.Enums.KanbanTaskStatus.Queued || t.Status == Models.Enums.KanbanTaskStatus.Running),
        };
        ViewBag.Stats = stats;
        return View();
    }
}
