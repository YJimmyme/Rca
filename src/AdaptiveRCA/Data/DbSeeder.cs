using AdaptiveRCA.Models.DB;
using AdaptiveRCA.Models.Enums;

namespace AdaptiveRCA.Data;

public static class DbSeeder
{
    public static void Seed(RcaDbContext db)
    {
        if (db.CausalNodes.Any()) return;

        var nodes = new List<CausalNode>
        {
            new() { Id = "vacuum_low",       Label = "吸嘴真空不足",       Category = "equipment", Keywords = "[\"真空\",\"vacuum\",\"吸嘴\"]" },
            new() { Id = "nozzle_wear",      Label = "吸嘴劣化",           Category = "equipment", Keywords = "[\"吸嘴\",\"nozzle\",\"劣化\",\"磨損\"]" },
            new() { Id = "maintenance_diff", Label = "保養後復歸不一致",   Category = "process",   Keywords = "[\"保養\",\"maintenance\",\"復歸\"]" },
            new() { Id = "vacuum_pump_fail", Label = "真空泵浦異常",       Category = "equipment", Keywords = "[\"真空泵\",\"pump\",\"pump failure\"]" },
            new() { Id = "pick_error",       Label = "拾取錯誤",           Category = "process",   Keywords = "[\"pick\",\"拾取\",\"取料\"]" },
            new() { Id = "placement_error",  Label = "放置偏移",           Category = "process",   Keywords = "[\"placement\",\"偏移\",\"放置\"]" },
            new() { Id = "solder_defect",    Label = "焊點缺陷",           Category = "material",  Keywords = "[\"solder\",\"焊點\",\"焊接\"]" },
            new() { Id = "temp_variance",    Label = "溫度異常",           Category = "environment",Keywords = "[\"溫度\",\"temperature\",\"熱\"]" },
            new() { Id = "batch_issue",      Label = "批次異常",           Category = "material",  Keywords = "[\"批次\",\"lot\",\"batch\"]" },
            new() { Id = "crossline_diff",   Label = "跨線別差異",         Category = "process",   Keywords = "[\"線別\",\"line\",\"跨線\"]" },
        };
        db.CausalNodes.AddRange(nodes);

        var edges = new List<CausalEdge>
        {
            new() { CauseId = "vacuum_pump_fail", EffectId = "vacuum_low",       Weight = 0.9, Source = "sop" },
            new() { CauseId = "nozzle_wear",      EffectId = "vacuum_low",       Weight = 0.7, Source = "historical" },
            new() { CauseId = "vacuum_low",       EffectId = "pick_error",       Weight = 0.8, Source = "sop" },
            new() { CauseId = "maintenance_diff", EffectId = "pick_error",       Weight = 0.6, Source = "historical" },
            new() { CauseId = "pick_error",       EffectId = "placement_error",  Weight = 0.85, Source = "sop" },
            new() { CauseId = "placement_error",  EffectId = "solder_defect",    Weight = 0.75, Source = "sop" },
            new() { CauseId = "temp_variance",    EffectId = "solder_defect",    Weight = 0.5, Source = "expert" },
            new() { CauseId = "batch_issue",      EffectId = "solder_defect",    Weight = 0.6, Source = "historical" },
            new() { CauseId = "crossline_diff",   EffectId = "maintenance_diff", Weight = 0.7, Source = "expert" },
        };
        db.CausalEdges.AddRange(edges);

        var knowledge = new List<KnowledgeItem>
        {
            new()
            {
                Id = "K001", Title = "吸嘴真空不足處理 SOP",
                Content = "當吸嘴真空值低於標準值 15% 以上時，應立即更換吸嘴或清潔真空管路。確認真空泵浦狀態，紀錄壓力讀值。",
                Tags = "[\"吸嘴\",\"真空\",\"SOP\"]", Source = "SOP-EQ-001", CreatedAt = DateTime.UtcNow.AddDays(-180)
            },
            new()
            {
                Id = "K002", Title = "保養後設備復歸確認程序",
                Content = "每次預防保養後，需執行設備復歸確認，包含真空值、各軸定位精度、拾取力道測試。復歸測試需達連續 20 次無誤方可投產。",
                Tags = "[\"保養\",\"復歸\",\"PM\"]", Source = "SOP-PM-003", CreatedAt = DateTime.UtcNow.AddDays(-90)
            },
            new()
            {
                Id = "K003", Title = "歷史案例：吸嘴劣化導致取料失敗",
                Content = "2024-Q3 案例：M/C-A12 連續出現 pick error，追查後確認吸嘴端面磨損，真空洩漏率提升。更換吸嘴後問題排除。",
                Tags = "[\"吸嘴\",\"劣化\",\"案例\"]", Source = "CASE-2024-031", CreatedAt = DateTime.UtcNow.AddDays(-120)
            },
            new()
            {
                Id = "K004", Title = "跨線別異常調查流程",
                Content = "當缺陷同時出現於多條線別時，應先確認共用物料批次、共用治具狀態，再分析各線獨立因素。",
                Tags = "[\"跨線別\",\"調查\",\"流程\"]", Source = "SOP-QA-007", CreatedAt = DateTime.UtcNow.AddDays(-60)
            },
            new()
            {
                Id = "K005", Title = "焊點缺陷與溫度曲線關聯分析",
                Content = "回流焊峰值溫度偏低時，焊點強度下降，外觀呈現暗沉。建議定期量測爐溫曲線並與標準 profile 比對。",
                Tags = "[\"焊點\",\"溫度\",\"回流焊\"]", Source = "SOP-PR-012", CreatedAt = DateTime.UtcNow.AddDays(-200)
            },
        };
        db.KnowledgeItems.AddRange(knowledge);

        var baselines = new List<EquipmentBaseline>
        {
            new() { EquipmentId = "MC-A01", ParameterName = "vacuum_pressure", Mean = -85.2, StdDev = 1.3, BaselineMean = -87.0, BaselineStdDev = 0.8, SampleCount = 500, MeasuredAt = DateTime.UtcNow.AddDays(-3) },
            new() { EquipmentId = "MC-A01", ParameterName = "pick_force",      Mean = 12.1,  StdDev = 0.4, BaselineMean = 12.0, BaselineStdDev = 0.3, SampleCount = 500, MeasuredAt = DateTime.UtcNow.AddDays(-3) },
            new() { EquipmentId = "MC-B02", ParameterName = "vacuum_pressure", Mean = -83.5, StdDev = 2.1, BaselineMean = -87.0, BaselineStdDev = 0.8, SampleCount = 480, MeasuredAt = DateTime.UtcNow.AddDays(-2) },
            new() { EquipmentId = "MC-B02", ParameterName = "pick_force",      Mean = 11.8,  StdDev = 0.6, BaselineMean = 12.0, BaselineStdDev = 0.3, SampleCount = 480, MeasuredAt = DateTime.UtcNow.AddDays(-2) },
            new() { EquipmentId = "MC-C03", ParameterName = "vacuum_pressure", Mean = -86.8, StdDev = 0.9, BaselineMean = -87.0, BaselineStdDev = 0.8, SampleCount = 520, MeasuredAt = DateTime.UtcNow.AddDays(-1) },
        };
        db.EquipmentBaselines.AddRange(baselines);

        db.SaveChanges();
    }
}
