using Microsoft.EntityFrameworkCore;
using AdaptiveRCA.Models.DB;

namespace AdaptiveRCA.Data;

public class RcaDbContext : DbContext
{
    public RcaDbContext(DbContextOptions<RcaDbContext> options) : base(options) { }

    public DbSet<EquipmentBaseline> EquipmentBaselines => Set<EquipmentBaseline>();
    public DbSet<CausalNode> CausalNodes => Set<CausalNode>();
    public DbSet<CausalEdge> CausalEdges => Set<CausalEdge>();
    public DbSet<KnowledgeItem> KnowledgeItems => Set<KnowledgeItem>();
    public DbSet<RcaCase> RcaCases => Set<RcaCase>();
    public DbSet<WorkflowDraftRecord> WorkflowDrafts => Set<WorkflowDraftRecord>();
    public DbSet<KanbanTaskRecord> KanbanTasks => Set<KanbanTaskRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CausalEdge>()
            .HasOne(e => e.CauseNode)
            .WithMany(n => n.CauseEdges)
            .HasForeignKey(e => e.CauseId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<CausalEdge>()
            .HasOne(e => e.EffectNode)
            .WithMany(n => n.EffectEdges)
            .HasForeignKey(e => e.EffectId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<EquipmentBaseline>()
            .HasIndex(b => new { b.EquipmentId, b.ParameterName });

        modelBuilder.Entity<KanbanTaskRecord>()
            .HasIndex(t => t.CaseId);

        modelBuilder.Entity<WorkflowDraftRecord>()
            .HasIndex(w => w.CaseId);
    }
}
