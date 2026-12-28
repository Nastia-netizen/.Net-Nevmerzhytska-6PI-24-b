using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using System.Threading.Tasks;

namespace Program
{
    public record Student(string Name, string Group);

    public record Grade(string StudentName, string Subject, int Score);

    public record RatingEntry(string Name, string Group, double? Average);

    internal class Program
    {
        static readonly List<Student> _students = new()
        {
            new("Бондаренко Олег", "1ПІ-24б"),
            new("Власенко Марія", "1ПІ-24б"),
            new("Гриценко Іван", "1ПІ-24б"),
            new("Дмитренко Софія", "2ПІ-24б"),
            new("Єременко Андрій", "2ПІ-24б"),
            new("Захарченко Юлія", "2ПІ-24б"),
            new("Іваненко Петро", "3ПІ-24б"),
            new("Коваленко Анна", "3ПІ-24б"),
            new("Лисенко Максим", "3ПІ-24б")
        };

        static List<Grade> _grades = new();

        static readonly JsonSerializerOptions _jsonOptions = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
        };

        static readonly StringComparer _ukrainian =
            StringComparer.Create(new CultureInfo("uk-UA"), ignoreCase: true);

        static async Task Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = OperatingSystem.IsWindows() ? Encoding.Unicode : Encoding.UTF8;

            bool isRunning = true;

