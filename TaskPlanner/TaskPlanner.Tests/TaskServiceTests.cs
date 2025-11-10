using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TaskPlanner.BLL;
using TaskPlanner.Domain;
using TaskStatus = TaskPlanner.Domain.TaskStatus;

namespace TaskPlanner.Tests
{
    [TestClass]
    public class TaskServiceTests
    {
        private InMemoryRepository<TaskItem> _taskRepo = null!;
        private InMemoryRepository<TeamMember> _memberRepo = null!;
        private TaskService _taskService = null!;
        private TeamMember _member = null!;

        [TestInitialize]
        public void Setup()
        {
            _taskRepo = new InMemoryRepository<TaskItem>();
            _memberRepo = new InMemoryRepository<TeamMember>();
            _taskService = new TaskService(_taskRepo, _memberRepo);

            _member = new TeamMember
            {
                FirstName = "Іван",
                LastName = "Іванов",
                Role = "Developer",
                MaxWorkloadHours = 40
            };
            _memberRepo.Add(_member);
        }

        #region Add / GetAll / GetById / Update / Delete

        [TestMethod]
        public void AddTask_ShouldIncreaseTaskCount()
        {
            var start = DateTime.Today;
            var due = start.AddDays(5);

            var task = _taskService.AddTask("Test task", "Description", start, due);

            Assert.IsNotNull(task);
            Assert.AreEqual(1, _taskRepo.GetAll().Count());
        }

        [TestMethod]
        public void AddTask_WithEmptyTitle_ShouldThrow()
        {
            var start = DateTime.Today;
            var due = start.AddDays(5);

            try
            {
                _taskService.AddTask("", "Description", start, due);
                Assert.Fail("Очікувався виняток DomainValidationException.");
            }
            catch (DomainValidationException)
            {
                // ок
            }
        }

        [TestMethod]
        public void AddTask_WithDueEarlierThanStart_ShouldThrow()
        {
            var start = DateTime.Today;
            var due = start.AddDays(-1);

            try
            {
                _taskService.AddTask("Bad", "Desc", start, due);
                Assert.Fail("Очікувався виняток DomainValidationException.");
            }
            catch (DomainValidationException)
            {
                // ок
            }
        }

        [TestMethod]
        public void GetAllTasks_ShouldReturnAllTasks()
        {
            _taskService.AddTask("T1", "D1", DateTime.Today, DateTime.Today.AddDays(1));
            _taskService.AddTask("T2", "D2", DateTime.Today, DateTime.Today.AddDays(2));

            var tasks = _taskService.GetAllTasks().ToList();

            Assert.AreEqual(2, tasks.Count);
        }

        [TestMethod]
        public void GetById_ShouldReturnCorrectTask()
        {
            var t = _taskService.AddTask("T1", "D1", DateTime.Today, DateTime.Today.AddDays(1));

            var fetched = _taskService.GetById(t.Id);

            Assert.IsNotNull(fetched);
            Assert.AreEqual(t.Id, fetched!.Id);
        }

        [TestMethod]
        public void UpdateTask_ShouldChangeTaskFields()
        {
            var t = _taskService.AddTask("Old", "Old desc", DateTime.Today, DateTime.Today.AddDays(1));
            t.Title = "New";
            t.Description = "New desc";
            t.DueDate = t.StartDate.AddDays(10);
            t.CompletionPercent = 50;

            _taskService.UpdateTask(t);

            var updated = _taskRepo.GetById(t.Id)!;
            Assert.AreEqual("New", updated.Title);
            Assert.AreEqual("New desc", updated.Description);
            Assert.AreEqual(50, updated.CompletionPercent);
        }

        [TestMethod]
        public void UpdateTask_WithInvalidCompletionPercent_ShouldThrow()
        {
            var t = _taskService.AddTask("Task", "Desc", DateTime.Today, DateTime.Today.AddDays(1));
            t.CompletionPercent = 150; // > 100

            try
            {
                _taskService.UpdateTask(t);
                Assert.Fail("Очікувався виняток DomainValidationException.");
            }
            catch (DomainValidationException)
            {
                // ок
            }
        }

