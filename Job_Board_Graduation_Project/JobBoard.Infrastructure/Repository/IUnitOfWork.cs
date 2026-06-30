using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JobBoard.Infrastructure.Repository.IServicesRepository;
using Microsoft.EntityFrameworkCore.Storage;

namespace JobBoard.Infrastructure.Repository
{
    public interface IUnitOfWork : IDisposable
    {
        IApplicationUserRepository ApplicationUser { get; }
        IJobRepository Job { get; }
        ICompanyRepository Company { get; }
        IApplicationRepository Application { get; }
        IApplicationScoreRepository ApplicationScore { get; }
        ICategoryRepository Category { get; }
        IEducationRepository Education { get; }
        IExperienceRepository Experience { get; }
        IInterviewQuestionRepository InterviewQuestion { get; }
        IInterviewResponseRepository InterviewResponse { get; }
        IInterviewSessionRepository InterviewSession { get; }
        IJobSkillRepository JobSkill { get; }
        INotificationRepository Notification { get; }
        IProfileRepository Profile { get; }
        IProfileSkillRepository ProfileSkill { get; }
        IProjectRepository Project { get; }
        IResumeRepository Resume { get; }
        ISearchHistoryRepository SearchHistory { get; }
        ISkillRepository Skill { get; }
        IStatusHistoryRepository StatusHistory { get; }
        ISystemReportRepository SystemReport { get; }
        ICompanyReviewRepository CompanyReview { get; }
        Task<IDbContextTransaction> BeginTransactionAsync();
        Task<int> CompleteAsync();
    }
}
