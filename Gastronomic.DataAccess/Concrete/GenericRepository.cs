using Gastronomic.DataAccess.Context;
using Gastronomic.DataAccess.Abstract;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Gastronomic.DataAccess.Concrete
{
    public class GenericRepository<T> : IGenericRepository<T> where T : class
    {
        public void Add(T entity)
        {
            using var context = new GastronomicDbContext();
            context.Set<T>().Add(entity);
            context.SaveChanges();
        }

        public void Update(T entity)
        {
            using var context = new GastronomicDbContext();
            context.Set<T>().Update(entity);
            context.SaveChanges();
        }

        public void Delete(T entity)
        {
            using var context = new GastronomicDbContext();
            context.Set<T>().Remove(entity);
            context.SaveChanges();
        }

        public List<T> GetAll()
        {
            using var context = new GastronomicDbContext();
            return context.Set<T>().ToList();
        }

        public T GetById(int id)
        {
            using var context = new GastronomicDbContext();
            return context.Set<T>().Find(id);
        }

        public List<T> GetByFilter(Expression<Func<T, bool>> filter)
        {
            using var context = new GastronomicDbContext();
            return context.Set<T>().Where(filter).ToList();
        }
    }
}
