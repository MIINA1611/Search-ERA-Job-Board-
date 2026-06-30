using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Infrastructure.Repository
{
    public interface IServiceRepository<T> where T : class
    {
        public Task<T> GetBy(Expression<Func<T, bool>>? predication = null, string? wordInclude = null, bool asNoTracking = false);
        public Task<List<T>> GetAll(Expression<Func<T, bool>>? predication = null, string? wordInclude = null);
        public Task AddAsync(T Entity);
        public Task AddRangeAsync(List<T> Entity);
        public void DeleteAlways(T Entites);
        public void DeleteRange(List<T> Entites);
        public void Update(T Entity);
        public  Task<int> CountAsync();
        public Task<int> CountAsync(Expression<Func<T, bool>> criteria);
    }
}
