using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Data.Sqlite;


// 1. КЛАССЫ-МОДЕЛИ (ВАРИАНТ 7)


public class Album
{
    public int Id { get; set; }
    public string Name { get; set; }

    public Album(int id, string name)
    {
        Id = id;
        Name = name;
    }
    public Album() : this(0, "") { }
    public override string ToString() => $"[{Id}] {Name}";
}

public class Song
{
    public int Id { get; set; }
    public int AlbumId { get; set; }
    public string Name { get; set; }

    private int _durationSec;
    public int DurationSec
    {
        get => _durationSec;
        set
        {
            if (value < 0)
                throw new ArgumentException("Длительность трека не может быть отрицательной");
            _durationSec = value;
        }
    }

    public Song(int id, int albumId, string name, int durationSec)
    {
        Id = id;
        AlbumId = albumId;
        Name = name;
        DurationSec = durationSec;
    }
    public Song() : this(0, 0, "", 0) { }
    public override string ToString() => $"[{Id}] {Name}, альбом #{AlbumId}, длительность: {DurationSec} сек.";
}

// ==========================================
// 2. СЕРВИСНЫЙ КЛАСС БАЗЫ ДАННЫХ
// ==========================================

public class DatabaseManager
{
    private readonly string _connectionString;

    public DatabaseManager(string dbPath)
    {
        _connectionString = $"Data Source={dbPath}";
    }

    public void InitializeDatabase(string albumCsvPath, string songCsvPath)
    {
        CreateTables();

        if (GetAllAlbums().Count == 0 && File.Exists(albumCsvPath))
        {
            ImportAlbumsFromCsv(albumCsvPath);
            Console.WriteLine($"[OK] Загружены альбомы из {albumCsvPath}");
        }

        if (GetAllSongs().Count == 0 && File.Exists(songCsvPath))
        {
            ImportSongsFromCsv(songCsvPath);
            Console.WriteLine($"[OK] Загружены песни из {songCsvPath}");
        }
    }

    private void CreateTables()
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = @"
        CREATE TABLE IF NOT EXISTS album (
            album_id INTEGER PRIMARY KEY AUTOINCREMENT,
            album_name TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS song (
            song_id INTEGER PRIMARY KEY AUTOINCREMENT,
            album_id INTEGER NOT NULL,
            song_name TEXT NOT NULL,
            duration_sec INTEGER NOT NULL,
            FOREIGN KEY (album_id) REFERENCES album(album_id)
        );";
        cmd.ExecuteNonQuery();
    }

