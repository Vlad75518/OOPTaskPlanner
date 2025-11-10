using System;
using System.Globalization;
using System.Linq;
using TaskPlanner.BLL;
using TaskPlanner.DAL;
using TaskPlanner.Domain;
using TaskStatus = TaskPlanner.Domain.TaskStatus;

namespace TaskPlanner.PL
{
    internal class Program
    {
        private static ITeamMemberService _memberService = null!;
        private static ITaskService _taskService = null!;

        private static void Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.InputEncoding = System.Text.Encoding.UTF8;

            // Ініціалізація репозиторіїв (файли збереження)
            var memberRepo = new JsonRepository<TeamMember>("data/members.json");
            var taskRepo = new JsonRepository<TaskItem>("data/tasks.json");

            _memberService = new TeamMemberService(memberRepo);
            _taskService = new TaskService(taskRepo, memberRepo);

            RunMainMenu();
        }

        private static void RunMainMenu()
        {
            while (true)
            {
                Console.Clear();
                Console.WriteLine("=== ПЛАНУВАЛЬНИК ЗАВДАНЬ ===");
                Console.WriteLine("1. Управління членами команди");
                Console.WriteLine("2. Управління завданнями");
                Console.WriteLine("3. Розподіл та виконання завдань");
                Console.WriteLine("4. Пошук");
                Console.WriteLine("5. Перегляд стану проекту");
                Console.WriteLine("0. Вихід");
                Console.Write("Ваш вибір: ");

                var key = Console.ReadLine();
                switch (key)
                {
                    case "1":
                        MembersMenu();
                        break;
                    case "2":
                        TasksMenu();
                        break;
                    case "3":
                        DistributionMenu();
                        break;
                    case "4":
                        SearchMenu();
                        break;
                    case "5":
                        ShowProjectStatus();
                        break;
                    case "0":
                        return;
                    default:
                        Console.WriteLine("Невірний вибір. Натисніть будь-яку клавішу...");
                        Console.ReadKey();
                        break;
                }
            }
        }

        #region Members

        private static void MembersMenu()
        {
            while (true)
            {
                Console.Clear();
                Console.WriteLine("=== ЧЛЕНИ КОМАНДИ ===");
                Console.WriteLine("1. Показати всіх");
                Console.WriteLine("2. Додати виконавця");
                Console.WriteLine("3. Редагувати виконавця");
                Console.WriteLine("4. Видалити виконавця");
                Console.WriteLine("0. Назад");
                Console.Write("Ваш вибір: ");
                var key = Console.ReadLine();

                try
                {
                    switch (key)
                    {
                        case "1":
                            ShowAllMembers();
                            break;
                        case "2":
                            AddMember();
                            break;
                        case "3":
                            EditMember();
                            break;
                        case "4":
                            DeleteMember();
                            break;
                        case "0":
                            return;
                        default:
                            Console.WriteLine("Невірний вибір.");
                            Pause();
                            break;
                    }
                }
                catch (Exception ex)
                {
                    ShowError(ex);
                }
            }
        }

        private static void ShowAllMembers()
        {
            Console.Clear();
            var members = _memberService.GetAllMembers().ToList();
            if (!members.Any())
            {
                Console.WriteLine("Немає жодного виконавця.");
            }
            else
            {
                for (int i = 0; i < members.Count; i++)
                {
                    Console.WriteLine($"{i + 1}. {members[i]} (Id: {members[i].Id})");
                }
            }

            Pause();
        }

        private static void AddMember()
        {
            Console.Clear();
            Console.WriteLine("=== ДОДАТИ ВИКОНАВЦЯ ===");
            string firstName = ReadNonEmpty("Ім'я: ");
            string lastName = ReadNonEmpty("Прізвище: ");
            Console.Write("Роль (позиція в команді): ");
            string role = Console.ReadLine() ?? "";
            double maxHours = ReadDouble("Максимальне навантаження (годин): ", min: 0.1);

            _memberService.AddMember(firstName, lastName, role, maxHours);

            Console.WriteLine("Виконавця додано.");
            Pause();
        }

