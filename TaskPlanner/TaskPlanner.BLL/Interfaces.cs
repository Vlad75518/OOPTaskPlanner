using System;
using System.Collections.Generic;
using TaskPlanner.Domain;
using TaskStatus = TaskPlanner.Domain.TaskStatus;

namespace TaskPlanner.BLL
{
    public interface ITeamMemberService
    {
        IEnumerable<TeamMember> GetAllMembers();
        TeamMember? GetById(Guid id);
        TeamMember AddMember(string firstName, string lastName, string role, double maxWorkloadHours);
        void UpdateMember(TeamMember member);
        void DeleteMember(Guid id);
        IEnumerable<TeamMember> SearchMembers(string keyword);
    }

    public interface ITaskService
    {
        IEnumerable<TaskItem> GetAllTasks();
        TaskItem? GetById(Guid id);
        TaskItem AddTask(string title, string description, DateTime startDate, DateTime dueDate);
        void UpdateTask(TaskItem task);
        void DeleteTask(Guid id);

        IEnumerable<TaskItem> GetTasksByStatus(TaskStatus status);

        // Розподіл завдань
        void AssignTask(Guid taskId, Guid memberId, double hours);
        void UnassignTask(Guid taskId, Guid memberId);

        // Оновлення статусу/ступеня виконання
        void SetCompletion(Guid taskId, int completionPercent, TaskStatus status);

        // Перевірка дедлайнів, завантаженості, стану проекту
        TaskDeadlineState GetDeadlineState(Guid taskId);
        ExecutorWorkloadInfo GetExecutorWorkload(Guid memberId);
        ProjectProgressInfo GetProjectProgress();

        // Пошук
        IEnumerable<TaskItem> GetTasksForExecutor(Guid memberId);          // 4.1
        IEnumerable<TeamMember> GetExecutorsForTask(Guid taskId);          // 4.2
        IEnumerable<TaskItem> SearchTasksByStatusAndDeadline(
            TaskStatus? status,
            bool? isDeadlineExpired);                                      // 4.3
    }
}
