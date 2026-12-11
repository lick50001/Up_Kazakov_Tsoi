using System.Text.RegularExpressions;
using AttendanceApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AttendanceApi.Data
{
    public class AttendanceDbContext : DbContext
    {
        public AttendanceDbContext(DbContextOptions<AttendanceDbContext> options)
            : base(options) { }

        public DbSet<Models.Group> Groups => Set<Models.Group>();
        public DbSet<Discipline> Disciplines => Set<Discipline>();
        public DbSet<Teacher> Teachers => Set<Teacher>();
        public DbSet<TeacherDiscipline> TeacherDisciplines => Set<TeacherDiscipline>();
        public DbSet<Student> Students => Set<Student>();
        public DbSet<AttendanceSession> AttendanceSessions => Set<AttendanceSession>();
        public DbSet<SessionGroup> SessionGroups => Set<SessionGroup>();
        public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
        public DbSet<QrToken> QrTokens => Set<QrToken>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Models.Group>().ToTable("Groups");
            modelBuilder.Entity<Discipline>().ToTable("Disciplines");
            modelBuilder.Entity<Teacher>().ToTable("Teachers");
            modelBuilder.Entity<TeacherDiscipline>().ToTable("TeacherDisciplines");
            modelBuilder.Entity<Student>().ToTable("Students");
            modelBuilder.Entity<AttendanceSession>().ToTable("AttendanceSessions");
            modelBuilder.Entity<SessionGroup>().ToTable("SessionGroups");
            modelBuilder.Entity<AttendanceRecord>().ToTable("AttendanceRecords");
            modelBuilder.Entity<QrToken>().ToTable("QrTokens");

            modelBuilder.Entity<TeacherDiscipline>(e =>
            {
                e.HasKey(td => new { td.IdTeacher, td.IdDiscipline });
                e.HasOne(td => td.Teacher).WithMany().HasForeignKey(td => td.IdTeacher).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(td => td.Discipline).WithMany().HasForeignKey(td => td.IdDiscipline).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Student>(e =>
            {
                e.HasIndex(s => s.Login).IsUnique();
                e.HasIndex(s => s.DeviceId).IsUnique();
                e.HasOne(s => s.Group).WithMany(g => g.Students).HasForeignKey(s => s.IdGroup);
            });

            modelBuilder.Entity<SessionGroup>(e =>
            {
                e.HasKey(sg => new { sg.IdSession, sg.IdGroup });
                e.HasOne(sg => sg.Session).WithMany(s => s.SessionGroups).HasForeignKey(sg => sg.IdSession).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(sg => sg.Group).WithMany(g => g.SessionGroups).HasForeignKey(sg => sg.IdGroup);
            });

            modelBuilder.Entity<AttendanceSession>(e =>
            {
                e.HasOne(s => s.Teacher).WithMany().HasForeignKey(s => s.IdTeacher);
                e.HasOne(s => s.Discipline).WithMany().HasForeignKey(s => s.IdDiscipline);
            });

            modelBuilder.Entity<AttendanceRecord>(e =>
            {
                e.HasIndex(r => new { r.IdSession, r.IdStudent }).IsUnique();
                e.HasOne(r => r.Session).WithMany(s => s.Records).HasForeignKey(r => r.IdSession).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(r => r.Student).WithMany().HasForeignKey(r => r.IdStudent);
            });

            modelBuilder.Entity<QrToken>(e =>
            {
                e.HasIndex(t => t.Token).IsUnique();
                e.HasOne(t => t.Session).WithMany(s => s.QrTokens).HasForeignKey(t => t.IdSession).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(t => t.TargetStudent).WithMany().HasForeignKey(t => t.IdTargetStudent);
            });
        }
    }
}
