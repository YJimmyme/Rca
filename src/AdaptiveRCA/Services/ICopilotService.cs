using AdaptiveRCA.Models;
using AdaptiveRCA.Models.ViewModels;

namespace AdaptiveRCA.Services;

public interface ICopilotService
{
    Task<AssessmentPayload> AssessAsync(AnomalyInputViewModel input);
}
