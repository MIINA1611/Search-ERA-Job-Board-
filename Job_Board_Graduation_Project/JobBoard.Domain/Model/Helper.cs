using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Domain.Model
{
    public class Helper
    {
        public enum UserStatus // ApplicationUser Table
        {
            Active = 0,
            Inactive = 1,
            Pending = 2,
            Suspended = 3,
        }

        public enum JobType // Job Table
        {
            FullTime = 0,
            PartTime = 1,
            Remote = 2,
            Contract = 3,
            Internship = 4
        }

        public enum JobStatus // Job Table
        {
            Draft = 0,
            Open =1,
            Closed = 2,
            Pending = 3,
            Archived = 4,
            Rejected = 5
        }
        public enum ApplicationStatus // Application Table
        {
            Pending = 0,
            Reviewed = 1,
            Interviewing = 2,
            Accepted = 3,
            Rejected = 4
        }
        public const string PendingApplication = "Pending";    // كان Pendind
        public const string ReviewedApplication = "Reviewed";
        public const string InterviewingApplication = "Interviewing";
        public const string AcceptedApplication = "Accepted";
        public const string RejectedApplication = "Rejected";  // كان RejectedtedApplication
        public enum NotificationType // Notification Table
        {
            ApplicationStatusUpdate = 0,
            NewJobAlert = 1,
            InterviewInvitation = 2,
            System = 3,
            MessageReceived = 4
        }
        public enum ApplicationStatusForStatusHistory // StatusHistory Table
        {
            Pending = 0,        // الطلب لسه واصل ومحدش شافه
            AI_Screening = 1,   // الـ AI بيحلل الـ Resume حالياً
            Reviewed = 2,       // صاحب العمل شاف البروفايل
            Interviewing = 3,   // المتقدم في مرحلة الـ AI Interview
            Shortlisted = 4,    // المتقدم عدي المراحل الأولية ومرشح بقوة
            Accepted = 5,       // تم القبول النهائي
            Rejected = 6        // تم الرفض
        }
        public enum ReportType // SystemReport Table
        {
            PlatformOverview = 0,      // نظرة عامة على عدد اليوزرز والوظائف
            JobStatistics = 1,        // تقرير عن أكتر الوظائف طلباً وأكتر الشركات تفاعلاً
            UserEngagement = 2,       // معدل تسجيل الدخول ونشاط الباحثين عن عمل
            AI_MatchingAccuracy = 3,  // تقرير بيقيس دقة الـ AI في ترشيح الناس الصح
            SystemErrors = 4          // تقرير بالأخطاء التقنية أو الـ Logs الحساسة
        }

        public enum CompanyStatus
        {
            Pending = 0,   // لسه مسجلة ومستنية مراجعة الأدمن
            Approved = 1,  // اتقبلت وهتظهر في الموقع
            Rejected = 2   // اترفضت ومش هتظهر
        }
        public const string JobSeekerRole = "JobSeeker";
        public const string EmployerRole = "Employer";
        public const string AdminRole = "Admin";
        public const string ImgagUserPath = "ImagesOfUsers";
        public const string ImgagCompanyPath = "ImagesOfCompanies";
        public const string CVPath = "CVOfUsers";
    }
}
