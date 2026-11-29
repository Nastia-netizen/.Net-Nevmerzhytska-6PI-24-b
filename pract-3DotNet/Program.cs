using System;
using System.Collections.Generic;
using System.Text;

namespace PracticalWork3_Variant2
{
    public interface IPlayable
    {
        string Title { get; }
        int DurationSeconds { get; }
    }

    public class Song : IPlayable
    {
        public string Title { get; }
        public string Artist { get; }
        public int DurationSeconds { get; }

        public Song(string title, string artist, int durationSeconds)
        {
            Title = title;
            Artist = artist;
            DurationSeconds = durationSeconds;
        }

        public string FormatDuration()
        {
            int minutes = DurationSeconds / 60;
            int seconds = DurationSeconds % 60;
            return $"{minutes}:{seconds:D2}";
        }

        public override string ToString() => $"{Artist} — «{Title}» ({FormatDuration()})";
    }

    public class TrackStartedEventArgs<T> : EventArgs
    {
        public T Track { get; }
        public int Position { get; }

        public TrackStartedEventArgs(T track, int position)
        {
            Track = track;
            Position = position;
        }
    }

    public class Playlist<T> where T : class, IPlayable
    {
        private readonly List<T> _tracks = new();
        private Func<int, int, int>? _nextTrackRule;
        private int _currentIndex = -1;

        public event EventHandler<TrackStartedEventArgs<T>>? TrackStarted;

        public int Count => _tracks.Count;
        public int CurrentIndex => _currentIndex;
        public T? CurrentTrack => (_currentIndex >= 0 && _currentIndex < _tracks.Count) ? _tracks[_currentIndex] : null;

        public void Add(T track)
        {
            ArgumentNullException.ThrowIfNull(track);
            _tracks.Add(track);
        }

        public void SetNextTrackRule(Func<int, int, int>? rule)
        {
            _nextTrackRule = rule;
        }

        public T? Next()
        {
            if (_tracks.Count == 0)
            {
                return null;
            }

            if (_currentIndex == -1)
            {
                _currentIndex = 0;
            }
            else
            {
                int nextIndex = _nextTrackRule?.Invoke(_currentIndex, _tracks.Count)
                                ?? (_currentIndex + 1) % _tracks.Count;

                if (nextIndex < 0 || nextIndex >= _tracks.Count)
                {
                    nextIndex = 0;
                }

                _currentIndex = nextIndex;
            }

            T startedTrack = _tracks[_currentIndex];
            OnTrackStarted(new TrackStartedEventArgs<T>(startedTrack, _currentIndex));
            return startedTrack;
        }

        public int GetTotalDuration()
        {
            int total = 0;
            foreach (T track in _tracks)
            {
                total += track.DurationSeconds;
            }
            return total;
        }

        public void ForEach(Action<T> action)
        {
            ArgumentNullException.ThrowIfNull(action);
            foreach (T track in _tracks)
            {
                action(track);
            }
        }

        protected virtual void OnTrackStarted(TrackStartedEventArgs<T> e)
        {
            TrackStarted?.Invoke(this, e);
        }
    }

    internal class Program
    {
        static void Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;

            var playlist = new Playlist<Song>();
            playlist.Add(new Song("Обійми", "Океан Ельзи", 224));
            playlist.Add(new Song("Стефанія", "Kalush Orchestra", 179));
            playlist.Add(new Song("Шум", "Go_A", 172));
            playlist.Add(new Song("Ти втретє цього літа зацвітеш", "Плач Єремії", 214));

            var listeningHistory = new List<string>();
            var playCounts = new Dictionary<string, int>();
            string currentModeName = "По порядку (за замовчуванням)";

            playlist.TrackStarted += OnTrackStartedConsoleLog;

            playlist.TrackStarted += (sender, e) =>
            {
                string record = $"[{DateTime.Now:HH:mm:ss}] #{e.Position + 1} {e.Track}";
                listeningHistory.Add(record);
            };

            playlist.TrackStarted += (sender, e) =>
            {
                string key = $"{e.Track.Artist} — {e.Track.Title}";
                playCounts[key] = playCounts.GetValueOrDefault(key, 0) + 1;
            };

