using System.ComponentModel.DataAnnotations;

namespace AdaptiveRCA.Models.DB;

public class RcaCase
{
    [Key]
    public Guid CaseId { get; set; } = Guid.NewGuid();

    public string AnomalyDescription { get; set; } = string.Empty;

    [MaxLength(512)]
    public string RootCause { get; set; } = string.Empty;

    [MaxLength(512)]
    public string Resolution { get; set; } = string.Empty;

    [MaxLength(1)]
    public string PathTaken { get; set; } = "A";

    [MaxLength(64)]
    public string EquipmentId { get; set; } = string.Empty;

    [MaxLength(64)]
    public string LineId { get; set; } = string.Empty;

    public string AssessmentJson { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
