using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

namespace BlueprintMod
{
    /// <summary>One building, placed relative to the blueprint's bottom left corner.</summary>
    public class BlueprintBuilding
    {
        public string Id;
        public int X, Y;
        public int Orientation;
        public List<string> Materials = new List<string>();
        public string Skin;
        public int? Connections; // pipes, wires and rails: which sides are joined
    }

    public class Blueprint
    {
        public string Name;
        public int Width, Height;
        public List<BlueprintBuilding> Buildings = new List<BlueprintBuilding>();

        [JsonIgnore] public string FilePath;
    }

    /// <summary>Blueprint files, one JSON each, next to the game's saves.</summary>
    public static class BlueprintStore
    {
        public static string Folder => Path.Combine(Util.RootFolder(), "Blueprints");
        public static string DeletedFolder => Path.Combine(Folder, "_deleted");
        public static string PathFor(string name) => Path.Combine(Folder, SafeFileName(name) + ".json");

        private static string SafeFileName(string name)
        {
            var invalid = Path.GetInvalidFileNameChars();
            string safe = new string((name ?? "").Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim(' ', '.');
            return safe.Length == 0 ? "Blueprint" : safe;
        }

        /// <summary>The name, or "name (2)" and so on if a file has it already. <paramref name="except"/> doesn't count.</summary>
        private static string FreeName(string name, string except)
        {
            string candidate = name;
            for (int i = 2; File.Exists(PathFor(candidate)) && !string.Equals(PathFor(candidate), except, StringComparison.OrdinalIgnoreCase); i++)
                candidate = $"{name} ({i})";
            return candidate;
        }

        public static string Save(Blueprint bp)
        {
            Directory.CreateDirectory(Folder);
            bp.Name = FreeName(bp.Name, null);
            return Write(bp);
        }

        private static string Write(Blueprint bp)
        {
            string path = PathFor(bp.Name);
            File.WriteAllText(path, JsonConvert.SerializeObject(bp, Formatting.Indented));
            bp.FilePath = path;
            return path;
        }

        public static List<Blueprint> LoadAll()
        {
            var all = new List<Blueprint>();
            if (!Directory.Exists(Folder))
                return all;
            foreach (string file in Directory.GetFiles(Folder, "*.json"))
            {
                try
                {
                    var bp = JsonConvert.DeserializeObject<Blueprint>(File.ReadAllText(file));
                    if (bp?.Buildings == null || bp.Buildings.Count == 0)
                    {
                        Debug.LogWarning("[BlueprintMod] No buildings found in " + file);
                        continue;
                    }
                    bp.Name = Path.GetFileNameWithoutExtension(file);
                    bp.FilePath = file;
                    all.Add(bp);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[BlueprintMod] Could not read {file}: {e.Message}");
                }
            }
            return all.OrderBy(b => b.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        public static void Rename(Blueprint bp, string name)
        {
            string old = bp.FilePath;
            bp.Name = FreeName(name, old);
            string path = Write(bp);
            if (!string.Equals(old, path, StringComparison.OrdinalIgnoreCase))
                File.Delete(old);
        }

        /// <summary>Moves the file aside, so it can be put back by hand.</summary>
        public static void Delete(Blueprint bp)
        {
            Directory.CreateDirectory(DeletedFolder);
            string name = Path.GetFileNameWithoutExtension(bp.FilePath) + System.DateTime.Now.ToString(" yyyy-MM-dd HHmmss");
            File.Move(bp.FilePath, Path.Combine(DeletedFolder, name + ".json"));
        }
    }
}
