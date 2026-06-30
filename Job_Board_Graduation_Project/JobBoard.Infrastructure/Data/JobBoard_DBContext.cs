using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JobBoard.Domain.Model;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;
using static System.Net.Mime.MediaTypeNames;

namespace JobBoard.Infrastructure.Data
{
    public class JobBoard_DBContext : IdentityDbContext<ApplicationUser>
    {
        public JobBoard_DBContext(DbContextOptions<JobBoard_DBContext> options) : base(options)
        {

        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder); // سطر أساسي عشان الـ Identity يشتغل صح

            // 1. تأكيد علاقة الـ 1:1 بين اليوزر والبروفايل
            modelBuilder.Entity<ApplicationUser>()
                .HasOne(u => u.Profile)
                .WithOne(p => p.User)
                .HasForeignKey<Profile>(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade); // لو اليوزر اتمسح، البروفايل يتمسح معاه

            // 2. جعل الـ UserId فريد (Unique Index) في جدول الـ Profiles
            modelBuilder.Entity<Profile>()
                .HasIndex(p => p.UserId)
                .IsUnique();

            // 3. ضبط علاقة الـ Job والـ Application (حماية البيانات)
            modelBuilder.Entity<Domain.Model.Application>()
                .HasOne(a => a.Job)
                .WithMany(j => j.Applications)
                .HasForeignKey(a => a.JobId)
                .OnDelete(DeleteBehavior.Restrict); // ممنوع تمسح وظيفة لو فيه ناس مقدمين عليها (حماية للداتا)

            // 4. ضبط علاقة الـ InterviewSession بالـ Application
            modelBuilder.Entity<InterviewSession>()
               .HasOne(s => s.Application)
               .WithMany(a => a.InterviewSessions) // لاحظ التغيير هنا لـ Many
               .HasForeignKey(s => s.ApplicationId)
               .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<JobSkill>()
                .HasIndex(js => new { js.JobId, js.SkillId })
                .IsUnique(); // بيمنع تكرار المهارة في نفس الوظيفة

            modelBuilder.Entity<ProfileSkill>()
                .HasIndex(ps => new { ps.ProfileId, ps.SkillId })
                .IsUnique();

        }
        // Core Tables
        public DbSet<Profile> Profiles { get; set; }
        public DbSet<Company> Companies { get; set; }
        public DbSet<Job> Jobs { get; set; }
        public DbSet<Domain.Model.Application> Applications { get; set; }
        public DbSet<ApplicationScore> ApplicationScores { get; set; }

        // Skills
        public DbSet<Skill> Skills { get; set; }
        public DbSet<ProfileSkill> ProfileSkills { get; set; }
        public DbSet<JobSkill> JobSkills { get; set; }

        // Resume & Career
        public DbSet<Resume> Resumes { get; set; }
        public DbSet<Education> Educations { get; set; }
        public DbSet<Experience> Experiences { get; set; }
        public DbSet<Project> Projects { get; set; }

        // Interviews
        public DbSet<InterviewSession> InterviewSessions { get; set; }
        public DbSet<InterviewQuestion> InterviewQuestions { get; set; }
        public DbSet<InterviewResponse> InterviewResponses { get; set; }

        // System
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<SearchHistory> SearchHistories { get; set; }
        public DbSet<StatusHistory> StatusHistories { get; set; }
        public DbSet<SystemReport> SystemReports { get; set; }

        // Lookup
        public DbSet<Category> Categories { get; set; }       
        public DbSet<CompanyReview> CompanyReviews { get; set; }
    }
}
