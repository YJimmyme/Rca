using System.ComponentModel.DataAnnotations;

namespace AdaptiveRCA.Models.DB;

public class EquipmentBaseline
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(64)]
    public string EquipmentId { get; set; } = string.Empty;

    [Required, MaxLength(128)]
    public string ParameterName { get; set; } = string.Empty;

    public double Mean { get; set; }
    public double StdDev { get; set; }
    public double BaselineMean { get; set; }
    public double BaselineStdDev { get; set; }
    public int SampleCount { get; set; }
    public DateTime MeasuredAt { get; set; }
}