        [TestMethod]
        public void DeleteTask_ShouldRemoveTaskFromRepository()
        {
            var t = _taskService.AddTask("Task", "Desc", DateTime.Today, DateTime.Today.AddDays(1));

            _taskService.DeleteTask(t.Id);

            Assert.AreEqual(0, _taskRepo.GetAll().Count());
        }

        #endregion

        #region GetTasksByStatus / SetCompletion

        [TestMethod]
        public void GetTasksByStatus_ShouldReturnOnlyMatching()
        {
            var t1 = _taskService.AddTask("T1", "D1", DateTime.Today, DateTime.Today.AddDays(1));
            var t2 = _taskService.AddTask("T2", "D2", DateTime.Today, DateTime.Today.AddDays(1));
            var t3 = _taskService.AddTask("T3", "D3", DateTime.Today, DateTime.Today.AddDays(1));

            _taskService.SetCompletion(t1.Id, 0, TaskStatus.NotStarted);
            _taskService.SetCompletion(t2.Id, 50, TaskStatus.InProgress);
            _taskService.SetCompletion(t3.Id, 100, TaskStatus.Done);

            var inProgress = _taskService.GetTasksByStatus(TaskStatus.InProgress).ToList();

            Assert.AreEqual(1, inProgress.Count);
            Assert.AreEqual(t2.Id, inProgress[0].Id);
        }

        [TestMethod]
        public void SetCompletion_ShouldUpdateStatusAndPercent()
        {
            var task = _taskService.AddTask(
                "Task",
                "Desc",
                DateTime.Today,
                DateTime.Today.AddDays(3));

            _taskService.SetCompletion(task.Id, 100, TaskStatus.Done);

            var updated = _taskRepo.GetById(task.Id)!;
            Assert.AreEqual(100, updated.CompletionPercent);
            Assert.AreEqual(TaskStatus.Done, updated.Status);
        }

        [TestMethod]
        public void SetCompletion_InvalidPercent_ShouldThrow()
        {
            var task = _taskService.AddTask(
                "Task",
                "Desc",
                DateTime.Today,
                DateTime.Today.AddDays(3));

            try
            {
                _taskService.SetCompletion(task.Id, -10, TaskStatus.NotStarted);
                Assert.Fail("Очікувався виняток DomainValidationException.");
            }
            catch (DomainValidationException)
            {
                // ок
            }
        }

        #endregion

        #region Assign / Unassign / Workload

        [TestMethod]
        public void AssignTask_ShouldCreateAssignment()
        {
            var task = _taskService.AddTask(
                "Task",
                "Desc",
                DateTime.Today,
                DateTime.Today.AddDays(3));

            _taskService.AssignTask(task.Id, _member.Id, 10);

            var updated = _taskRepo.GetById(task.Id)!;
            Assert.AreEqual(1, updated.Assignments.Count);
            Assert.AreEqual(10, updated.Assignments[0].AssignedHours, 0.001);
        }

        [TestMethod]
        public void AssignTask_WhenOverWorkload_ShouldThrow()
        {
            var task = _taskService.AddTask(
                "Task",
                "Desc",
                DateTime.Today,
                DateTime.Today.AddDays(3));

            try
            {
                _taskService.AssignTask(task.Id, _member.Id, 1000);
                Assert.Fail("Очікувався виняток TaskAssignmentException.");
            }
            catch (TaskAssignmentException)
            {
                // ок
            }
        }

        [TestMethod]
        public void UnassignTask_ShouldRemoveAssignment()
        {
            var task = _taskService.AddTask(
                "Task",
                "Desc",
                DateTime.Today,
                DateTime.Today.AddDays(3));
            _taskService.AssignTask(task.Id, _member.Id, 5);

            _taskService.UnassignTask(task.Id, _member.Id);

            var updated = _taskRepo.GetById(task.Id)!;
            Assert.AreEqual(0, updated.Assignments.Count);
        }

