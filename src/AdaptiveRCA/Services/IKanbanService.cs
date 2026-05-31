using AdaptiveRCA.Models;

namespace AdaptiveRCA.Services;

public interface IKanbanService
{
    Task<KanbanTaskItem> DispatchTaskAsync(KanbanTaskItem task);
    Task<KanbanTaskItem?> GetTaskStatusAsync(string taskId);
    Task<List<KanbanTaskItem>> GetTasksByCaseAsync(Guid caseId);
    Task<List<KanbanTaskItem>> GetAllTasksAsync(int page = 1, int pageSize = 20);
}