    private void ImportAlbumsFromCsv(string path)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        string[] lines = File.ReadAllLines(path);
        for (int i = 1; i < lines.Length; i++)
        {
            string[] parts = lines[i].Split(';');
            if (parts.Length < 2) continue;

            var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO album (album_id, album_name) VALUES (@id, @name)";
            cmd.Parameters.AddWithValue("@id", int.Parse(parts[0]));
            cmd.Parameters.AddWithValue("@name", parts[1].Trim());
            cmd.ExecuteNonQuery();
        }
    }

    private void ImportSongsFromCsv(string path)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        string[] lines = File.ReadAllLines(path);
        for (int i = 1; i < lines.Length; i++)
        {
            string[] parts = lines[i].Split(';');
            if (parts.Length < 4) continue;

            var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO song (song_id, album_id, song_name, duration_sec) VALUES (@id, @albumId, @name, @duration)";
            cmd.Parameters.AddWithValue("@id", int.Parse(parts[0]));
            cmd.Parameters.AddWithValue("@albumId", int.Parse(parts[1]));
            cmd.Parameters.AddWithValue("@name", parts[2].Trim());
            cmd.Parameters.AddWithValue("@duration", int.Parse(parts[3]));
            cmd.ExecuteNonQuery();
        }
    }

    public List<Album> GetAllAlbums()
    {
        var result = new List<Album>();
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT album_id, album_name FROM album ORDER BY album_id";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new Album(reader.GetInt32(0), reader.GetString(1)));
        }
        return result;
    }

    public List<Song> GetAllSongs()
    {
        var result = new List<Song>();
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT song_id, album_id, song_name, duration_sec FROM song ORDER BY song_id";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new Song(reader.GetInt32(0), reader.GetInt32(1), reader.GetString(2), reader.GetInt32(3)));
        }
        return result;
    }

    public Song GetSongById(int id)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT song_id, album_id, song_name, duration_sec FROM song WHERE song_id = @id";
        cmd.Parameters.AddWithValue("@id", id);
        using var reader = cmd.ExecuteReader();
        if (reader.Read())
        {
            return new Song(reader.GetInt32(0), reader.GetInt32(1), reader.GetString(2), reader.GetInt32(3));
        }
        return null;
    }

    public List<Song> GetSongsByAlbum(int albumId)
    {
        var result = new List<Song>();
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT song_id, album_id, song_name, duration_sec FROM song WHERE album_id = @albumId ORDER BY song_id";
        cmd.Parameters.AddWithValue("@albumId", albumId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new Song(reader.GetInt32(0), reader.GetInt32(1), reader.GetString(2), reader.GetInt32(3)));
        }
        return result;
    }

    public void AddSong(Song song)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO song (album_id, song_name, duration_sec) VALUES (@albumId, @name, @duration)";
        cmd.Parameters.AddWithValue("@albumId", song.AlbumId);
        cmd.Parameters.AddWithValue("@name", song.Name);
        cmd.Parameters.AddWithValue("@duration", song.DurationSec);
        cmd.ExecuteNonQuery();
    }

    public void UpdateSong(Song song)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE song SET album_id = @albumId, song_name = @name, duration_sec = @duration WHERE song_id = @id";
        cmd.Parameters.AddWithValue("@id", song.Id);
        cmd.Parameters.AddWithValue("@albumId", song.AlbumId);
        cmd.Parameters.AddWithValue("@name", song.Name);
        cmd.Parameters.AddWithValue("@duration", song.DurationSec);
        cmd.ExecuteNonQuery();
    }

    public void DeleteSong(int id)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM song WHERE song_id = @id";
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
    }

    public (string[] columns, List<string[]> rows) ExecuteQuery(string sql)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        using var reader = cmd.ExecuteReader();

        string[] columns = new string[reader.FieldCount];
        for (int i = 0; i < reader.FieldCount; i++)
            columns[i] = reader.GetName(i);

        var rows = new List<string[]>();
        while (reader.Read())
        {
            string[] row = new string[reader.FieldCount];
            for (int i = 0; i < reader.FieldCount; i++)
                row[i] = reader.GetValue(i)?.ToString() ?? "";
            rows.Add(row);
        }
        return (columns, rows);
    }
}

// ==========================================
// 3. ПОСТРОИТЕЛЬ ОТЧЕТОВ (FLUENT INTERFACE)
// ==========================================

public class ReportBuilder
{
    private readonly DatabaseManager _db;
    private string _sql = "";
    private string _title = "";
    private string[] _headers = Array.Empty<string>();
    private int[] _widths = Array.Empty<int>();

    public ReportBuilder(DatabaseManager db)
    {
        _db = db;
    }

    public ReportBuilder Query(string sql)
    {
        _sql = sql;
        return this;
    }

    public ReportBuilder Title(string title)
    {
        _title = title;
        return this;
    }

    public ReportBuilder Header(params string[] columns)
    {
        _headers = columns;
        return this;
    }

    public ReportBuilder ColumnWidths(params int[] widths)
    {
        _widths = widths;
        return this;
    }

    public string Build()
    {
        var (columns, rows) = _db.ExecuteQuery(_sql);
        var sb = new StringBuilder();

        if (_title.Length > 0)
        {
            sb.AppendLine();
            sb.AppendLine($"=== {_title} ===");
        }

        string[] displayHeaders = _headers.Length > 0 ? _headers : columns;
        int colCount = displayHeaders.Length;
        int[] widths = _widths.Length >= colCount ? _widths : new int[colCount];

        if (_widths.Length < colCount)
        {
            for (int i = 0; i < colCount; i++) widths[i] = 20;
        }

        for (int i = 0; i < colCount; i++)
            sb.Append(displayHeaders[i].PadRight(widths[i]));
        sb.AppendLine();

        int totalWidth = 0;
        for (int i = 0; i < colCount; i++) totalWidth += widths[i];
        sb.AppendLine(new string('-', totalWidth));

        foreach (var row in rows)
        {
            for (int c = 0; c < row.Length && c < colCount; c++)
                sb.Append(row[c].PadRight(widths[c]));
            sb.AppendLine();
        }

        return sb.ToString();
    }

    public void Print()
    {
        Console.Write(Build());
    }
}

