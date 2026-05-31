using AdaptiveRCA.Services;
using Microsoft.AspNetCore.Mvc;

namespace AdaptiveRCA.Controllers;

public class KanbanController : Controller
{
    private readonly IKanbanService _kanban;

    public KanbanController(IKanbanService kanban) => _kanban = kanban;

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1)
    {
        var tasks = await _kanban.GetAllTasksAsync(page, 20);
        ViewBag.Page = page;
        return View(tasks);
    }

    [HttpGet]
    public async Task<IActionResult> Detail(string id)
    {
        var task = await _kanban.GetTaskStatusAsync(id);
        if (task == null) return NotFound();
        return View(task);
    }

    [HttpGet]
    public async Task<IActionResult> StatusApi(string id)
    {
        var task = await _kanban.GetTaskStatusAsync(id);
        if (task == null) return NotFound();
        return Json(new { status = task.Status.ToString(), completedAt = task.CompletedAt });
    }
}
