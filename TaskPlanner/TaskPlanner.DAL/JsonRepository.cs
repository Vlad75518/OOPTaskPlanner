using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using TaskPlanner.Domain;

namespace TaskPlanner.DAL
{
    public class JsonRepository<T> : IRepository<T> where T : class, IEntity, new()
    {
        private readonly string _filePath;
        private readonly List<T> _items;
        private readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true
        };

        public JsonRepository(string filePath)
        {
            _filePath = filePath;
            _items = LoadFromFile();
        }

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
            if (existing == null)
                throw new DataAccessException($"Об'єкт з Id={entity.Id} не знайдено для оновлення.");

            var index = _items.IndexOf(existing);
            _items[index] = entity;
        }

        public void Delete(Guid id)
        {
            var existing = GetById(id);
            if (existing != null)
            {
                _items.Remove(existing);
            }
        }

        public void SaveChanges()
        {
            try
            {
                var directory = Path.GetDirectoryName(_filePath);
                if (!string.IsNullOrWhiteSpace(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var json = JsonSerializer.Serialize(_items, _jsonOptions);
                File.WriteAllText(_filePath, json);
            }
            catch (Exception ex)
            {
                throw new DataAccessException("Помилка збереження даних у файл.", ex);
            }
        }

        private List<T> LoadFromFile()
        {
            try
            {
                if (!File.Exists(_filePath))
                {
                    return new List<T>();
                }

                var json = File.ReadAllText(_filePath);
                if (string.IsNullOrWhiteSpace(json))
                    return new List<T>();

                var items = JsonSerializer.Deserialize<List<T>>(json, _jsonOptions);
                return items ?? new List<T>();
            }
            catch (Exception ex)
            {
                throw new DataAccessException("Помилка читання даних з файлу.", ex);
            }
        }
    }
}