// ==========================================
// 4. ГЛАВНАЯ ПРОГРАММА И КОНСОЛЬНОЕ МЕНЮ
// ==========================================

class Program
{
    static void Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        string dbPath = "music.db";
        string albumCsv = "album.csv";
        string songCsv = "song.csv";

        PrepareTestCsvFiles(albumCsv, songCsv);

        var db = new DatabaseManager(dbPath);
        db.InitializeDatabase(albumCsv, songCsv);

        string choice;
        do
        {
            Console.WriteLine("\n=== УПРАВЛЕНИЕ МУЗЫКАЛЬНОЙ БАЗОЙ ДАННЫХ ===");
            Console.WriteLine("1. Показать все музыкальные альбомы");
            Console.WriteLine("2. Показать все песни");
            Console.WriteLine("3. Добавить песню");
            Console.WriteLine("4. Редактировать песню");
            Console.WriteLine("5. Удалить песню");
            Console.WriteLine("6. Отчёты");
            Console.WriteLine("7. Фильтр песен по альбому [Группа Г]");
            Console.WriteLine("0. Выход");
            Console.Write("Ваш выбор: ");
            choice = Console.ReadLine()?.Trim() ?? "";

            switch (choice)
            {
                case "1": ShowAlbums(db); break;
                case "2": ShowSongs(db); break;
                case "3": AddSong(db); break;
                case "4": EditSong(db); break;
                case "5": DeleteSong(db); break;
                case "6": ReportsMenu(db); break;
                case "7": FilterByAlbum(db); break;
                case "0": Console.WriteLine("До свидания!"); break;
                default: Console.WriteLine("Неверный пункт меню."); break;
            }
        } while (choice != "0");
    }

    static void ShowAlbums(DatabaseManager db)
    {
        Console.WriteLine("\n--- Все музыкальные альбомы ---");
        var albums = db.GetAllAlbums();
        foreach (var album in albums) Console.WriteLine(" " + album);
        Console.WriteLine($"Итого: {albums.Count}");
    }

    static void ShowSongs(DatabaseManager db)
    {
        Console.WriteLine("\n--- Все песни ---");
        var songs = db.GetAllSongs();
        foreach (var song in songs) Console.WriteLine(" " + song);
        Console.WriteLine($"Итого: {songs.Count}");
    }

    static void AddSong(DatabaseManager db)
    {
        Console.WriteLine("\n--- Добавление песни ---");
        var albums = db.GetAllAlbums();
        Console.WriteLine("Доступные альбомы:");
        foreach (var al in albums) Console.WriteLine(" " + al);

        Console.Write("ID альбома: ");
        if (!int.TryParse(Console.ReadLine(), out int albumId)) return;

        Console.Write("Название песни: ");
        string name = Console.ReadLine()?.Trim() ?? "";
        if (name.Length == 0) return;

        Console.Write("Длительность (сек): ");
        if (!int.TryParse(Console.ReadLine(), out int duration)) return;

        try
        {
            var song = new Song(0, albumId, name, duration);
            db.AddSong(song);
            Console.WriteLine("[OK] Песня успешно добавлена.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка: {ex.Message}");
        }
    }

    static void EditSong(DatabaseManager db)
    {
        Console.WriteLine("\n--- Редактирование песни ---");
        Console.Write("Введите ID песни: ");
        if (!int.TryParse(Console.ReadLine(), out int id)) return;

        var song = db.GetSongById(id);
        if (song == null)
        {
            Console.WriteLine("Песня не найдена.");
            return;
        }

        Console.WriteLine($"Текущие данные: {song}");
        Console.Write($"Новое название [{song.Name}]: ");
        string input = Console.ReadLine()?.Trim() ?? "";
        if (input.Length > 0) song.Name = input;

        Console.Write($"Новый ID альбома [{song.AlbumId}]: ");
        input = Console.ReadLine()?.Trim() ?? "";
        if (input.Length > 0 && int.TryParse(input, out int newAlbumId)) song.AlbumId = newAlbumId;

        Console.Write($"Новая длительность [{song.DurationSec}]: ");
        input = Console.ReadLine()?.Trim() ?? "";
        if (input.Length > 0 && int.TryParse(input, out int newDuration))
        {
            try { song.DurationSec = newDuration; }
            catch (Exception ex) { Console.WriteLine($"Ошибка: {ex.Message}"); return; }
        }

        db.UpdateSong(song);
        Console.WriteLine("[OK] Данные обновлены.");
    }

    static void DeleteSong(DatabaseManager db)
    {
        Console.Write("Введите ID песни для удаления: ");
        if (int.TryParse(Console.ReadLine(), out int id))
        {
            db.DeleteSong(id);
            Console.WriteLine("[OK] Песня удалена.");
        }
    }

    static void FilterByAlbum(DatabaseManager db)
    {
        Console.WriteLine("\n--- Фильтр песен по альбому ---");
        Console.WriteLine("Доступные альбомы:");
        var albums = db.GetAllAlbums();
        foreach (var al in albums) Console.WriteLine(" " + al);

        Console.Write("Введите ID альбома: ");
        if (!int.TryParse(Console.ReadLine(), out int albumId)) return;

        var songs = db.GetSongsByAlbum(albumId);
        if (songs.Count == 0)
        {
            Console.WriteLine("В этом альбоме нет песен.");
            return;
        }

        Console.WriteLine($"\nПесни альбома #{albumId}:");
        foreach (var song in songs) Console.WriteLine(" " + song);
        Console.WriteLine($"Итого: {songs.Count}");
    }

    static void ReportsMenu(DatabaseManager db)
    {
        string choice;
        do
        {
            Console.WriteLine("\n--- Отчёты ---");
            Console.WriteLine("1. Список всех песен с названиями альбомов (JOIN)");
            Console.WriteLine("2. Количество песен в каждом альбоме (GROUP BY)");
            Console.WriteLine("3. Средняя длительность трека по альбомам (GROUP BY + AVG)");
            Console.WriteLine("0. Назад");
            Console.Write("Ваш выбор: ");
            choice = Console.ReadLine()?.Trim() ?? "";

            switch (choice)
            {
                case "1":
                    new ReportBuilder(db)
                        .Query(@"SELECT s.song_name, a.album_name, s.duration_sec 
                                 FROM song s 
                                 JOIN album a ON s.album_id = a.album_id 
                                 ORDER BY s.song_name")
                        .Title("Список всех песен с альбомами")
                        .Header("Название песни", "Альбом", "Длительность (сек.)")
                        .ColumnWidths(25, 25, 20)
                        .Print();
                    break;

                case "2":
                    new ReportBuilder(db)
                        .Query(@"SELECT a.album_name, COUNT(*) AS cnt 
                                 FROM song s 
                                 JOIN album a ON s.album_id = a.album_id 
                                 GROUP BY a.album_name 
                                 ORDER BY cnt DESC")
                        .Title("Количество треков в альбомах")
                        .Header("Альбом", "Количество треков")
                        .ColumnWidths(25, 20)
                        .Print();
                    break;

                case "3":
                    new ReportBuilder(db)
                        .Query(@"SELECT a.album_name, ROUND(AVG(s.duration_sec), 1) AS avg_dur 
                                 FROM song s 
                                 JOIN album a ON s.album_id = a.album_id 
                                 GROUP BY a.album_name 
                                 ORDER BY avg_dur DESC")
                        .Title("Средняя длительность треков по альбомам")
                        .Header("Альбом", "Средняя длительность (сек)")
                        .ColumnWidths(25, 25)
                        .Print();
                    break;
            }
        } while (choice != "0");
    }

    static void PrepareTestCsvFiles(string albumCsv, string songCsv)
    {
        if (!File.Exists(albumCsv))
        {
            string[] albums = {
                "album_id;album_name",
                "1;The Dark Side of the Moon",
                "2;Abbey Road",
                "3;Back in Black",
                "4;Master of Puppets"
            };
            File.WriteAllLines(albumCsv, albums);
        }

        if (!File.Exists(songCsv))
        {
            string[] songs = {
                "song_id;album_id;song_name;duration_sec",
                "1;1;Time;421",
                "2;1;Money;382",
                "3;1;Us and Them;462",
                "4;2;Come Together;260",
                "5;2;Something;183",
                "6;2;Oh! Darling;207",
                "7;3;Hells Bells;312",
                "8;3;Back in Black;255",
                "9;3;You Shook Me All Night Long;210",
                "10;4;Battery;313",
                "11;4;Master of Puppets;515",
                "12;4;Welcome Home (Sanitarium);387"
            };
            File.WriteAllLines(songCsv, songs);
        }
    }
}