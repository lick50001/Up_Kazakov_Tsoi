using AttendanceApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AttendanceApi.Data
{
    public class AttendanceDbContext : DbContext
    {
        public AttendanceDbContext(DbContextOptions<AttendanceDbContext> options)
            : base(options) { }

        public DbSet<StudentDevice> StudentDevices => Set<StudentDevice>();
        public DbSet<TeacherAuth> TeacherAuth => Set<TeacherAuth>();
        public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
        public DbSet<QrToken> QrTokens => Set<QrToken>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<StudentDevice>(e =>
            {
                e.ToTable("StudentDevices");
                e.HasKey(s => s.IdStudent);
                e.HasIndex(s => s.DeviceId).IsUnique();
            });

            modelBuilder.Entity<TeacherAuth>(e =>
            {
                e.ToTable("TeacherAuth");
                e.HasKey(t => t.IdTeacher);
            });

            modelBuilder.Entity<AttendanceRecord>(e =>
            {
                e.ToTable("AttendanceRecords");
                e.HasIndex(r => new { r.IdLesson, r.IdStudent }).IsUnique();
                e.HasOne(r => r.StudentDevice)
                    .WithMany()
                    .HasForeignKey(r => r.IdStudent);
            });

            modelBuilder.Entity<QrToken>(e =>
            {
                e.ToTable("QrTokens");
                e.HasIndex(t => t.Token).IsUnique();
                e.HasOne(t => t.TargetStudent)
                    .WithMany()
                    .HasForeignKey(t => t.IdTargetStudent);
            });
        }
    }
}