using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JobBoard.Domain.Model;
using JobBoard.Infrastructure.DTO.JobDTOS;
using JobBoard.Infrastructure.Repository;
using Microsoft.AspNetCore.Identity;

namespace JobBoard.Infrastructure.MappingHelper
{
    public class JobMapper
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IUnitOfWork _unitOfWork;
        public JobMapper(UserManager<ApplicationUser> userManager, IUnitOfWork unitOfWork)
        {
            _userManager  = userManager;
            _unitOfWork = unitOfWork;
        }
        public  GetAllJobsDTO GetJobs(Job p, string baseUrl)
        {
            return new GetAllJobsDTO
            {
                Id = p.Id,
                PublisherId= p.PublisherId,
                CompanyId = p.CompanyId ,
                CompanyName = p.Company != null ? p.Company.CompanyName : "N/A",
                Title = p.Title,
                SalaryRange = p.SalaryRange,
                Location = p.Location,
                LogoCompanyURL = p.Company != null && !string.IsNullOrEmpty(p.Company.LogoUrl) ? $"{baseUrl}{p.Company.LogoUrl}" : null,
                CompanyRating = p.Company != null ? p.Company.AverageRating : 0,
                CreatedAt = p.CreatedAt
            };
        }

        public async Task<GetJobDetailDTO> GetDetailsJob(Job job, string baseUrl)
        {
          var  NameOfPublisher = await _unitOfWork.ApplicationUser.GetBy(u => u.Id == job.PublisherId);
            return new GetJobDetailDTO
            {
                Id = job.Id,
                PublisherId= job.PublisherId,
                PublisherName= NameOfPublisher.FirstName + " " + NameOfPublisher.LastName,
                CompanyId = job.CompanyId,
                CompanyName = job.Company != null ? job.Company.CompanyName : "N/A",
                Title = job.Title,
                SalaryRange = job.SalaryRange,
                Location = job.Location,
                Description = job.Description,
                LogoCompanyURL = job.Company != null && !string.IsNullOrEmpty(job.Company.LogoUrl) ? $"{baseUrl}{job.Company.LogoUrl}" : null,
                CompanyRating = job.Company != null ? job.Company.AverageRating : 0,
                CreatedAt = job.CreatedAt
            };
           
        }
    }
}
