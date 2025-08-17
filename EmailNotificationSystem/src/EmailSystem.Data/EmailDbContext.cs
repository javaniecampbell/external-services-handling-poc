using Microsoft.EntityFrameworkCore;
using EmailSystem.Data.Models;

namespace EmailSystem.Data;

public class EmailDbContext : DbContext
{
    public EmailDbContext(DbContextOptions<EmailDbContext> options) : base(options) { }

    public DbSet<Application> Applications { get; set; }
    public DbSet<Email> Emails { get; set; }
    public DbSet<EmailAuditLog> EmailAuditLogs { get; set; }
    public DbSet<EmailOutbox> EmailOutboxes { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Application>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ApplicantName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.ApplicantEmail).IsRequired().HasMaxLength(300);
            entity.Property(e => e.ApplicationType).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(50);
        });

        modelBuilder.Entity<Email>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.TemplateId).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Subject).IsRequired().HasMaxLength(500);
            entity.Property(e => e.TokensJson).IsRequired();
            entity.Property(e => e.Recipients).IsRequired();
            entity.Property(e => e.Status).IsRequired();
            
            entity.HasOne(e => e.Application)
                  .WithMany(a => a.Emails)
                  .HasForeignKey(e => e.ApplicationId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<EmailAuditLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Status).IsRequired();
            
            entity.HasOne(e => e.Email)
                  .WithMany(email => email.AuditLogs)
                  .HasForeignKey(e => e.EmailId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<EmailOutbox>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EventType).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Payload).IsRequired();
            
            entity.HasOne(e => e.Email)
                  .WithMany()
                  .HasForeignKey(e => e.EmailId)
                  .OnDelete(DeleteBehavior.Cascade);
                  
            entity.HasIndex(e => new { e.IsProcessed, e.CreatedAt });
        });
    }
}