        private static void EditMember()
        {
            var members = _memberService.GetAllMembers().ToList();
            if (!members.Any())
            {
                Console.WriteLine("Немає виконавців для редагування.");
                Pause();
                return;
            }

            Console.Clear();
            Console.WriteLine("=== РЕДАГУВАННЯ ВИКОНАВЦЯ ===");
            var member = SelectFromList("Оберіть виконавця:", members, m => m.ToString());
            if (member == null)
                return;

            Console.WriteLine("Залиште поле порожнім, якщо не хочете змінювати.");

            string firstName = ReadOptional($"Ім'я ({member.FirstName}): ");
            string lastName = ReadOptional($"Прізвище ({member.LastName}): ");
            string role = ReadOptional($"Роль ({member.Role}): ");

            if (!string.IsNullOrWhiteSpace(firstName))
                member.FirstName = firstName;
            if (!string.IsNullOrWhiteSpace(lastName))
                member.LastName = lastName;
            if (!string.IsNullOrWhiteSpace(role))
                member.Role = role;

            string maxHoursStr = ReadOptional($"Максимальне навантаження ({member.MaxWorkloadHours}): ");
            if (double.TryParse(maxHoursStr, NumberStyles.Any, CultureInfo.InvariantCulture, out double maxHours) &&
                maxHours > 0)
            {
                member.MaxWorkloadHours = maxHours;
            }

            _memberService.UpdateMember(member);
            Console.WriteLine("Дані оновлено.");
            Pause();
        }

        private static void DeleteMember()
        {
            var members = _memberService.GetAllMembers().ToList();
            if (!members.Any())
            {
                Console.WriteLine("Немає виконавців для видалення.");
                Pause();
                return;
            }

            Console.Clear();
            Console.WriteLine("=== ВИДАЛЕННЯ ВИКОНАВЦЯ ===");
            var member = SelectFromList("Оберіть виконавця:", members, m => m.ToString());
            if (member == null)
                return;

            Console.Write($"Дійсно видалити {member.FirstName} {member.LastName}? (y/n): ");
            var confirm = Console.ReadLine();
            if (confirm?.ToLower() == "y")
            {
                _memberService.DeleteMember(member.Id);
                Console.WriteLine("Виконавця видалено.");
            }
            else
            {
                Console.WriteLine("Скасовано.");
            }

            Pause();
        }

        #endregion

        #region Tasks

        private static void TasksMenu()
        {
            while (true)
            {
                Console.Clear();
                Console.WriteLine("=== ЗАВДАННЯ ===");
                Console.WriteLine("1. Показати всі завдання");
                Console.WriteLine("2. Додати завдання");
                Console.WriteLine("3. Редагувати завдання");
                Console.WriteLine("4. Видалити завдання");
                Console.WriteLine("5. Показати виконані / невиконані");
                Console.WriteLine("0. Назад");
                Console.Write("Ваш вибір: ");

                var key = Console.ReadLine();
                try
                {
                    switch (key)
                    {
                        case "1":
                            ShowAllTasks();
                            break;
                        case "2":
                            AddTask();
                            break;
                        case "3":
                            EditTask();
                            break;
                        case "4":
                            DeleteTask();
                            break;
                        case "5":
                            ShowTasksByStatus();
                            break;
                        case "0":
                            return;
                        default:
                            Console.WriteLine("Невірний вибір.");
                            Pause();
                            break;
                    }
                }
                catch (Exception ex)
                {
                    ShowError(ex);
                }
            }
        }

        private static void ShowAllTasks()
        {
            Console.Clear();
            var tasks = _taskService.GetAllTasks().ToList();
            if (!tasks.Any())
            {
                Console.WriteLine("Немає жодного завдання.");
            }
            else
            {
                PrintTaskList(tasks);
            }

            Pause();
        }

        private static void AddTask()
        {
            Console.Clear();
            Console.WriteLine("=== ДОДАТИ ЗАВДАННЯ ===");
            string title = ReadNonEmpty("Назва: ");
            Console.Write("Опис: ");
            string description = Console.ReadLine() ?? "";
            DateTime startDate = ReadDate("Дата початку (рррр-мм-дд): ");
            DateTime dueDate = ReadDate("Дедлайн (рррр-мм-дд): ");

            _taskService.AddTask(title, description, startDate, dueDate);
            Console.WriteLine("Завдання додано.");
            Pause();
        }

