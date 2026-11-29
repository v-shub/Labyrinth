using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class MapStorage
{
    public const int MaxMaps = 10;
    public const string DefaultMapName = "_default_map.json";

    public static string MapsDirectory
    {
        get
        {
            string dir = Path.Combine(Application.persistentDataPath, "Maps");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    /// <summary>Инициализация: копирование встроенной карты при первом запуске.</summary>
    public static void EnsureDefaultMap(TextAsset defaultMapAsset)
    {
        string path = Path.Combine(MapsDirectory, DefaultMapName);
        if (File.Exists(path)) return;

        if (defaultMapAsset != null)
        {
            File.WriteAllText(path, defaultMapAsset.text);
            Debug.Log($"Встроенная карта по умолчанию инициализирована: {path}");
        }
        else
        {
            Debug.LogWarning("EnsureDefaultMap: TextAsset не назначен, встроенная карта не создана.");
        }
    }

    /// <summary>Получить все пути к картам (встроенная карта первой).</summary>
    public static List<string> GetAllMapPaths()
    {
        var result = new List<string>();
        string defaultPath = Path.Combine(MapsDirectory, DefaultMapName);
        if (File.Exists(defaultPath)) result.Add(defaultPath);

        foreach (var f in Directory.GetFiles(MapsDirectory, "*.json"))
        {
            if (Path.GetFileName(f) == DefaultMapName) continue;
            result.Add(f);
        }
        return result;
    }

    public static bool CanAddMap()
        => GetAllMapPaths().Count < MaxMaps;

    /// <summary>Сохранить карту из байтов (импорт файла).</summary>
    public static string SaveImportedMap(string originalName, byte[] data)
    {
        string safeName = SanitizeFileName(originalName);
        if (string.IsNullOrEmpty(safeName)) safeName = "imported";
        if (!safeName.EndsWith(".json")) safeName += ".json";

        string path = Path.Combine(MapsDirectory, safeName);
        int counter = 1;
        while (File.Exists(path))
        {
            string baseName = Path.GetFileNameWithoutExtension(safeName);
            path = Path.Combine(MapsDirectory, $"{baseName}_{counter}.json");
            counter++;
        }
        File.WriteAllBytes(path, data);
        return path;
    }

    /// <summary>Сохранить карту из строки JSON (например, из редактора карт).</summary>
    public static string SaveMapJson(string baseName, string json)
    {
        if (string.IsNullOrEmpty(baseName)) baseName = "map";
        return SaveImportedMap(baseName + ".json",
            System.Text.Encoding.UTF8.GetBytes(json));
    }

    /// <summary>Перезаписать существующий файл карты.</summary>
    public static void OverwriteMap(string path, string json)
    {
        File.WriteAllText(path, json, System.Text.Encoding.UTF8);
    }

    /// <summary>Удалить карту (встроенная карта не может быть удалена).</summary>
    public static bool DeleteMap(string path)
    {
        if (Path.GetFileName(path) == DefaultMapName) return false;
        if (File.Exists(path)) { File.Delete(path); return true; }
        return false;
    }

    public static bool IsDefaultMap(string path)
        => Path.GetFileName(path) == DefaultMapName;

    private static string SanitizeFileName(string name)
    {
        if (string.IsNullOrEmpty(name)) return string.Empty;
        foreach (char c in Path.GetInvalidFileNameChars())
            name = name.Replace(c, '_');
        return name.Trim();
    }
}