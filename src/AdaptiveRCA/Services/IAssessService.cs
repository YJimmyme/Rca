using AdaptiveRCA.Models;

namespace AdaptiveRCA.Services;

public interface IAssessService
{
    Task<AssessmentPayload> ValidateAsync(AssessmentPayload payload);
}