        private static void EditTask()
        {
            var tasks = _taskService.GetAllTasks().ToList();
            if (!tasks.Any())
            {
                Console.WriteLine("Немає завдань для редагування.");
                Pause();
                return;
            }

            Console.Clear();
            Console.WriteLine("=== РЕДАГУВАННЯ ЗАВДАННЯ ===");
            var task = SelectFromList("Оберіть завдання:", tasks, t => t.ToString());
            if (task == null)
                return;

            Console.WriteLine("Залиште поле порожнім, якщо не хочете змінювати.");

            string title = ReadOptional($"Назва ({task.Title}): ");
            string description = ReadOptional($"Опис ({task.Description}): ");
            string startDateStr = ReadOptional($"Дата початку ({task.StartDate:yyyy-MM-dd}): ");
            string dueDateStr = ReadOptional($"Дедлайн ({task.DueDate:yyyy-MM-dd}): ");

            if (!string.IsNullOrWhiteSpace(title))
                task.Title = title;
            if (!string.IsNullOrWhiteSpace(description))
                task.Description = description;

            if (DateTime.TryParse(startDateStr, out var startDate))
                task.StartDate = startDate;
            if (DateTime.TryParse(dueDateStr, out var dueDate))
                task.DueDate = dueDate;

            _taskService.UpdateTask(task);
            Console.WriteLine("Дані завдання оновлено.");
            Pause();
        }

        private static void DeleteTask()
        {
            var tasks = _taskService.GetAllTasks().ToList();
            if (!tasks.Any())
            {
                Console.WriteLine("Немає завдань для видалення.");
                Pause();
                return;
            }

            Console.Clear();
            Console.WriteLine("=== ВИДАЛЕННЯ ЗАВДАННЯ ===");
            var task = SelectFromList("Оберіть завдання:", tasks, t => t.ToString());
            if (task == null)
                return;

            Console.Write($"Дійсно видалити \"{task.Title}\"? (y/n): ");
            var confirm = Console.ReadLine();
            if (confirm?.ToLower() == "y")
            {
                _taskService.DeleteTask(task.Id);
                Console.WriteLine("Завдання видалено.");
            }
            else
            {
                Console.WriteLine("Скасовано.");
            }

            Pause();
        }

        private static void ShowTasksByStatus()
        {
            Console.Clear();
            Console.WriteLine("1. Показати виконані");
            Console.WriteLine("2. Показати невиконані");
            Console.Write("Ваш вибір: ");
            var key = Console.ReadLine();

            TaskStatus status;
            if (key == "1")
                status = TaskStatus.Done;
            else if (key == "2")
                status = TaskStatus.NotStarted; // або NotStarted/InProgress – можна розширити
            else
            {
                Console.WriteLine("Невірний вибір.");
                Pause();
                return;
            }

            var tasks = _taskService.GetTasksByStatus(status).ToList();
            if (!tasks.Any())
            {
                Console.WriteLine("Немає завдань з таким статусом.");
            }
            else
            {
                PrintTaskList(tasks);
            }

            Pause();
        }

        #endregion

        #region Distribution & progress

        private static void DistributionMenu()
        {
            while (true)
            {
                Console.Clear();
                Console.WriteLine("=== РОЗПОДІЛ ТА ВИКОНАННЯ ЗАВДАНЬ ===");
                Console.WriteLine("1. Призначити завдання виконавцю");
                Console.WriteLine("2. Зняти завдання з виконавця");
                Console.WriteLine("3. Вказати ступінь виконання / статус");
                Console.WriteLine("4. Перевірити термін виконання завдання (триває / закінчився)");
                Console.WriteLine("5. Перевірити завантаженість виконавця");
                Console.WriteLine("0. Назад");
                Console.Write("Ваш вибір: ");

                var key = Console.ReadLine();
                try
                {
                    switch (key)
                    {
                        case "1":
                            AssignTaskToMember();
                            break;
                        case "2":
                            UnassignTaskFromMember();
                            break;
                        case "3":
                            UpdateTaskCompletion();
                            break;
                        case "4":
                            CheckTaskDeadline();
                            break;
                        case "5":
                            CheckExecutorWorkload();
                            break;
                        case "0":
                            return;
                        default:
                            Console.WriteLine("Невірний вибір.");
                            Pause();
                            break;
                    }
                }
                catch (Exception ex)
                {
                    ShowError(ex);
                }
            }
        }

