using Microsoft.EntityFrameworkCore;
using Sartlan.Domain.Entities.Projects;
using Sartlan.Domain.Entities.Providers;
using Sartlan.Domain.Entities.Translationese;
using Sartlan.Domain.Enums;

namespace Sartlan.Data.EF.Access.Contexts;

public class MainDbContext : DbContext
{
    public DbSet<Project> Projects { get; set; }
    public DbSet<ChainLink> ChainLinks { get; set; }
    public DbSet<TextEntry> TextEntries { get; set; }
    public DbSet<TranslationRun> TranslationRuns { get; set; }
    public DbSet<Provider> Providers { get; set; }
    public DbSet<TranslationeseEntry> TranslationeseEntries { get; set; }
    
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
                
                entity.Property(e => e.SwitchedOffChecks)
                    .HasColumnType("TEXT");
                
                entity.Property(e => e.UsesEditingPass)
                    .IsRequired()
                    .HasDefaultValue(false);
                
                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("CURRENT_TIMESTAMP");
                
                entity.HasIndex(e => e.CreatedAt);
            });

            modelBuilder.Entity<TextEntry>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.ProjectId)
                    .IsRequired();

                // The game's own key: Export writes back by it, so it must survive every round trip
                // exactly once per Project.
                entity.Property(e => e.ExternalId)
                    .IsRequired()
                    .HasMaxLength(500);

                entity.Property(e => e.GroupLabel)
                    .HasMaxLength(500);

                entity.Property(e => e.Speaker)
                    .HasMaxLength(200);

                entity.Property(e => e.OrderIndex)
                    .IsRequired();

                entity.Property(e => e.Sources)
                    .IsRequired()
                    .HasColumnType("TEXT");

                entity.Property(e => e.Translation)
                    .HasColumnType("TEXT");

                entity.Property(e => e.DraftTranslation)
                    .HasColumnType("TEXT");

                entity.Property(e => e.Status)
                    .IsRequired()
                    .HasDefaultValue(TextEntryStatus.Pending);

                entity.Property(e => e.Verdict)
                    .HasColumnType("TEXT");

                entity.Property(e => e.IsReviewed)
                    .IsRequired()
                    .HasDefaultValue(false);

                entity.Property(e => e.Reattempted)
                    .IsRequired()
                    .HasDefaultValue(false);

                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("CURRENT_TIMESTAMP");

                entity.HasIndex(e => new { e.ProjectId, e.ExternalId })
                    .IsUnique();

                entity.HasIndex(e => new { e.ProjectId, e.OrderIndex });

                entity.HasIndex(e => new { e.ProjectId, e.Status });

                entity.HasOne(e => e.Project)
                    .WithMany(p => p.TextEntries)
                    .HasForeignKey(e => e.ProjectId)
                    .OnDelete(DeleteBehavior.Cascade);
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
                    .HasDefaultValue(ChainLinkStatus.Pending);
                
                entity.Property(e => e.OrderIndex)
                    .IsRequired();
                
                entity.Property(e => e.Verdict)
                    .HasColumnType("TEXT");
                
                entity.Property(e => e.IsReviewed)
                    .IsRequired()
                    .HasDefaultValue(false);
                
                entity.Property(e => e.Reattempted)
                    .IsRequired()
                    .HasDefaultValue(false);
                
                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("CURRENT_TIMESTAMP");
                
                // Индексы
                entity.HasIndex(e => e.ProjectId);
                entity.HasIndex(e => e.Status);
                entity.HasIndex(e => new { e.ProjectId, e.OrderIndex });
                
                entity.HasOne(e => e.Project)
                    .WithMany(p => p.ChainLinks)
                    .HasForeignKey(e => e.ProjectId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
            
            modelBuilder.Entity<TranslationRun>(entity =>
            {
                entity.HasKey(e => e.Id);
                
                entity.Property(e => e.ProjectId)
                    .IsRequired();
                
                entity.Property(e => e.Status)
                    .IsRequired()
                    .HasDefaultValue(TranslationRunStatus.Running);
                
                entity.Property(e => e.LastError)
                    .HasColumnType("TEXT");
                
                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("CURRENT_TIMESTAMP");
                
                entity.HasIndex(e => e.ProjectId);
                entity.HasIndex(e => e.Status);
                
                entity.HasOne(e => e.Project)
                    .WithMany()
                    .HasForeignKey(e => e.ProjectId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
            
            modelBuilder.Entity<Provider>(entity =>
            {
                entity.HasKey(e => e.Id);
                
                entity.Property(e => e.Type)
                    .IsRequired();
                
                entity.Property(e => e.ApiUrl)
                    .IsRequired()
                    .HasMaxLength(500);
                
                entity.Property(e => e.Model)
                    .HasColumnType("TEXT");
                
                // Sampling of this server; empty means "ask the model server nothing".
                entity.Property(e => e.Temperature)
                    .HasDefaultValue(ModelParameters.Default.Temperature);
                
                entity.Property(e => e.TopK)
                    .HasDefaultValue(ModelParameters.Default.TopK);
                
                entity.Property(e => e.TopP)
                    .HasDefaultValue(ModelParameters.Default.TopP);
                
                entity.Property(e => e.MinP)
                    .HasDefaultValue(ModelParameters.Default.MinP);
                
                entity.Property(e => e.RepeatPenalty)
                    .HasDefaultValue(ModelParameters.Default.RepeatPenalty);
                
                entity.Property(e => e.MaxTokens)
                    .HasDefaultValue(ModelParameters.Default.MaxTokens);
                
                entity.Property(e => e.Thinking)
                    .HasDefaultValue(ModelParameters.Default.Thinking);
                
                entity.Property(e => e.ContextTailBudgetChars)
                    .HasDefaultValue(Provider.DefaultContextTailBudgetChars);
                
                entity.Property(e => e.GlossaryScanBatchSize)
                    .HasDefaultValue(Provider.DefaultGlossaryScanBatchSize);
                
                // The sampling read back as one record, not a column of its own.
                entity.Ignore(e => e.Parameters);
                
                entity.Property(e => e.IsCurrent)
                    .IsRequired()
                    .HasDefaultValue(false);
                
                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("CURRENT_TIMESTAMP");
                
                // One row per provider kind, one of them marked as current.
                entity.HasIndex(e => e.Type)
                    .IsUnique();
            });

            modelBuilder.Entity<TranslationeseEntry>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Pattern)
                    .HasColumnType("TEXT");

                entity.Property(e => e.Note)
                    .HasColumnType("TEXT");

                entity.Property(e => e.Language)
                    .IsRequired()
                    .HasColumnType("TEXT")
                    .HasDefaultValue("ru");

                entity.Property(e => e.IsEnabled)
                    .IsRequired()
                    .HasDefaultValue(true);

                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("CURRENT_TIMESTAMP");
            });
    }
}