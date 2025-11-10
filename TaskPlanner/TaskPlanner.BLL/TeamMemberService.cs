using System;
using System.Collections.Generic;
using System.Linq;
using TaskPlanner.DAL;
using TaskPlanner.Domain;

namespace TaskPlanner.BLL
{
    public class TeamMemberService : ITeamMemberService
    {
        private readonly IRepository<TeamMember> _repository;

        public TeamMemberService(IRepository<TeamMember> repository)
        {
            _repository = repository;
        }

        public IEnumerable<TeamMember> GetAllMembers() => _repository.GetAll();

        public TeamMember? GetById(Guid id) => _repository.GetById(id);

        public TeamMember AddMember(string firstName, string lastName, string role, double maxWorkloadHours)
        {
            if (string.IsNullOrWhiteSpace(firstName))
                throw new DomainValidationException("Ім'я виконавця не може бути порожнім.");
            if (string.IsNullOrWhiteSpace(lastName))
                throw new DomainValidationException("Прізвище виконавця не може бути порожнім.");
            if (maxWorkloadHours <= 0)
                throw new DomainValidationException("Максимальне навантаження має бути > 0.");

            var member = new TeamMember
            {
                FirstName = firstName.Trim(),
                LastName = lastName.Trim(),
                Role = role?.Trim() ?? "",
                MaxWorkloadHours = maxWorkloadHours
            };

            _repository.Add(member);
            _repository.SaveChanges();

            return member;
        }

        public void UpdateMember(TeamMember member)
        {
            if (member == null)
                throw new ArgumentNullException(nameof(member));

            if (string.IsNullOrWhiteSpace(member.FirstName) ||
                string.IsNullOrWhiteSpace(member.LastName))
            {
                throw new DomainValidationException("Ім'я та прізвище виконавця обов'язкові.");
            }

            if (member.MaxWorkloadHours <= 0)
                throw new DomainValidationException("Максимальне навантаження має бути > 0.");

            _repository.Update(member);
            _repository.SaveChanges();
        }

        public void DeleteMember(Guid id)
        {
            _repository.Delete(id);
            _repository.SaveChanges();
        }

        public IEnumerable<TeamMember> SearchMembers(string keyword)
        {
            keyword = keyword?.Trim().ToLower() ?? "";
            if (string.IsNullOrWhiteSpace(keyword))
                return GetAllMembers();

            return _repository
                .GetAll()
                .Where(m =>
                    m.FirstName.ToLower().Contains(keyword) ||
                    m.LastName.ToLower().Contains(keyword) ||
                    m.Role.ToLower().Contains(keyword));
        }
    }
}
