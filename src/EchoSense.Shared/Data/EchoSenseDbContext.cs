using Microsoft.EntityFrameworkCore;
using EchoSense.Shared.Models;

namespace EchoSense.Shared.Data;

public class EchoSenseDbContext : DbContext
{
    public EchoSenseDbContext(DbContextOptions<EchoSenseDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users { get; set; }
    public DbSet<Report> Reports { get; set; }
    public DbSet<ReportFile> ReportFiles { get; set; }
    public DbSet<AuditLog> AuditLogs { get; set; }
    public DbSet<AiConversation> AiConversations { get; set; }
    public DbSet<AiMessage> AiMessages { get; set; }
    public DbSet<AudioFile> AudioFiles { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // User entity configuration
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(e => e.Email).IsUnique();
        });

        // Report entity configuration
        modelBuilder.Entity<Report>(entity =>
        {
            entity.HasIndex(e => e.Timestamp);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.Category);
            entity.HasIndex(e => e.ExpiresAt);
            
            // Configure location with precision
            entity.Property(e => e.Latitude).HasPrecision(10, 8);
            entity.Property(e => e.Longitude).HasPrecision(11, 8);
            
            // Set up relationships
            entity.HasOne(e => e.User)
                .WithMany(u => u.Reports)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ReportFile entity configuration
        modelBuilder.Entity<ReportFile>(entity =>
        {
            entity.HasIndex(e => e.FileHash);
            entity.HasIndex(e => e.CreatedAt);
            
            // Set up relationships
            entity.HasOne(e => e.Report)
                .WithMany(r => r.Files)
                .HasForeignKey(e => e.ReportId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // AuditLog entity configuration
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasIndex(e => e.Timestamp);
            entity.HasIndex(e => e.Action);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.ReportId);
            
            // Set up relationships
            entity.HasOne(e => e.User)
                .WithMany(u => u.AuditLogs)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.SetNull);
                
            entity.HasOne(e => e.Report)
                .WithMany(r => r.AuditLogs)
                .HasForeignKey(e => e.ReportId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // Configure enum conversions
        modelBuilder.Entity<Report>()
            .Property(e => e.Category)
            .HasConversion<string>();
            
        modelBuilder.Entity<Report>()
            .Property(e => e.Status)
            .HasConversion<string>();
            
        modelBuilder.Entity<ReportFile>()
            .Property(e => e.FileType)
            .HasConversion<string>();
            
        modelBuilder.Entity<AuditLog>()
            .Property(e => e.Action)
            .HasConversion<string>();
        
        // AiConversation entity configuration
        modelBuilder.Entity<AiConversation>(entity =>
        {
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.ReportId);
            entity.HasIndex(e => e.AudioFileId);
            entity.HasIndex(e => e.StartedAt);
            entity.HasIndex(e => e.ConversationType);
            
            // Set up relationships
            entity.HasOne(e => e.User)
                .WithMany(u => u.AiConversations)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasOne(e => e.Report)
                .WithMany()
                .HasForeignKey(e => e.ReportId)
                .OnDelete(DeleteBehavior.SetNull);
                
            entity.HasOne(e => e.AudioFile)
                .WithOne(a => a.AiConversation)
                .HasForeignKey<AiConversation>(e => e.AudioFileId)
                .OnDelete(DeleteBehavior.SetNull);
        });
        
        // AiMessage entity configuration
        modelBuilder.Entity<AiMessage>(entity =>
        {
            entity.HasIndex(e => e.ConversationId);
            entity.HasIndex(e => e.Timestamp);
            
            // Set up relationships
            entity.HasOne(e => e.Conversation)
                .WithMany(c => c.Messages)
                .HasForeignKey(e => e.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        
        // AudioFile entity configuration
        modelBuilder.Entity<AudioFile>(entity =>
        {
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.ReportId);
            entity.HasIndex(e => e.UploadedAt);
            entity.HasIndex(e => e.FileHash);
            entity.HasIndex(e => e.ExpiresAt);
            entity.HasIndex(e => e.IsDeleted);
            
            // Set up relationships
            entity.HasOne(e => e.User)
                .WithMany(u => u.AudioFiles)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasOne(e => e.Report)
                .WithMany()
                .HasForeignKey(e => e.ReportId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}