        private static void AssignTaskToMember()
        {
            var tasks = _taskService.GetAllTasks().ToList();
            var members = _memberService.GetAllMembers().ToList();

            if (!tasks.Any())
            {
                Console.WriteLine("Немає завдань.");
                Pause();
                return;
            }

            if (!members.Any())
            {
                Console.WriteLine("Немає виконавців.");
                Pause();
                return;
            }

            Console.Clear();
            var task = SelectFromList("Оберіть завдання:", tasks, t => t.ToString());
            if (task == null) return;

            var member = SelectFromList("Оберіть виконавця:", members, m => m.ToString());
            if (member == null) return;

            double hours = ReadDouble("Скільки годин призначити: ", min: 0.1);

            _taskService.AssignTask(task.Id, member.Id, hours);
            Console.WriteLine("Призначення збережено.");
            Pause();
        }

        private static void UnassignTaskFromMember()
        {
            var tasks = _taskService.GetAllTasks().ToList();
            if (!tasks.Any())
            {
                Console.WriteLine("Немає завдань.");
                Pause();
                return;
            }

            Console.Clear();
            var task = SelectFromList("Оберіть завдання:", tasks, t => t.ToString());
            if (task == null) return;

            var executors = _taskService.GetExecutorsForTask(task.Id).ToList();
            if (!executors.Any())
            {
                Console.WriteLine("Для цього завдання немає призначених виконавців.");
                Pause();
                return;
            }

            var member = SelectFromList("Оберіть виконавця для зняття:", executors, m => m.ToString());
            if (member == null) return;

            _taskService.UnassignTask(task.Id, member.Id);
            Console.WriteLine("Виконавця знято із завдання.");
            Pause();
        }

        private static void UpdateTaskCompletion()
        {
            var tasks = _taskService.GetAllTasks().ToList();
            if (!tasks.Any())
            {
                Console.WriteLine("Немає завдань.");
                Pause();
                return;
            }

            Console.Clear();
            Console.WriteLine("=== ОНОВЛЕННЯ СТУПЕНЯ ВИКОНАННЯ ===");
            var task = SelectFromList("Оберіть завдання:", tasks, t => t.ToString());
            if (task == null) return;

            int percent = (int)ReadDouble("Введіть відсоток виконання (0..100): ", 0, 100);

            Console.WriteLine("Статус:");
            Console.WriteLine("1. NotStarted");
            Console.WriteLine("2. InProgress");
            Console.WriteLine("3. Done");
            Console.Write("Ваш вибір: ");
            var statusKey = Console.ReadLine();

            TaskStatus status = task.Status;
            switch (statusKey)
            {
                case "1": status = TaskStatus.NotStarted; break;
                case "2": status = TaskStatus.InProgress; break;
                case "3": status = TaskStatus.Done; break;
                default:
                    Console.WriteLine("Невірний вибір статусу.");
                    Pause();
                    return;
            }

            _taskService.SetCompletion(task.Id, percent, status);
            Console.WriteLine("Дані виконання оновлено.");
            Pause();
        }

        private static void CheckTaskDeadline()
        {
            var tasks = _taskService.GetAllTasks().ToList();
            if (!tasks.Any())
            {
                Console.WriteLine("Немає завдань.");
                Pause();
                return;
            }

            Console.Clear();
            Console.WriteLine("=== ПЕРЕВІРКА ДЕДЛАЙНУ ЗАВДАННЯ ===");
            var task = SelectFromList("Оберіть завдання:", tasks, t => t.ToString());
            if (task == null) return;

            var state = _taskService.GetDeadlineState(task.Id);
            Console.WriteLine(state == TaskDeadlineState.OnTime
                ? "Термін виконання триває / завдання виконано вчасно."
                : "Термін виконання завдання минув (прострочене).");

            Pause();
        }

