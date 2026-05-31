using System.ComponentModel.DataAnnotations;
using AdaptiveRCA.Models.Enums;

namespace AdaptiveRCA.Models.ViewModels;

public class AnomalyInputViewModel
{
    [Required(ErrorMessage = "請輸入異常描述")]
    [MinLength(10, ErrorMessage = "描述至少需要 10 個字元")]
    [Display(Name = "異常描述")]
    public string AnomalyDescription { get; set; } = string.Empty;

    [Display(Name = "設備編號")]
    public string? EquipmentId { get; set; }

    [Display(Name = "線別")]
    public string? LineId { get; set; }

    [Display(Name = "開始時間")]
    public DateTime? TimeRangeStart { get; set; }

    [Display(Name = "結束時間")]
    public DateTime? TimeRangeEnd { get; set; }

    [Display(Name = "回報角色")]
    public ReporterRole ReporterRole { get; set; } = ReporterRole.Engineer;

    [Display(Name = "批次編號（多個以逗號分隔）")]
    public string? LotIds { get; set; }
}
