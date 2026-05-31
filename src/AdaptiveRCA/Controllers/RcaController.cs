using AdaptiveRCA.Models;
using AdaptiveRCA.Models.ViewModels;
using AdaptiveRCA.Services;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace AdaptiveRCA.Controllers;

public class RcaController : Controller
{
    private readonly ICopilotService _copilot;

    public RcaController(ICopilotService copilot) => _copilot = copilot;

    [HttpGet]
    public IActionResult Index() => View(new AnomalyInputViewModel
    {
        TimeRangeStart = DateTime.Now.AddDays(-7),
        TimeRangeEnd   = DateTime.Now
    });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Analyze(AnomalyInputViewModel input)
    {
        if (!ModelState.IsValid) return View("Index", input);

        var payload = await _copilot.AssessAsync(input);

        TempData["AssessmentJson"] = JsonSerializer.Serialize(payload);
        TempData["InputJson"]      = JsonSerializer.Serialize(input);

        return RedirectToAction("Result", new { id = payload.AssessmentId });
    }

    [HttpGet]
    public IActionResult Result(Guid id)
    {
        var payloadJson = TempData["AssessmentJson"]?.ToString();
        var inputJson   = TempData["InputJson"]?.ToString();

        if (payloadJson == null)
            return RedirectToAction("Index");

        var payload = JsonSerializer.Deserialize<AssessmentPayload>(payloadJson)!;
        var input   = inputJson != null
            ? JsonSerializer.Deserialize<AnomalyInputViewModel>(inputJson)
            : null;

        var vm = new AssessmentResultViewModel
        {
            Payload       = payload,
            OriginalInput = input
        };

        return View(vm);
    }
}