        private static void CheckExecutorWorkload()
        {
            var members = _memberService.GetAllMembers().ToList();
            if (!members.Any())
            {
                Console.WriteLine("Немає виконавців.");
                Pause();
                return;
            }

            Console.Clear();
            Console.WriteLine("=== ПЕРЕВІРКА ЗАВАНТАЖЕНОСТІ ВИКОНАВЦЯ ===");
            var member = SelectFromList("Оберіть виконавця:", members, m => m.ToString());
            if (member == null) return;

            var workload = _taskService.GetExecutorWorkload(member.Id);
            Console.WriteLine($"Виконавець: {workload.Member.FirstName} {workload.Member.LastName}");
            Console.WriteLine($"Призначено годин: {workload.TotalAssignedHours}");
            Console.WriteLine($"Макс. навантаження: {workload.Member.MaxWorkloadHours}");
            Console.WriteLine($"Завантаженість: {workload.LoadPercent:F1}%");
            Pause();
        }

        #endregion

        #region Search & project status

        private static void SearchMenu()
        {
            while (true)
            {
                Console.Clear();
                Console.WriteLine("=== ПОШУК ===");
                Console.WriteLine("1. Пошук виконавця та його завдань");
                Console.WriteLine("2. Пошук виконавців певного завдання");
                Console.WriteLine("3. Пошук виконаних/невиконаних завдань (дедлайн сплив/триває)");
                Console.WriteLine("0. Назад");
                Console.Write("Ваш вибір: ");

                var key = Console.ReadLine();
                try
                {
                    switch (key)
                    {
                        case "1":
                            SearchMemberAndTasks();
                            break;
                        case "2":
                            SearchExecutorsOfTask();
                            break;
                        case "3":
                            SearchTasksByStatusAndDeadline();
                            break;
                        case "0":
                            return;
                        default:
                            Console.WriteLine("Невірний вибір.");
                            Pause();
                            break;
                    }
                }
                catch (Exception ex)
                {
                    ShowError(ex);
                }
            }
        }

        private static void SearchMemberAndTasks()
        {
            Console.Clear();
            string keyword = ReadNonEmpty("Введіть ключове слово для пошуку виконавця: ");
            var members = _memberService.SearchMembers(keyword).ToList();

            if (!members.Any())
            {
                Console.WriteLine("Виконавців не знайдено.");
                Pause();
                return;
            }

            var member = SelectFromList("Оберіть виконавця:", members, m => m.ToString());
            if (member == null) return;

            Console.WriteLine();
            Console.WriteLine("Завдання цього виконавця:");
            var tasks = _taskService.GetTasksForExecutor(member.Id).ToList();
            if (!tasks.Any())
            {
                Console.WriteLine("Немає призначених завдань.");
            }
            else
            {
                PrintTaskList(tasks);
            }

            Pause();
        }

        private static void SearchExecutorsOfTask()
        {
            var tasks = _taskService.GetAllTasks().ToList();
            if (!tasks.Any())
            {
                Console.WriteLine("Немає завдань.");
                Pause();
                return;
            }

            Console.Clear();
            var task = SelectFromList("Оберіть завдання:", tasks, t => t.ToString());
            if (task == null) return;

            var executors = _taskService.GetExecutorsForTask(task.Id).ToList();
            if (!executors.Any())
            {
                Console.WriteLine("Немає призначених виконавців.");
            }
            else
            {
                for (int i = 0; i < executors.Count; i++)
                {
                    Console.WriteLine($"{i + 1}. {executors[i]}");
                }
            }

            Pause();
        }