        [TestMethod]
        public void GetExecutorWorkload_ShouldCalculateHoursAndPercent()
        {
            var t1 = _taskService.AddTask("T1", "D1", DateTime.Today, DateTime.Today.AddDays(1));
            var t2 = _taskService.AddTask("T2", "D2", DateTime.Today, DateTime.Today.AddDays(1));

            _taskService.AssignTask(t1.Id, _member.Id, 10);
            _taskService.AssignTask(t2.Id, _member.Id, 10);

            var workload = _taskService.GetExecutorWorkload(_member.Id);

            Assert.AreEqual(20, workload.TotalAssignedHours, 0.001);
            Assert.AreEqual(50.0, workload.LoadPercent, 0.001); // 20 з 40 годин
        }

        #endregion

        #region Deadlines

        [TestMethod]
        public void GetDeadlineState_ShouldBeOnTime_WhenDueInFuture()
        {
            var t = _taskService.AddTask(
                "Task",
                "Desc",
                DateTime.Today,
                DateTime.Today.AddDays(2)); // майбутнє

            var state = _taskService.GetDeadlineState(t.Id);

            Assert.AreEqual(TaskDeadlineState.OnTime, state);
        }

        [TestMethod]
        public void GetDeadlineState_ShouldBeOverdue_WhenDueInPastAndNotDone()
        {
            var start = DateTime.Today.AddDays(-5);
            var due = DateTime.Today.AddDays(-1); // минулий день
            var t = _taskService.AddTask("Task", "Desc", start, due);

            var state = _taskService.GetDeadlineState(t.Id);

            Assert.AreEqual(TaskDeadlineState.Overdue, state);
        }

        [TestMethod]
        public void GetDeadlineState_ShouldBeOnTime_WhenTaskDone()
        {
            var start = DateTime.Today.AddDays(-5);
            var due = DateTime.Today.AddDays(-1);
            var t = _taskService.AddTask("Task", "Desc", start, due);

            _taskService.SetCompletion(t.Id, 100, TaskStatus.Done);

            var state = _taskService.GetDeadlineState(t.Id);

            Assert.AreEqual(TaskDeadlineState.OnTime, state);
        }

        #endregion

        #region GetTasksForExecutor / GetExecutorsForTask

        [TestMethod]
        public void GetTasksForExecutor_ShouldReturnOnlyTasksOfMember()
        {
            var otherMember = new TeamMember
            {
                FirstName = "Петро",
                LastName = "Петров",
                Role = "QA",
                MaxWorkloadHours = 20
            };
            _memberRepo.Add(otherMember);

            var t1 = _taskService.AddTask("T1", "D1", DateTime.Today, DateTime.Today.AddDays(1));
            var t2 = _taskService.AddTask("T2", "D2", DateTime.Today, DateTime.Today.AddDays(1));

            _taskService.AssignTask(t1.Id, _member.Id, 5);
            _taskService.AssignTask(t2.Id, otherMember.Id, 5);

            var memberTasks = _taskService.GetTasksForExecutor(_member.Id).ToList();

            Assert.AreEqual(1, memberTasks.Count);
            Assert.AreEqual(t1.Id, memberTasks[0].Id);
        }

        [TestMethod]
        public void GetExecutorsForTask_ShouldReturnAssignedMembers()
        {
            var otherMember = new TeamMember
            {
                FirstName = "Петро",
                LastName = "Петров",
                Role = "QA",
                MaxWorkloadHours = 20
            };
            _memberRepo.Add(otherMember);

            var t = _taskService.AddTask("T1", "D1", DateTime.Today, DateTime.Today.AddDays(1));

            _taskService.AssignTask(t.Id, _member.Id, 5);
            _taskService.AssignTask(t.Id, otherMember.Id, 5);

            var executors = _taskService.GetExecutorsForTask(t.Id).ToList();

            Assert.AreEqual(2, executors.Count);
            var ids = executors.Select(e => e.Id).ToList();
            Assert.IsTrue(ids.Contains(_member.Id));
            Assert.IsTrue(ids.Contains(otherMember.Id));
        }