            while (isRunning)
            {
                Console.WriteLine("\n ВІДОМІСТЬ УСПІШНОСТІ ");
                Console.WriteLine("0. Вихід");
                Console.WriteLine("1. Завантажити оцінки (одночасно)");
                Console.WriteLine("2. Завантажити оцінки (послідовно)");
                Console.WriteLine("3. Рейтинг студентів");
                Console.WriteLine("4. Середній бал з предметів у групах");
                Console.WriteLine("5. Боржники");
                Console.WriteLine("6. Студенти групи з балом не нижче порогу");
                Console.WriteLine("7. Зберегти рейтинг у JSON");

                int choice = ReadInt("Ваш вибір (0-7): ", 0, 7);

                if (choice >= 3 && _grades.Count == 0)
                {
                    Console.WriteLine("Немає даних. Спочатку завантажте оцінки (пункт 1 або 2).");
                    continue;
                }

                switch (choice)
                {
                    case 0:
                        isRunning = false;
                        Console.WriteLine("Роботу завершено.");
                        break;
                    case 1:
                        await LoadGradesAsync(parallel: true);
                        break;
                    case 2:
                        await LoadGradesAsync(parallel: false);
                        break;
                    case 3:
                        ShowRating();
                        break;
                    case 4:
                        ShowSubjectAverages();
                        break;
                    case 5:
                        ShowDebtors();
                        break;
                    case 6:
                        ShowStudentsAboveThreshold();
                        break;
                    case 7:
                        await SaveRatingAsync();
                        break;
                }
            }
        }

        static async Task<List<Grade>> LoadMathAsync()
        {
            await Task.Delay(2000);

            const string subject = "Вища математика";
            return new List<Grade>
            {
                new("Бондаренко Олег", subject, 78),
                new("Власенко Марія", subject, 95),
                new("Гриценко Іван", subject, 52),
                new("Дмитренко Софія", subject, 88),
                new("Єременко Андрій", subject, 64),
                new("Захарченко Юлія", subject, 91),
                new("Іваненко Петро", subject, 47),
                new("Коваленко Анна", subject, 83)
            };
        }

        static async Task<List<Grade>> LoadProgrammingAsync()
        {
            await Task.Delay(1500);

            const string subject = "Програмування";
            return new List<Grade>
            {
                new("Бондаренко Олег", subject, 86),
                new("Власенко Марія", subject, 98),
                new("Гриценко Іван", subject, 71),
                new("Дмитренко Софія", subject, 92),
                new("Єременко Андрій", subject, 55),
                new("Захарченко Юлія", subject, 89),
                new("Іваненко Петро", subject, 66),
                new("Коваленко Анна", subject, 90)
            };
        }

        static async Task<List<Grade>> LoadEnglishAsync()
        {
            await Task.Delay(1000);

            const string subject = "Англійська мова";
            return new List<Grade>
            {
                new("Бондаренко Олег", subject, 73),
                new("Власенко Марія", subject, 92),
                new("Гриценко Іван", subject, 60),
                new("Дмитренко Софія", subject, 84),
                new("Захарченко Юлія", subject, 90),
                new("Іваненко Петро", subject, 58),
                new("Коваленко Анна", subject, 79)
            };
        }

        static async Task LoadGradesAsync(bool parallel)
        {
            Console.WriteLine("Завантаження...");
            var stopwatch = Stopwatch.StartNew();
            List<Grade>[] parts;

            if (parallel)
            {
                parts = await Task.WhenAll(LoadMathAsync(), LoadProgrammingAsync(), LoadEnglishAsync());
            }
            else
            {
                parts = new[]
                {
                    await LoadMathAsync(),
                    await LoadProgrammingAsync(),
                    await LoadEnglishAsync()
                };
            }

            stopwatch.Stop();
            _grades = parts.SelectMany(p => p).ToList();

            string mode = parallel ? "Одночасне" : "Послідовне";
            Console.WriteLine($"{mode} завантаження: {_grades.Count} оцінок за {stopwatch.ElapsedMilliseconds} мс.");
        }

        static List<RatingEntry> BuildRating()
        {
            return _students
                .GroupJoin(
                    _grades,
                    s => s.Name,
                    g => g.StudentName,
                    (s, grades) => new RatingEntry(
                        s.Name,
                        s.Group,
                        grades.Any() ? Math.Round(grades.Average(g => g.Score), 2) : null))
                .OrderByDescending(r => r.Average)
                .ThenBy(r => r.Name, _ukrainian)
                .ToList();
        }

        static string FormatAverage(double? average) =>
            average.HasValue ? average.Value.ToString("F2") : "немає оцінок";

        static void ShowRating()
        {
            Console.WriteLine("\n--- Рейтинг студентів ---");
            int position = 1;

            foreach (var r in BuildRating())
            {
                Console.WriteLine($"{position++}. {r.Name} ({r.Group}): {FormatAverage(r.Average)}");
            }
        }

        static void ShowSubjectAverages()
        {
            var averages =
                from grade in _grades
                join student in _students on grade.StudentName equals student.Name
                group grade by new { student.Group, grade.Subject } into g
                orderby g.Key.Group, g.Key.Subject
                select new
                {
                    g.Key.Group,
                    g.Key.Subject,
                    Average = g.Average(x => x.Score),
                    Count = g.Count()
                };

            Console.WriteLine("\n--- Середній бал з предметів у групах ---");

            foreach (var a in averages)
            {
                Console.WriteLine($"{a.Group} | {a.Subject}: {a.Average:F2} (оцінок: {a.Count})");
            }
        }

        static void ShowDebtors()
        {
            var debtors = _students
                .GroupJoin(
                    _grades,
                    s => s.Name,
                    g => g.StudentName,
                    (s, grades) => new { s.Name, s.Group, Grades = grades })
                .Where(x => x.Grades.Any(g => g.Score < 60))
                .OrderBy(x => x.Group)
                .ThenBy(x => x.Name, _ukrainian)
                .Select(x => new
                {
                    x.Name,
                    x.Group,
                    Debts = x.Grades.Where(g => g.Score < 60)
                                    .Select(g => $"{g.Subject} ({g.Score})")
                })
                .ToList();

            Console.WriteLine("\n--- Боржники ---");

            if (!debtors.Any())
            {
                Console.WriteLine("Боржників немає.");
                return;
            }

            foreach (var d in debtors)
            {
                Console.WriteLine($"{d.Name} ({d.Group}): {string.Join(", ", d.Debts)}");
            }
        }

        static void ShowStudentsAboveThreshold()
        {
            Console.Write("Введіть назву групи (наприклад, 1ПІ-24б): ");
            string group = Console.ReadLine()?.Trim() ?? "";

            if (!_students.Any(s => _ukrainian.Equals(s.Group, group)))
            {
                Console.WriteLine("Групу не знайдено.");
                return;
            }

            int threshold = ReadInt("Введіть поріг (0-100): ", 0, 100);

            var found = BuildRating()
                .Where(r => _ukrainian.Equals(r.Group, group))
                .Where(r => r.Average.HasValue && r.Average.Value >= threshold)
                .ToList();

            if (!found.Any())
            {
                Console.WriteLine("Студентів із таким середнім балом немає.");
                return;
            }

            foreach (var r in found)
            {
                Console.WriteLine($"{r.Name}: {FormatAverage(r.Average)}");
            }
        }

        static async Task SaveRatingAsync()
        {
            var report = BuildRating()
                .Select((r, index) => new
                {
                    Position = index + 1,
                    r.Name,
                    r.Group,
                    r.Average,
                    Note = r.Average.HasValue ? "" : "немає оцінок"
                })
                .ToList();

            string json = JsonSerializer.Serialize(report, _jsonOptions);

            try
            {
                await File.WriteAllTextAsync("rating.json", json);
                Console.WriteLine($"Рейтинг збережено у файл {Path.GetFullPath("rating.json")}");
            }
            catch (IOException ex)
            {
                Console.WriteLine($"Не вдалося зберегти звіт: {ex.Message}");
            }
        }

        static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine();

                if (input is null)
                {
                    return min;
                }

                if (int.TryParse(input, out int value) && value >= min && value <= max)
                {
                    return value;
                }

                Console.WriteLine($"Помилка: введіть ціле число від {min} до {max}.");
            }
        }
    }
}
