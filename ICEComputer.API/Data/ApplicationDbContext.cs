using ICEComputer.API.Identity;
using ICEComputer.API.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ICEComputer.API.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Student> Students => Set<Student>();

    public DbSet<StudentFee> StudentFees => Set<StudentFee>();

    public DbSet<FeePayment> FeePayments => Set<FeePayment>();

    public DbSet<Attendance> Attendances { get; set; }

    public DbSet<Course> Courses => Set<Course>();

    public DbSet<GovernmentUpdate> GovernmentUpdates => Set<GovernmentUpdate>();

    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();

    public DbSet<PasswordResetOtp> PasswordResetOtps => Set<PasswordResetOtp>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Student>()
            .HasIndex(s => s.Mobile)
            .IsUnique();

        modelBuilder.Entity<Course>()
            .HasIndex(c => c.CourseCode)
            .IsUnique();

        modelBuilder.Entity<Student>()
            .HasIndex(s => s.ApplicationUserId)
            .IsUnique();

        modelBuilder.Entity<SystemSetting>()
            .HasIndex(s => new { s.Category, s.SettingKey })
            .IsUnique();

        modelBuilder.Entity<PasswordResetOtp>()
            .HasIndex(p => new { p.Mobile, p.CreatedAtUtc });

        modelBuilder.Entity<PasswordResetOtp>()
            .HasIndex(p => p.ResetTokenHash);
    }
}