        #endregion

        #region SearchTasksByStatusAndDeadline / ProjectProgress

        [TestMethod]
        public void SearchTasksByStatusAndDeadline_StatusOnly()
        {
            var t1 = _taskService.AddTask("T1", "D1", DateTime.Today, DateTime.Today.AddDays(1));
            var t2 = _taskService.AddTask("T2", "D2", DateTime.Today, DateTime.Today.AddDays(1));

            _taskService.SetCompletion(t1.Id, 100, TaskStatus.Done);
            _taskService.SetCompletion(t2.Id, 0, TaskStatus.NotStarted);

            var doneTasks = _taskService.SearchTasksByStatusAndDeadline(TaskStatus.Done, null).ToList();

            Assert.AreEqual(1, doneTasks.Count);
            Assert.AreEqual(t1.Id, doneTasks[0].Id);
        }

        [TestMethod]
        public void SearchTasksByStatusAndDeadline_DeadlineExpiredOnly()
        {
            var tPast = _taskService.AddTask(
                "Past", "D",
                DateTime.Today.AddDays(-5),
                DateTime.Today.AddDays(-1));

            var tFuture = _taskService.AddTask(
                "Future", "D",
                DateTime.Today,
                DateTime.Today.AddDays(5));

            var expired = _taskService.SearchTasksByStatusAndDeadline(null, true).ToList();

            Assert.AreEqual(1, expired.Count);
            Assert.AreEqual(tPast.Id, expired[0].Id);
        }

        [TestMethod]
        public void SearchTasksByStatusAndDeadline_StatusAndDeadline()
        {
            var t1 = _taskService.AddTask(
                "DoneExpired", "D",
                DateTime.Today.AddDays(-10),
                DateTime.Today.AddDays(-1));
            var t2 = _taskService.AddTask(
                "DoneOnTime", "D",
                DateTime.Today,
                DateTime.Today.AddDays(3));
            var t3 = _taskService.AddTask(
                "NotDoneExpired", "D",
                DateTime.Today.AddDays(-10),
                DateTime.Today.AddDays(-1));

            _taskService.SetCompletion(t1.Id, 100, TaskStatus.Done);
            _taskService.SetCompletion(t2.Id, 100, TaskStatus.Done);
            _taskService.SetCompletion(t3.Id, 0, TaskStatus.NotStarted);

            var result = _taskService.SearchTasksByStatusAndDeadline(TaskStatus.Done, true).ToList();

            Assert.AreEqual(1, result.Count);
            Assert.AreEqual("DoneExpired", result[0].Title);
        }

        [TestMethod]
        public void GetProjectProgress_ShouldReturnCorrectCompletedPercent()
        {
            var t1 = _taskService.AddTask(
                "Task1", "Desc", DateTime.Today, DateTime.Today.AddDays(1));
            var t2 = _taskService.AddTask(
                "Task2", "Desc", DateTime.Today, DateTime.Today.AddDays(1));

            _taskService.SetCompletion(t1.Id, 100, TaskStatus.Done);

            var progress = _taskService.GetProjectProgress();

            Assert.AreEqual(2, progress.TotalTasks);
            Assert.AreEqual(1, progress.CompletedTasks);
            Assert.AreEqual(50.0, progress.CompletedPercent, 0.001);
        }

        [TestMethod]
        public void GetProjectProgress_WhenNoTasks_ShouldReturnZeros()
        {
            var progress = _taskService.GetProjectProgress();

            Assert.AreEqual(0, progress.TotalTasks);
            Assert.AreEqual(0, progress.CompletedTasks);
            Assert.AreEqual(0.0, progress.CompletedPercent, 0.001);
            Assert.AreEqual(0, progress.OverdueTasks);
        }

        #endregion
    }
}
