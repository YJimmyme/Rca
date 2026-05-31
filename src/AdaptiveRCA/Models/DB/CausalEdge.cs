using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AdaptiveRCA.Models.DB;

public class CausalEdge
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(64)]
    public string CauseId { get; set; } = string.Empty;

    [Required, MaxLength(64)]
    public string EffectId { get; set; } = string.Empty;

    public double Weight { get; set; }

    [MaxLength(32)]
    public string Source { get; set; } = "expert";

    [ForeignKey(nameof(CauseId))]
    public CausalNode? CauseNode { get; set; }

    [ForeignKey(nameof(EffectId))]
    public CausalNode? EffectNode { get; set; }
}
