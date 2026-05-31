using System.ComponentModel.DataAnnotations;

namespace AdaptiveRCA.Models.DB;

public class KnowledgeItem
{
    [Key, MaxLength(64)]
    public string Id { get; set; } = string.Empty;

    [Required, MaxLength(256)]
    public string Title { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public string Tags { get; set; } = "[]";

    [MaxLength(128)]
    public string Source { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