            bool isRunning = true;
            while (isRunning)
            {
                Console.WriteLine("\n================ МУЗИЧНИЙ ПЛЕЄР ================");
                Console.WriteLine($"Режим: {currentModeName} | Треків у списку: {playlist.Count}");
                Console.WriteLine("1. Вихід");
                Console.WriteLine("2. Додати трек");
                Console.WriteLine("3. Показати плейлист");
                Console.WriteLine("4. Наступний трек");
                Console.WriteLine("5. Обрати режим відтворення");
                Console.WriteLine("6. Показати історію прослуховування");

                int choice = ReadInt("Оберіть пункт меню (1-6): ", 1, 6);

                switch (choice)
                {
                    case 1:
                        isRunning = false;
                        Console.WriteLine("Роботу плеєра завершено.");
                        break;

                    case 2:
                        HandleAddTrack(playlist);
                        break;

                    case 3:
                        HandleShowPlaylist(playlist);
                        break;

                    case 4:
                        HandleNextTrack(playlist);
                        break;

                    case 5:
                        currentModeName = HandleChooseMode(playlist);
                        break;

                    case 6:
                        HandleShowHistory(listeningHistory, playCounts);
                        break;
                }
            }
        }

        static void OnTrackStartedConsoleLog(object? sender, TrackStartedEventArgs<Song> e)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"▶ Зараз грає [#{e.Position + 1}]: {e.Track}");
            Console.ResetColor();
        }

        static void HandleAddTrack(Playlist<Song> playlist)
        {
            string title = ReadNonEmpty("Введіть назву треку: ");
            string artist = ReadNonEmpty("Введіть виконавця: ");
            int duration = ReadInt("Введіть тривалість у секундах (1-3600): ", 1, 3600);

            var song = new Song(title, artist, duration);
            playlist.Add(song);
            Console.WriteLine($"Трек додано: {song}");
        }

        static void HandleShowPlaylist(Playlist<Song> playlist)
        {
            if (playlist.Count == 0)
            {
                Console.WriteLine("Плейлист порожній.");
                return;
            }

            Console.WriteLine("\n--- Список треків ---");
            int index = 0;

            playlist.ForEach(song =>
            {
                string marker = (index == playlist.CurrentIndex) ? "▶ " : "  ";
                Console.WriteLine($"{marker}{index + 1}. {song}");
                index++;
            });

            int totalSec = playlist.GetTotalDuration();
            Console.WriteLine($"Загальна тривалість: {totalSec / 60} хв {totalSec % 60:D2} сек ({totalSec} сек)");
        }

        static void HandleNextTrack(Playlist<Song> playlist)
        {
            if (playlist.Count == 0)
            {
                Console.WriteLine("Плейлист порожній. Додайте хоча б один трек.");
                return;
            }

            // Виклик Next() генерує подію TrackStarted, на яку реагують усі підписники
            playlist.Next();
        }

        static string HandleChooseMode(Playlist<Song> playlist)
        {
            Console.WriteLine("\n--- Вибір режиму відтворення ---");
            Console.WriteLine("1. По порядку (за замовчуванням)");
            Console.WriteLine("2. Повтор поточного треку");
            Console.WriteLine("3. Випадковий трек");
            Console.WriteLine("4. У зворотному порядку");

            int modeChoice = ReadInt("Ваш вибір (1-4): ", 1, 4);

            switch (modeChoice)
            {
                case 2:
                    playlist.SetNextTrackRule((current, count) => current);
                    Console.WriteLine("Встановлено режим: Повтор треку.");
                    return "Повтор треку";

                case 3:
                    playlist.SetNextTrackRule((current, count) => Random.Shared.Next(count));
                    Console.WriteLine("Встановлено режим: Випадковий.");
                    return "Випадковий";

                case 4:
                    playlist.SetNextTrackRule((current, count) => (current - 1 + count) % count);
                    Console.WriteLine("Встановлено режим: У зворотному порядку.");
                    return "У зворотному порядку";

                default:
                    playlist.SetNextTrackRule(null);
                    Console.WriteLine("Встановлено режим: По порядку (за замовчуванням).");
                    return "По порядку (за замовчуванням)";
            }
        }

        static void HandleShowHistory(List<string> history, Dictionary<string, int> playCounts)
        {
            Console.WriteLine("\n--- Історія прослуховування ---");
            if (history.Count == 0)
            {
                Console.WriteLine("Історія ще порожня. Увімкніть відтворення (пункт 4).");
                return;
            }

            foreach (string entry in history)
            {
                Console.WriteLine(entry);
            }

            Console.WriteLine("\n--- Статистика прослуховувань ---");
            foreach (var pair in playCounts)
            {
                Console.WriteLine($"{pair.Key}: {pair.Value} раз(ів)");
            }
        }

        static string ReadNonEmpty(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine();
                if (!string.IsNullOrWhiteSpace(input))
                {
                    return input.Trim();
                }
                Console.WriteLine("Помилка: рядок не може бути порожнім.");
            }
        }

        static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine();
                if (int.TryParse(input, out int value) && value >= min && value <= max)
                {
                    return value;
                }
                Console.WriteLine($"Помилка: введіть ціле число від {min} до {max}.");
            }
        }
    }
}