        private static void SearchTasksByStatusAndDeadline()
        {
            Console.Clear();
            Console.WriteLine("=== Пошук завдань ===");
            Console.WriteLine("Статус:");
            Console.WriteLine("0. Будь-який");
            Console.WriteLine("1. NotStarted");
            Console.WriteLine("2. InProgress");
            Console.WriteLine("3. Done");
            Console.Write("Ваш вибір: ");
            var statusKey = Console.ReadLine();

            TaskStatus? status = null;
            switch (statusKey)
            {
                case "1": status = TaskStatus.NotStarted; break;
                case "2": status = TaskStatus.InProgress; break;
                case "3": status = TaskStatus.Done; break;
            }

            Console.WriteLine("Дедлайн:");
            Console.WriteLine("0. Не враховувати");
            Console.WriteLine("1. Термін сплив");
            Console.WriteLine("2. Термін триває");
            Console.Write("Ваш вибір: ");
            var dlKey = Console.ReadLine();

            bool? expired = dlKey switch
            {
                "1" => true,
                "2" => false,
                _ => null
            };

            var tasks = _taskService.SearchTasksByStatusAndDeadline(status, expired).ToList();
            if (!tasks.Any())
            {
                Console.WriteLine("Завдань не знайдено.");
            }
            else
            {
                PrintTaskList(tasks);
            }

            Pause();
        }

        private static void ShowProjectStatus()
        {
            Console.Clear();
            Console.WriteLine("=== СТАН ВИКОНАННЯ ПРОЕКТУ ===");
            var info = _taskService.GetProjectProgress();

            Console.WriteLine($"Всього завдань: {info.TotalTasks}");
            Console.WriteLine($"Виконано: {info.CompletedTasks}");
            Console.WriteLine($"Відсоток виконання: {info.CompletedPercent:F1}%");
            Console.WriteLine($"Прострочених завдань: {info.OverdueTasks}");

            Pause();
        }

        #endregion

        #region Helpers

        private static void PrintTaskList(System.Collections.Generic.List<TaskItem> tasks)
        {
            for (int i = 0; i < tasks.Count; i++)
            {
                var t = tasks[i];
                Console.WriteLine($"{i + 1}. {t.Title}");
                Console.WriteLine($"   Опис: {t.Description}");
                Console.WriteLine($"   Статус: {t.Status}, готовність: {t.CompletionPercent}%");
                Console.WriteLine($"   Початок: {t.StartDate:yyyy-MM-dd}, дедлайн: {t.DueDate:yyyy-MM-dd}");
                Console.WriteLine();
            }
        }

        private static void ShowError(Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("ПОМИЛКА: " + ex.Message);
            Console.ResetColor();
            Pause();
        }

        private static void Pause()
        {
            Console.WriteLine("Натисніть будь-яку клавішу для продовження...");
            Console.ReadKey();
        }

        private static string ReadNonEmpty(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                var value = Console.ReadLine();
                if (!string.IsNullOrWhiteSpace(value))
                    return value.Trim();

                Console.WriteLine("Поле не може бути порожнім.");
            }
        }

        private static string ReadOptional(string prompt)
        {
            Console.Write(prompt);
            return Console.ReadLine() ?? "";
        }

        private static double ReadDouble(string prompt, double? min = null, double? max = null)
        {
            while (true)
            {
                Console.Write(prompt);
                var s = Console.ReadLine();

                if (double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out double value))
                {
                    if (min.HasValue && value < min.Value)
                    {
                        Console.WriteLine($"Значення має бути не менше {min.Value}.");
                        continue;
                    }

                    if (max.HasValue && value > max.Value)
                    {
                        Console.WriteLine($"Значення має бути не більше {max.Value}.");
                        continue;
                    }

                    return value;
                }

                Console.WriteLine("Невірний формат числа.");
            }
        }

        private static DateTime ReadDate(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                var s = Console.ReadLine();
                if (DateTime.TryParse(s, out var date))
                    return date;

                Console.WriteLine("Невірний формат дати. Використовуйте рррр-мм-дд.");
            }
        }

        private static TItem? SelectFromList<TItem>(
            string title,
            System.Collections.Generic.List<TItem> items,
            Func<TItem, string> display)
        {
            if (!items.Any())
                return default;

            Console.WriteLine(title);
            for (int i = 0; i < items.Count; i++)
            {
                Console.WriteLine($"{i + 1}. {display(items[i])}");
            }

            int index = (int)ReadDouble("Номер: ", 1, items.Count);
            return items[index - 1];
        }

        #endregion
    }
}
