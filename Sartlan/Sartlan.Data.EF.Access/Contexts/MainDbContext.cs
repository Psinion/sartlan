using Microsoft.EntityFrameworkCore;
using Sartlan.Domain.Entities.Projects;
using Sartlan.Domain.Enums;

namespace Sartlan.Data.EF.Access.Contexts;

public class MainDbContext : DbContext
{
    public DbSet<Project> Projects { get; set; }
    public DbSet<ChainLink> ChainLinks { get; set; }
    
    public MainDbContext(DbContextOptions<MainDbContext> options)
        : base(options)
    {
    }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
            base.OnModelCreating(modelBuilder);
            
            modelBuilder.Entity<Project>(entity =>
            {
                entity.HasKey(e => e.Id);
                
                entity.Property(e => e.Title)
                    .IsRequired()
                    .HasMaxLength(500);
                
                entity.Property(e => e.SystemPrompt)
                    .HasColumnType("TEXT");
                
                entity.Property(e => e.Glossary)
                    .HasColumnType("TEXT");
                
                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("CURRENT_TIMESTAMP");
                
                entity.Property(e => e.UpdatedAt)
                    .HasDefaultValueSql("CURRENT_TIMESTAMP");
                
                entity.HasIndex(e => e.CreatedAt);
                
                entity.ToTable(t => t.HasTrigger("update_projects_updated_at"));
            });
            
            modelBuilder.Entity<ChainLink>(entity =>
            {
                entity.HasKey(e => e.Id);
                
                entity.Property(e => e.ProjectId)
                    .IsRequired();
                
                entity.Property(e => e.Original)
                    .HasColumnType("TEXT");
                
                entity.Property(e => e.Translate)
                    .HasColumnType("TEXT");
                
                entity.Property(e => e.Status)
                    .IsRequired()
                    .HasDefaultValue(ChainLinkStatus.pending);
                
                entity.Property(e => e.OrderIndex)
                    .IsRequired();
                
                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("CURRENT_TIMESTAMP");
                
                entity.Property(e => e.UpdatedAt)
                    .HasDefaultValueSql("CURRENT_TIMESTAMP");
                
                // Индексы
                entity.HasIndex(e => e.ProjectId);
                entity.HasIndex(e => e.Status);
                entity.HasIndex(e => new { e.ProjectId, e.OrderIndex });
                
                entity.HasOne(e => e.Project)
                    .WithMany(p => p.ChainLinks)
                    .HasForeignKey(e => e.ProjectId)
                    .OnDelete(DeleteBehavior.Cascade);
                
                entity.ToTable(t => t.HasTrigger("update_chain_links_updated_at"));
            });
    }
    
    public void EnsureTriggersCreated()
    {
        Database.ExecuteSqlRaw(@"
                CREATE TRIGGER IF NOT EXISTS update_projects_updated_at
                AFTER UPDATE ON Projects
                BEGIN
                    UPDATE Projects SET UpdatedAt = CURRENT_TIMESTAMP
                    WHERE Id = NEW.Id;
                END;

                CREATE TRIGGER IF NOT EXISTS update_chain_links_updated_at
                AFTER UPDATE ON ChainLinks
                BEGIN
                    UPDATE ChainLinks SET UpdatedAt = CURRENT_TIMESTAMP
                    WHERE Id = NEW.Id;
                END;
            ");
    }
}