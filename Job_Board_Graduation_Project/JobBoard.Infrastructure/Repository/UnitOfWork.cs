using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JobBoard.Infrastructure.Data;
using JobBoard.Infrastructure.Repository.Implementation;
using JobBoard.Infrastructure.Repository.IServicesRepository;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace JobBoard.Infrastructure.Repository
{
    public class UnitOfWork : IUnitOfWork
    {
        public IApplicationUserRepository ApplicationUser { get; private set; }

        public IJobRepository Job { get; private set; }

        public ICompanyRepository Company { get; private set; }

        public IApplicationRepository Application { get; private set; }

        public IApplicationScoreRepository ApplicationScore { get; private set; }

        public ICategoryRepository Category { get; private set; }

        public IEducationRepository Education { get; private set; }

        public IExperienceRepository Experience { get; private set; }

        public IInterviewQuestionRepository InterviewQuestion { get; private set; }

        public IInterviewResponseRepository InterviewResponse { get; private set; }

        public IInterviewSessionRepository InterviewSession { get; private set; }

        public IJobSkillRepository JobSkill { get; private set; }

        public INotificationRepository Notification { get; private set; }

        public IProfileRepository Profile { get; private set; }

        public IProfileSkillRepository ProfileSkill { get; private set; }

        public IProjectRepository Project { get; private set; }

        public IResumeRepository Resume { get; private set; }

        public ISearchHistoryRepository SearchHistory { get; private set; }

        public ISkillRepository Skill { get; private set; }

        public IStatusHistoryRepository StatusHistory { get; private set; }

        public ISystemReportRepository SystemReport { get; private set; }
        public ICompanyReviewRepository CompanyReview { get; private set; }

        private readonly JobBoard_DBContext _context;
        public JobBoard_DBContext Context => _context;
        public UnitOfWork(JobBoard_DBContext context)
        {
            _context = context;
            ApplicationUser = new ApplicationUserRepository(_context);
            Job = new JobRepository(_context);
            Company = new CompanyRepository(_context);
            Application = new ApplicationRepository(_context);
            ApplicationScore = new ApplicationScoreRepository(_context);
            Category = new CategoryRepository(_context);
            JobSkill = new JobSkillRepository(_context);
            Education = new EducationRepository(_context);
            Experience = new ExperienceRepository(_context);
            InterviewQuestion = new InterviewQuestionRepository(_context);
            InterviewResponse = new InterviewResponseRepository(_context);
            InterviewSession = new InterviewSessionRepository(_context);
            Notification = new NotificationRepository(_context);
            Profile = new ProfileRepository(_context);
            ProfileSkill = new ProfileSkillRepository(_context);
            Project = new ProjectRepository(_context);
            Resume = new ResumeRepository(_context);
            SearchHistory = new SearchHistoryRepository(_context);
            Skill = new SkillRepository(_context);
            StatusHistory = new StatusHistoryRepository(_context);
            SystemReport = new SystemReportRepository(_context);
            CompanyReview = new CompanyReviewRepository(_context);
        }
        public async Task<int> CompleteAsync()
        {
           return await _context.SaveChangesAsync();
        }
        public async Task<IDbContextTransaction> BeginTransactionAsync()
        {
            IDbContextTransaction transaction = null;

            await _context.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                transaction = await _context.Database.BeginTransactionAsync();
            });

            return transaction;
        }
        public void Dispose()
        {
            _context.Dispose();
        }
    }
}
