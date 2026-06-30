using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JobBoard.Domain.Model;
using JobBoard.Infrastructure.Data;
using JobBoard.Infrastructure.Repository.IServicesRepository;

namespace JobBoard.Infrastructure.Repository.Implementation
{
    public class SearchHistoryRepository : ServiceRepository<SearchHistory>, ISearchHistoryRepository
    {
        private readonly JobBoard_DBContext _context;
        public SearchHistoryRepository(JobBoard_DBContext context) : base(context)
        {
            _context = context;
        }
    }
}
