using System;
using System.IO;
using UnityEngine;

namespace Nile
{
    [Serializable]
    public sealed class BuildingSave
    {
        public BuildingType type;
        public int level;
        public long completeAtUnix;
        public int targetLevel;
    }

    [Serializable]
    public sealed class TroopSave
    {
        public TroopType type;
        public int tier;
        public long count;
        public long wounded;
        public long trainingCount;
        public long completeAtUnix;
    }

    [Serializable]
    public sealed class HeroSave
    {
        public string id;
        public int level = 1;
        public int stars = 1;
        public int shards;
        public bool recruited;
        public bool assignedToWall;
        public bool assignedToArmy;
    }

    [Serializable]
    public sealed class ResearchSave
    {
        public string id;
        public int level;
    }

    [Serializable]
    public sealed class QueueSave
    {
        public string itemId;
        public long completeAtUnix;
    }

    [Serializable]
    public sealed class GameSaveData
    {
        public int version = 1;
        public string cityName = "Waset";
        public int language = (int)Language.Arabic;
        public long lastSavedUnix;
        public ResourceAmount[] resources = new ResourceAmount[0];
        public BuildingSave[] buildings = new BuildingSave[0];
        public TroopSave[] troops = new TroopSave[0];
        public HeroSave[] heroes = new HeroSave[0];
        public ResearchSave[] research = new ResearchSave[0];
        public QueueSave constructionQueue;
        public QueueSave researchQueue;
        public bool[] claimedQuests = new bool[0];
        public int raidNumber;
        public long cityPower;
    }

    /// <summary>Versioned JSON persistence using Application.persistentDataPath, with PlayerPrefs backup.</summary>
    public static class SaveSystem
    {
        private const string FileName = "guardians_of_the_nile_save.json";
        private const string BackupKey = "Nile.Save.Backup.v1";
        private const string VersionKey = "Nile.Save.Version";

        public static string SavePath { get { return Path.Combine(Application.persistentDataPath, FileName); } }

        public static void Save(GameSaveData data)
        {
            if (data == null) throw new ArgumentNullException("data");
            data.version = 1;
            data.lastSavedUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            string json = JsonUtility.ToJson(data, true);
            string directory = Path.GetDirectoryName(SavePath);
            if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);
            string temp = SavePath + ".tmp";
            File.WriteAllText(temp, json);
            if (File.Exists(SavePath))
            {
                string backup = SavePath + ".bak";
                try { File.Replace(temp, SavePath, backup); }
                catch { File.Copy(temp, SavePath, true); File.Delete(temp); }
            }
            else File.Move(temp, SavePath);
            PlayerPrefs.SetString(BackupKey, json);
            PlayerPrefs.SetInt(VersionKey, data.version);
            PlayerPrefs.Save();
        }

        public static GameSaveData Load()
        {
            string json = null;
            try { if (File.Exists(SavePath)) json = File.ReadAllText(SavePath); }
            catch (Exception ex) { Debug.LogWarning("Save file read failed: " + ex.Message); }

            GameSaveData data = Parse(json);
            if (data == null)
            {
                data = Parse(PlayerPrefs.GetString(BackupKey, string.Empty));
                if (data != null) Debug.LogWarning("Loaded the PlayerPrefs backup after the primary save failed.");
            }
            if (data != null) return Migrate(data);
            return CreateNew();
        }

        public static bool HasSave()
        {
            return File.Exists(SavePath) || PlayerPrefs.HasKey(BackupKey);
        }

        public static void Delete()
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
            if (File.Exists(SavePath + ".bak")) File.Delete(SavePath + ".bak");
            PlayerPrefs.DeleteKey(BackupKey);
            PlayerPrefs.DeleteKey(VersionKey);
            PlayerPrefs.Save();
        }

        public static GameSaveData CreateNew()
        {
            var data = new GameSaveData();
            data.cityName = "Waset";
            data.language = (int)Language.Arabic;
            data.resources = new[]
            {
                new ResourceAmount(ResourceType.Grain, 50000),
                new ResourceAmount(ResourceType.PalmWood, 35000),
                new ResourceAmount(ResourceType.Bronze, 0),
                new ResourceAmount(ResourceType.Lapis, 100)
            };
            data.buildings = new BuildingSave[0];
            data.troops = new TroopSave[0];
            data.heroes = new HeroSave[0];
            data.research = new ResearchSave[0];
            data.claimedQuests = new bool[GameDefinitions.Quests.Count];
            return data;
        }

        private static GameSaveData Parse(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<GameSaveData>(json); }
            catch (Exception ex) { Debug.LogWarning("Could not parse save data: " + ex.Message); return null; }
        }

        private static GameSaveData Migrate(GameSaveData data)
        {
            if (data.version < 1) data.version = 1;
            if (data.cityName == null) data.cityName = "Waset";
            if (data.resources == null) data.resources = new ResourceAmount[0];
            if (data.buildings == null) data.buildings = new BuildingSave[0];
            if (data.troops == null) data.troops = new TroopSave[0];
            if (data.heroes == null) data.heroes = new HeroSave[0];
            if (data.research == null) data.research = new ResearchSave[0];
            if (data.claimedQuests == null) data.claimedQuests = new bool[GameDefinitions.Quests.Count];
            return data;
        }
    }
}
