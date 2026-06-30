using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Infrastructure.Repository.IServicesRepository
{
    public interface IJobRepository : IServiceRepository<Domain.Model.Job>
    {
    }
}
