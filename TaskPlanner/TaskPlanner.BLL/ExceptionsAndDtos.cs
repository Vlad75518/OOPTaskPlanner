using System;
using TaskPlanner.Domain;

namespace TaskPlanner.BLL
{
    public class DomainValidationException : Exception
    {
        public DomainValidationException(string message) : base(message) { }
    }

    public class TaskAssignmentException : Exception
    {
        public TaskAssignmentException(string message) : base(message) { }
    }

    public record ExecutorWorkloadInfo(TeamMember Member, double TotalAssignedHours, double LoadPercent);

    public record ProjectProgressInfo(
        int TotalTasks,
        int CompletedTasks,
        double CompletedPercent,
        int OverdueTasks);
}
