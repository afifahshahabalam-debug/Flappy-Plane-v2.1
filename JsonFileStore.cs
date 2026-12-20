using System.Text.Json;

namespace FlappyPlane.Data;

// Shared JSON settings: camelCase names (userName -> "username"), pretty-printed files.
// The browser receives the same camelCase names, so JS and C# always agree.
public static class JsonOptions
{
    public static readonly JsonSerializerOptions Default = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };
}

// WHAT IT DOES: Reads and writes one JSON file that holds a list of T.
//   - Creates the folder and the file ("[]") automatically if they are missing.
//   - Uses a lock, because SignalR and REST requests run on many threads at once.
//   - Writes to a temp file first and then replaces the real file, so a crash in
//     the middle of saving cannot leave a half-written players.json.
// WHERE IT IS USED: PlayerRepository, ScoreRepository and MatchRepository.
public class JsonFileStore<T>
{
    private readonly string _path;
    private readonly object _lock = new();

    public JsonFileStore(string folder, string fileName)
    {
        Directory.CreateDirectory(folder);
        _path = Path.Combine(folder, fileName);

        lock (_lock)
        {
            if (!File.Exists(_path))
            {
                File.WriteAllText(_path, "[]");
            }
        }
    }

    public List<T> ReadAll()
    {
        lock (_lock)
        {
            try
            {
                string json = File.ReadAllText(_path);
                if (string.IsNullOrWhiteSpace(json)) return new List<T>();

                return JsonSerializer.Deserialize<List<T>>(json, JsonOptions.Default) ?? new List<T>();
            }
            catch (JsonException)
            {
                // The file is damaged (maybe edited by hand). Keep a copy so nothing
                // is lost, then start with an empty list instead of crashing the server.
                File.Copy(_path, _path + ".corrupt", true);
                return new List<T>();
            }
        }
    }

    public void WriteAll(List<T> items)
    {
        lock (_lock)
        {
            string tempPath = _path + ".tmp";
            string json = JsonSerializer.Serialize(items, JsonOptions.Default);

            File.WriteAllText(tempPath, json);
            File.Move(tempPath, _path, true);   // true = replace the old file
        }
    }
}
