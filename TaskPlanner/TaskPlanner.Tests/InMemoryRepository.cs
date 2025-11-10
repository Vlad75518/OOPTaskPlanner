using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Principal;
using TaskPlanner.DAL;
using TaskPlanner.Domain;

namespace TaskPlanner.Tests
{
    internal class InMemoryRepository<T> : IRepository<T> where T : class, IEntity, new()
    {
        private readonly List<T> _items = new();

        public IEnumerable<T> GetAll() => _items.ToList();

        public T? GetById(Guid id) => _items.FirstOrDefault(e => e.Id == id);

        public void Add(T entity)
        {
            if (entity.Id == Guid.Empty)
                entity.Id = Guid.NewGuid();
            _items.Add(entity);
        }

        public void Update(T entity)
        {
            var existing = GetById(entity.Id);
            if (existing == null) return;
            var index = _items.IndexOf(existing);
            _items[index] = entity;
        }

        public void Delete(Guid id)
        {
            var existing = GetById(id);
            if (existing != null) _items.Remove(existing);
        }

        public void SaveChanges()
        {
        }
    }
}
