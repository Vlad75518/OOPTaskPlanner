using System;
using System.Collections.Generic;

namespace TaskPlanner.Domain
{
    public interface IEntity
    {
        Guid Id { get; set; }
    }

    public enum TaskStatus
    {
        NotStarted = 0,
        InProgress = 1,
        Done = 2
    }

    public enum TaskDeadlineState
    {
        OnTime,
        Overdue
    }

    public class TeamMember : IEntity
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public string FirstName { get; set; } = "";
        public string LastName { get; set; } = "";
        public string Role { get; set; } = "";

        /// <summary>
        /// Максимальне навантаження (годин) на тиждень/спринт
        /// </summary>
        public double MaxWorkloadHours { get; set; }

        public override string ToString()
        {
            return $"{FirstName} {LastName} ({Role}), макс. навантаження: {MaxWorkloadHours} год.";
        }
    }

    /// <summary>
    /// Запис про призначення виконання завдання конкретному виконавцю.
    /// </summary>
    public class TaskAssignmentInfo
    {
        public Guid TeamMemberId { get; set; }
        public double AssignedHours { get; set; }
    }

    public class TaskItem : IEntity
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public string Title { get; set; } = "";
        public string Description { get; set; } = "";

        public DateTime StartDate { get; set; } = DateTime.Today;
        public DateTime DueDate { get; set; } = DateTime.Today.AddDays(7);

        public TaskStatus Status { get; set; } = TaskStatus.NotStarted;

        /// <summary>
        /// Ступінь виконання завдання (0..100 %)
        /// </summary>
        public int CompletionPercent { get; set; }

        public List<TaskAssignmentInfo> Assignments { get; set; } = new List<TaskAssignmentInfo>();

        public override string ToString()
        {
            return $"{Title} [{Status}], готовність {CompletionPercent}%, дедлайн {DueDate:d}";
        }
    }
}
