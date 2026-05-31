using System.ComponentModel.DataAnnotations;

namespace AdaptiveRCA.Models.DB;

public class CausalNode
{
    [Key, MaxLength(64)]
    public string Id { get; set; } = string.Empty;

    [Required, MaxLength(256)]
    public string Label { get; set; } = string.Empty;

    [MaxLength(64)]
    public string Category { get; set; } = string.Empty;

    public string Keywords { get; set; } = "[]";

    public ICollection<CausalEdge> CauseEdges { get; set; } = new List<CausalEdge>();
    public ICollection<CausalEdge> EffectEdges { get; set; } = new List<CausalEdge>();
}
