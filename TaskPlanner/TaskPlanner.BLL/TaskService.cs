using System;
using System.Collections.Generic;
using System.Linq;
using TaskPlanner.DAL;
using TaskPlanner.Domain;
using TaskStatus = TaskPlanner.Domain.TaskStatus;

namespace TaskPlanner.BLL
{
    public class TaskService : ITaskService
    {
        private readonly IRepository<TaskItem> _taskRepository;
        private readonly IRepository<TeamMember> _memberRepository;

        public TaskService(
            IRepository<TaskItem> taskRepository,
            IRepository<TeamMember> memberRepository)
        {
            _taskRepository = taskRepository;
            _memberRepository = memberRepository;
        }

        public IEnumerable<TaskItem> GetAllTasks() => _taskRepository.GetAll();

        public TaskItem? GetById(Guid id) => _taskRepository.GetById(id);

        public TaskItem AddTask(string title, string description, DateTime startDate, DateTime dueDate)
        {
            ValidateTaskData(title, startDate, dueDate);

            var task = new TaskItem
            {
                Title = title.Trim(),
                Description = description?.Trim() ?? "",
                StartDate = startDate,
                DueDate = dueDate,
                Status = TaskStatus.NotStarted,
                CompletionPercent = 0
            };

            _taskRepository.Add(task);
            _taskRepository.SaveChanges();

            return task;
        }

        public void UpdateTask(TaskItem task)
        {
            if (task == null) throw new ArgumentNullException(nameof(task));
            ValidateTaskData(task.Title, task.StartDate, task.DueDate);

            if (task.CompletionPercent < 0 || task.CompletionPercent > 100)
                throw new DomainValidationException("Ступінь виконання має бути в межах 0..100.");

            _taskRepository.Update(task);
            _taskRepository.SaveChanges();
        }

        public void DeleteTask(Guid id)
        {
            _taskRepository.Delete(id);
            _taskRepository.SaveChanges();
        }

        public IEnumerable<TaskItem> GetTasksByStatus(TaskStatus status)
        {
            return _taskRepository.GetAll().Where(t => t.Status == status);
        }

        public void AssignTask(Guid taskId, Guid memberId, double hours)
        {
            if (hours <= 0)
                throw new TaskAssignmentException("Кількість годин має бути > 0.");

            var task = _taskRepository.GetById(taskId)
                ?? throw new TaskAssignmentException("Завдання не знайдено.");
            var member = _memberRepository.GetById(memberId)
                ?? throw new TaskAssignmentException("Виконавця не знайдено.");

            var existing = task.Assignments.FirstOrDefault(a => a.TeamMemberId == memberId);
            if (existing == null)
            {
                existing = new TaskAssignmentInfo
                {
                    TeamMemberId = memberId,
                    AssignedHours = hours
                };
                task.Assignments.Add(existing);
            }
            else
            {
                existing.AssignedHours += hours;
            }

            // Перевірка завантаженості
            var workload = GetExecutorWorkload(memberId);
            if (workload.TotalAssignedHours > member.MaxWorkloadHours)
            {
                // Відкотити зміни
                existing.AssignedHours -= hours;
                if (existing.AssignedHours <= 0)
                {
                    task.Assignments.Remove(existing);
                }

                throw new TaskAssignmentException(
                    $"Перевищено максимальне навантаження для виконавця {member.FirstName} {member.LastName}."
                );
            }

            _taskRepository.Update(task);
            _taskRepository.SaveChanges();
        }

        public void UnassignTask(Guid taskId, Guid memberId)
        {
            var task = _taskRepository.GetById(taskId)
                ?? throw new TaskAssignmentException("Завдання не знайдено.");
            var existing = task.Assignments.FirstOrDefault(a => a.TeamMemberId == memberId);
            if (existing != null)
            {
                task.Assignments.Remove(existing);
                _taskRepository.Update(task);
                _taskRepository.SaveChanges();
            }
        }

        public void SetCompletion(Guid taskId, int completionPercent, TaskStatus status)
        {
            if (completionPercent < 0 || completionPercent > 100)
                throw new DomainValidationException("Ступінь виконання має бути в межах 0..100.");

            var task = _taskRepository.GetById(taskId)
                ?? throw new DomainValidationException("Завдання не знайдено.");

            task.CompletionPercent = completionPercent;
            task.Status = status;

            _taskRepository.Update(task);
            _taskRepository.SaveChanges();
        }

        public TaskDeadlineState GetDeadlineState(Guid taskId)
        {
            var task = _taskRepository.GetById(taskId)
                ?? throw new DomainValidationException("Завдання не знайдено.");

            if (task.Status == TaskStatus.Done)
                return TaskDeadlineState.OnTime;

            return task.DueDate.Date < DateTime.Today
                ? TaskDeadlineState.Overdue
                : TaskDeadlineState.OnTime;
        }

        public ExecutorWorkloadInfo GetExecutorWorkload(Guid memberId)
        {
            var member = _memberRepository.GetById(memberId)
                ?? throw new DomainValidationException("Виконавця не знайдено.");

            var tasks = _taskRepository.GetAll();

            var totalHours = tasks
                .SelectMany(t => t.Assignments
                    .Where(a => a.TeamMemberId == memberId)
                    .Select(a => a.AssignedHours))
                .Sum();

            double percent = member.MaxWorkloadHours > 0
                ? totalHours / member.MaxWorkloadHours * 100.0
                : 0.0;

            return new ExecutorWorkloadInfo(member, totalHours, percent);
        }

        public ProjectProgressInfo GetProjectProgress()
        {
            var tasks = _taskRepository.GetAll().ToList();
            if (!tasks.Any())
                return new ProjectProgressInfo(0, 0, 0, 0);

            int total = tasks.Count;
            int completed = tasks.Count(t => t.Status == TaskStatus.Done);
            double completedPercent = (double)completed / total * 100.0;
            int overdue = tasks.Count(t =>
                t.Status != TaskStatus.Done &&
                t.DueDate.Date < DateTime.Today);

            return new ProjectProgressInfo(total, completed, completedPercent, overdue);
        }

        public IEnumerable<TaskItem> GetTasksForExecutor(Guid memberId)
        {
            return _taskRepository
                .GetAll()
                .Where(t => t.Assignments.Any(a => a.TeamMemberId == memberId));
        }

        public IEnumerable<TeamMember> GetExecutorsForTask(Guid taskId)
        {
            var task = _taskRepository.GetById(taskId)
                ?? throw new DomainValidationException("Завдання не знайдено.");

            var memberIds = task.Assignments.Select(a => a.TeamMemberId).Distinct();

            return _memberRepository
                .GetAll()
                .Where(m => memberIds.Contains(m.Id));
        }

        public IEnumerable<TaskItem> SearchTasksByStatusAndDeadline(
            TaskStatus? status,
            bool? isDeadlineExpired)
        {
            var tasks = _taskRepository.GetAll();

            if (status.HasValue)
                tasks = tasks.Where(t => t.Status == status.Value);

            if (isDeadlineExpired.HasValue)
            {
                if (isDeadlineExpired.Value)
                    tasks = tasks.Where(t => t.DueDate.Date < DateTime.Today);
                else
                    tasks = tasks.Where(t => t.DueDate.Date >= DateTime.Today);
            }

            return tasks;
        }

        private static void ValidateTaskData(string title, DateTime startDate, DateTime dueDate)
        {
            if (string.IsNullOrWhiteSpace(title))
                throw new DomainValidationException("Назва завдання не може бути порожньою.");

            if (dueDate < startDate)
                throw new DomainValidationException("Дедлайн не може бути раніше дати початку.");
        }
    }
}
