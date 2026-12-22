using Newtonsoft.Json;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEngine;
using Debug = UnityEngine.Debug;

public static class JsonUtilities
{
    private const int NUM_BACKUPS = 15;

    /// <summary>
    /// Folder the save files are stored in. Outside of Assets so Unity doesn't reimport them after every save and they don't end up in builds.
    /// <br/>In the editor this is the "Saves" folder next to the Assets folder, in builds the persistent data path of the application.
    /// </summary>
    public static string SaveFolder => Application.isEditor
        ? Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Saves")
        : Path.Combine(Application.persistentDataPath, "Saves");

    private static string GetPath(string fileName) => Path.Combine(SaveFolder, fileName + ".json");

    /// <summary>
    /// Serializes the data to the given save file and rotates a backup copy of it (overwriting the oldest of the backups).
    /// </summary>
    public static void SaveData<T>(T data, string fileName)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();
        Directory.CreateDirectory(SaveFolder);

        string json = JsonConvert.SerializeObject(data, Formatting.None);
        long serializeMs = stopwatch.ElapsedMilliseconds;

        string path = GetPath(fileName);
        File.WriteAllText(path, json);
        File.Copy(path, GetOldestBackupPath(fileName), overwrite: true);

        Debug.Log($"Saved {fileName} ({json.Length / (1024f * 1024f):0.0} MB) in {stopwatch.ElapsedMilliseconds} ms (serialize: {serializeMs} ms, write + backup: {stopwatch.ElapsedMilliseconds - serializeMs} ms).");
    }

    public static T LoadData<T>(string fileName)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();

        string path = GetPath(fileName);
        if (!File.Exists(path)) throw new System.Exception("Didn't find the save file " + path);

        string json = File.ReadAllText(path);
        long readMs = stopwatch.ElapsedMilliseconds;
        T data = JsonConvert.DeserializeObject<T>(json);
        if (data == null) throw new System.Exception("Couldn't read the save file " + path);

        Debug.Log($"Loaded {fileName} ({json.Length / (1024f * 1024f):0.0} MB) in {stopwatch.ElapsedMilliseconds} ms (read: {readMs} ms, deserialize: {stopwatch.ElapsedMilliseconds - readMs} ms).");
        return data;
    }

    /// <summary>
    /// Returns the path of the backup slot that should be overwritten next: an unused slot if there is one, otherwise the one that was written longest ago.
    /// </summary>
    private static string GetOldestBackupPath(string fileName)
    {
        return Enumerable.Range(0, NUM_BACKUPS)
            .Select(i => GetPath(fileName + "_backup_" + i))
            .OrderBy(p => File.Exists(p) ? File.GetLastWriteTimeUtc(p) : System.DateTime.MinValue)
            .First();
    }
}
