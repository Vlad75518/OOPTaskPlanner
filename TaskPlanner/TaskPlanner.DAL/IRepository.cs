using System;
using System.Collections.Generic;
using TaskPlanner.Domain;

namespace TaskPlanner.DAL
{
    public interface IRepository<T> where T : class, IEntity
    {
        IEnumerable<T> GetAll();
        T? GetById(Guid id);
        void Add(T entity);
        void Update(T entity);
        void Delete(Guid id);
        void SaveChanges();
    }

    public class DataAccessException : Exception
    {
        public DataAccessException(string message, Exception? inner = null)
            : base(message, inner)
        {
        }
    }
}
