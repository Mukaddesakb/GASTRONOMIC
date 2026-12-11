using System.Linq.Expressions;

namespace Gastronomic.DataAccess.Abstract
{
    public interface IGenericRepository<T> where T : class
    {
        void Add(T entity);
        void Update(T entity);
        void Delete(T entity);
        List<T> GetAll();
        T GetById(int id);
        List<T> GetByFilter(Expression<Func<T, bool>> filter);
    }
}