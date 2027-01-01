using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using HarmonyLib;
using UnityEngine;
using ZenGarden;

namespace ZenGardenPlus
{
    public class StoredPlantRecord
    {
        public string Id { get; set; }
        public int PlantTypeId { get; set; }
        public int GrowStage { get; set; }
        public int WaterLevel { get; set; }
        public int Love { get; set; }
        public long NextTime { get; set; }
        public int NeedTool { get; set; }
        public int OrigPage { get; set; }
        public int OrigColumn { get; set; }
        public int OrigRow { get; set; }
        public int LilyDyeType { get; set; }
        public int VariantForm { get; set; }

        public StoredPlantRecord()
        {
            Id = Guid.NewGuid().ToString("N").Substring(0, 8);
        }
    }

    public class GardenPlusMetaData
    {
        public Dictionary<string, string> PageNames { get; set; }
        public List<StoredPlantRecord> WarehousePlants { get; set; }
        public Dictionary<string, int> DyedLilies { get; set; }
        public Dictionary<string, int> MagicSnowForms { get; set; }
        public bool ContinuousGlove { get; set; }
        public bool SwapOnDrop { get; set; }
        public bool HasCustomTopBarPos { get; set; }
        public float TopBarX { get; set; }
        public float TopBarY { get; set; }
        public bool HasCustomDrawerPos { get; set; }
        public float DrawerX { get; set; }
        public float DrawerY { get; set; }

        public GardenPlusMetaData()
        {
            PageNames = new Dictionary<string, string>();
            WarehousePlants = new List<StoredPlantRecord>();
            DyedLilies = new Dictionary<string, int>();
            MagicSnowForms = new Dictionary<string, int>();
            ContinuousGlove = true;
            SwapOnDrop = true;
        }
    }

    public class BackupEntryInfo
    {
        public string FilePath;
        public string FileName;
        public DateTime LastWriteTime;
        public int PlantCount;
    }

    public static class GardenMetaStore
    {
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);
        private static readonly JsonSerializerOptions JsonOpts = new JsonSerializerOptions
        {
            WriteIndented = true
        };

        public static GardenPlusMetaData Data = new GardenPlusMetaData();
        private static string _cachedDataDir;
        private static DateTime _lastAutoSnapshotUtc = DateTime.MinValue;
        private static int _lastSavedPlantCount = -1;
        public static string LastSaveStatus = "尚未触发保存";

        public static string GetSaveDirectory()
        {
            try
            {
                string dir = SaveInfo.GetDataPath();
                if (!string.IsNullOrEmpty(dir))
                {
                    _cachedDataDir = dir;
                    return dir;
                }
            }
            catch
            {
            }
            if (!string.IsNullOrEmpty(_cachedDataDir)) return _cachedDataDir;
            return Path.Combine(Application.persistentDataPath, "SaveData");
        }

        public static string GetMetaPath()
        {
            return Path.Combine(GetSaveDirectory(), "GardenPlusMeta.json");
        }

        public static string GetBackupDirectory()
        {
            return Path.Combine(GetSaveDirectory(), "GardenBackups");
        }

        public static string MakeCoordKey(int page, int col, int row)
        {
            return string.Format("{0}:{1}:{2}", page, col, row);
        }

        public static void Load()
        {
            try
            {
                string path = GetMetaPath();
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path, Utf8NoBom);
                    GardenPlusMetaData loaded = JsonSerializer.Deserialize<GardenPlusMetaData>(json);
                    if (loaded != null)
                    {
                        if (loaded.PageNames == null) loaded.PageNames = new Dictionary<string, string>();
                        if (loaded.WarehousePlants == null) loaded.WarehousePlants = new List<StoredPlantRecord>();
                        if (loaded.DyedLilies == null) loaded.DyedLilies = new Dictionary<string, int>();
                        if (loaded.MagicSnowForms == null) loaded.MagicSnowForms = new Dictionary<string, int>();
                        Data = loaded;
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                if (Plugin.LogSource != null)
                    Plugin.LogSource.LogWarning("[ZenGardenPlus] 读取外置配置失败，使用默认值: " + ex.Message);
            }
            Data = new GardenPlusMetaData();
        }

        public static void Save()
        {
            try
            {
                string path = GetMetaPath();
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                string json = JsonSerializer.Serialize(Data, JsonOpts);
                AtomicWriteFile(path, json, false);
            }
            catch (Exception ex)
            {
                if (Plugin.LogSource != null)
                    Plugin.LogSource.LogError("[ZenGardenPlus] 保存 GardenPlusMeta.json 失败: " + ex.Message);
            }
        }

        public static string GetPageName(int page)
        {
            string key = page.ToString();
            string name;
            if (Data.PageNames.TryGetValue(key, out name) && !string.IsNullOrEmpty(name))
                return name;
            return "";
        }

        public const int MaxPageNameLength = 20;

        public static void SetPageName(int page, string name)
        {
            string key = page.ToString();
            string trimmed = name == null ? "" : name.Trim();
            if (trimmed.Length > MaxPageNameLength)
                trimmed = trimmed.Substring(0, MaxPageNameLength);
            if (string.IsNullOrEmpty(trimmed))
                Data.PageNames.Remove(key);
            else
                Data.PageNames[key] = trimmed;
            Save();
        }

        public static int GetLilyDye(int page, int col, int row)
        {
            int val;
            if (Data.DyedLilies.TryGetValue(MakeCoordKey(page, col, row), out val))
                return val;
            return 0;
        }

        public static void SetLilyDye(int page, int col, int row, int lilyType)
        {
            string key = MakeCoordKey(page, col, row);
            if (lilyType <= 0) Data.DyedLilies.Remove(key);
            else Data.DyedLilies[key] = lilyType;
            Save();
        }

        public static void MoveLilyDye(int oldPage, int oldCol, int oldRow, int newPage, int newCol, int newRow)
        {
            string oldKey = MakeCoordKey(oldPage, oldCol, oldRow);
            string newKey = MakeCoordKey(newPage, newCol, newRow);
            if (oldKey == newKey) return;
            int val;
            if (Data.DyedLilies.TryGetValue(oldKey, out val))
            {
                Data.DyedLilies.Remove(oldKey);
                Data.DyedLilies[newKey] = val;
                Save();
            }
        }

        public static void SwapLilyDye(int p1, int c1, int r1, int p2, int c2, int r2)
        {
            string k1 = MakeCoordKey(p1, c1, r1);
            string k2 = MakeCoordKey(p2, c2, r2);
            int v1 = 0, v2 = 0;
            bool has1 = Data.DyedLilies.TryGetValue(k1, out v1);
            bool has2 = Data.DyedLilies.TryGetValue(k2, out v2);
            if (!has1 && !has2) return;
            Data.DyedLilies.Remove(k1);
            Data.DyedLilies.Remove(k2);
            if (has1) Data.DyedLilies[k2] = v1;
            if (has2) Data.DyedLilies[k1] = v2;
            Save();
        }

        public static int GetMagicSnowForm(int page, int col, int row)
        {
            int val;
            if (Data.MagicSnowForms != null && Data.MagicSnowForms.TryGetValue(MakeCoordKey(page, col, row), out val))
                return val;
            return 0;
        }

        public static void SetMagicSnowForm(int page, int col, int row, int form)
        {
            if (Data.MagicSnowForms == null) Data.MagicSnowForms = new Dictionary<string, int>();
            string key = MakeCoordKey(page, col, row);
            if (form <= 0) Data.MagicSnowForms.Remove(key);
            else Data.MagicSnowForms[key] = form;
            Save();
        }

        public static void MoveMagicSnowForm(int oldPage, int oldCol, int oldRow, int newPage, int newCol, int newRow)
        {
            if (Data.MagicSnowForms == null) return;
            string oldKey = MakeCoordKey(oldPage, oldCol, oldRow);
            string newKey = MakeCoordKey(newPage, newCol, newRow);
            if (oldKey == newKey) return;
            int val;
            if (Data.MagicSnowForms.TryGetValue(oldKey, out val))
            {
                Data.MagicSnowForms.Remove(oldKey);
                Data.MagicSnowForms[newKey] = val;
                Save();
            }
        }

        public static void SwapMagicSnowForm(int p1, int c1, int r1, int p2, int c2, int r2)
        {
            if (Data.MagicSnowForms == null) return;
            string k1 = MakeCoordKey(p1, c1, r1);
            string k2 = MakeCoordKey(p2, c2, r2);
            int v1 = 0, v2 = 0;
            bool has1 = Data.MagicSnowForms.TryGetValue(k1, out v1);
            bool has2 = Data.MagicSnowForms.TryGetValue(k2, out v2);
            if (!has1 && !has2) return;
            Data.MagicSnowForms.Remove(k1);
            Data.MagicSnowForms.Remove(k2);
            if (has1) Data.MagicSnowForms[k2] = v1;
            if (has2) Data.MagicSnowForms[k1] = v2;
            Save();
        }

        private static Dictionary<string, int> SwapCoordDictPages(Dictionary<string, int> src, int pageA, int pageB)
        {
            Dictionary<string, int> updated = new Dictionary<string, int>();
            if (src == null) return updated;
            foreach (KeyValuePair<string, int> kv in src)
            {
                string[] parts = kv.Key.Split(':');
                int p, c, r;
                if (parts.Length == 3 && int.TryParse(parts[0], out p) && int.TryParse(parts[1], out c) && int.TryParse(parts[2], out r))
                {
                    if (p == pageA) p = pageB;
                    else if (p == pageB) p = pageA;
                    updated[MakeCoordKey(p, c, r)] = kv.Value;
                }
                else
                {
                    updated[kv.Key] = kv.Value;
                }
            }
            return updated;
        }

        private static Dictionary<string, int> ShiftCoordDictPages(Dictionary<string, int> src, int fromInclusive, int toExclusive, int delta)
        {
            Dictionary<string, int> updated = new Dictionary<string, int>();
            if (src == null) return updated;
            foreach (KeyValuePair<string, int> kv in src)
            {
                string[] parts = kv.Key.Split(':');
                int p, c, r;
                if (parts.Length == 3 && int.TryParse(parts[0], out p) && int.TryParse(parts[1], out c) && int.TryParse(parts[2], out r))
                {
                    if (p >= fromInclusive && p < toExclusive)
                        p += delta;
                    updated[MakeCoordKey(p, c, r)] = kv.Value;
                }
                else
                {
                    updated[kv.Key] = kv.Value;
                }
            }
            return updated;
        }

        public static void SwapPagesMetadata(int pageA, int pageB)
        {
            if (pageA == pageB) return;
            string nameA = GetPageName(pageA);
            string nameB = GetPageName(pageB);
            if (string.IsNullOrEmpty(nameB)) Data.PageNames.Remove(pageA.ToString());
            else Data.PageNames[pageA.ToString()] = nameB;
            if (string.IsNullOrEmpty(nameA)) Data.PageNames.Remove(pageB.ToString());
            else Data.PageNames[pageB.ToString()] = nameA;

            Data.DyedLilies = SwapCoordDictPages(Data.DyedLilies, pageA, pageB);
            Data.MagicSnowForms = SwapCoordDictPages(Data.MagicSnowForms, pageA, pageB);
            Save();
        }

        public static void ShiftPagesMetadata(int fromInclusive, int toExclusive, int delta)
        {
            Dictionary<string, string> newNames = new Dictionary<string, string>();
            foreach (KeyValuePair<string, string> kv in Data.PageNames)
            {
                int p;
                if (int.TryParse(kv.Key, out p) && p >= fromInclusive && p < toExclusive)
                    newNames[(p + delta).ToString()] = kv.Value;
                else if (!int.TryParse(kv.Key, out p) || p != (delta > 0 ? toExclusive : fromInclusive - 1))
                    newNames[kv.Key] = kv.Value;
            }
            Data.PageNames = newNames;

            Data.DyedLilies = ShiftCoordDictPages(Data.DyedLilies, fromInclusive, toExclusive, delta);
            Data.MagicSnowForms = ShiftCoordDictPages(Data.MagicSnowForms, fromInclusive, toExclusive, delta);
            Save();
        }

        public static void AtomicWriteFile(string targetPath, string content, bool createBak)
        {
            string dir = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmpPath = targetPath + ".tmp";
            string bakPath = targetPath + ".bak";

            File.WriteAllText(tmpPath, content, Utf8NoBom);
            if (File.Exists(targetPath))
            {
                try
                {
                    File.Replace(tmpPath, targetPath, createBak ? bakPath : null, true);
                    return;
                }
                catch
                {
                    if (createBak)
                    {
                        try { File.Copy(targetPath, bakPath, true); } catch { }
                    }
                    File.Copy(tmpPath, targetPath, true);
                    try { File.Delete(tmpPath); } catch { }
                    return;
                }
            }
            File.Move(tmpPath, targetPath);
        }

        public static void SafeSaveUnifiedData(GardenUnifiedData unified, string reason)
        {
            if (unified == null) return;
            if (unified.allPlants == null)
                unified.allPlants = new Il2CppSystem.Collections.Generic.List<GardenPlantData>();
            if (unified.inventory == null)
            {
                unified.inventory = new Inventory();
                unified.inventory.items = new Il2CppSystem.Collections.Generic.List<ShopItemData>();
            }
            else if (unified.inventory.items == null)
            {
                unified.inventory.items = new Il2CppSystem.Collections.Generic.List<ShopItemData>();
            }
            if (unified.totalPages < 64) unified.totalPages = 64;

            string json = JsonUtility.ToJson(unified, true);
            if (string.IsNullOrEmpty(json) || json.Length < 10)
            {
                if (Plugin.LogSource != null)
                    Plugin.LogSource.LogError("[ZenGardenPlus] 拦截到空 JSON 序列化结果，取消写盘以保护存档！");
                return;
            }

            string path = GardenData.GetUnifiedPath();
            int plantCount = unified.allPlants.Count;

            // 若已有旧档，按节流或植物数量减少时自动生成历史滚动快照
            try
            {
                if (File.Exists(path))
                {
                    DateTime now = DateTime.UtcNow;
                    bool countDropped = _lastSavedPlantCount > 0 && plantCount < _lastSavedPlantCount;
                    if (countDropped || (now - _lastAutoSnapshotUtc).TotalSeconds >= 15.0)
                    {
                        string bkDir = GetBackupDirectory();
                        Directory.CreateDirectory(bkDir);
                        string tag = countDropped ? "auto_drop" : "auto";
                        string snapName = string.Format("Garden_{0}_{1}.json",
                            DateTime.Now.ToString("yyyyMMdd_HHmmss_fff"), tag);
                        File.Copy(path, Path.Combine(bkDir, snapName), true);
                        _lastAutoSnapshotUtc = now;
                        PruneAutoBackups();
                    }
                }
            }
            catch (Exception ex)
            {
                if (Plugin.LogSource != null)
                    Plugin.LogSource.LogWarning("[ZenGardenPlus] 写入滚动快照失败: " + ex.Message);
            }

            AtomicWriteFile(path, json, true);
            _lastSavedPlantCount = plantCount;
            LastSaveStatus = string.Format("{0} 已安全保存 ({1} 株，{2})",
                DateTime.Now.ToString("HH:mm:ss"), plantCount, string.IsNullOrEmpty(reason) ? "自动" : reason);
        }

        public static string CreateManualBackup(string customTag)
        {
            try
            {
                GardenUnifiedData unified = GardenUI.Data;
                if (unified != null) SafeSaveUnifiedData(unified, "手动备份前同步");
                string path = GardenData.GetUnifiedPath();
                if (!File.Exists(path)) return null;
                string bkDir = GetBackupDirectory();
                Directory.CreateDirectory(bkDir);
                string safeTag = string.IsNullOrEmpty(customTag) ? "manual" : customTag;
                string outPath = Path.Combine(bkDir, string.Format("Garden_{0}_{1}.json",
                    DateTime.Now.ToString("yyyyMMdd_HHmmss"), safeTag));
                File.Copy(path, outPath, true);
                return outPath;
            }
            catch (Exception ex)
            {
                if (Plugin.LogSource != null)
                    Plugin.LogSource.LogError("[ZenGardenPlus] 手动备份失败: " + ex.Message);
                return null;
            }
        }

        public static List<BackupEntryInfo> ListBackups()
        {
            List<BackupEntryInfo> list = new List<BackupEntryInfo>();
            try
            {
                string unifiedPath = GardenData.GetUnifiedPath();
                string bakPath = unifiedPath + ".bak";
                if (File.Exists(bakPath))
                    AddBackupInfo(list, bakPath);

                string legacyBackup = unifiedPath + ".backup";
                if (File.Exists(legacyBackup))
                    AddBackupInfo(list, legacyBackup);

                string bkDir = GetBackupDirectory();
                if (Directory.Exists(bkDir))
                {
                    string[] files = Directory.GetFiles(bkDir, "*.json");
                    for (int i = 0; i < files.Length; i++)
                        AddBackupInfo(list, files[i]);
                }
                list.Sort(delegate(BackupEntryInfo a, BackupEntryInfo b)
                {
                    return b.LastWriteTime.CompareTo(a.LastWriteTime);
                });
            }
            catch
            {
            }
            return list;
        }

        private static void AddBackupInfo(List<BackupEntryInfo> list, string filePath)
        {
            try
            {
                FileInfo fi = new FileInfo(filePath);
                if (!fi.Exists || fi.Length < 10) return;
                string text = File.ReadAllText(filePath, Utf8NoBom);
                int count = CountPlantsInJson(text);
                BackupEntryInfo info = new BackupEntryInfo();
                info.FilePath = filePath;
                info.FileName = fi.Name;
                info.LastWriteTime = fi.LastWriteTime;
                info.PlantCount = count;
                list.Add(info);
            }
            catch
            {
            }
        }

        public static int CountPlantsInJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return 0;
            int cnt = 0;
            int idx = 0;
            while (true)
            {
                idx = json.IndexOf("\"thePlantType\"", idx, StringComparison.Ordinal);
                if (idx < 0) break;
                cnt++;
                idx += 14;
            }
            return cnt;
        }

        public static bool RestoreBackup(string backupFilePath, out string message)
        {
            message = "";
            try
            {
                if (!File.Exists(backupFilePath))
                {
                    message = "备份文件不存在";
                    return false;
                }
                string json = File.ReadAllText(backupFilePath, Utf8NoBom);
                GardenUnifiedData parsed = JsonUtility.FromJson<GardenUnifiedData>(json);
                if (parsed == null)
                {
                    message = "备份文件解析失败（格式损坏）";
                    return false;
                }
                NormalizeUnifiedData(parsed);

                // 先为当前状态留一份应急快照
                CreateManualBackup("before_restore");

                string unifiedPath = GardenData.GetUnifiedPath();
                AtomicWriteFile(unifiedPath, JsonUtility.ToJson(parsed, true), true);
                GardenUI._data = parsed;

                if (GardenUI.Instance != null)
                {
                    GloveAndInteractionPatches.CleanupGloveAndPreviews(GardenUI.Instance);
                    PageAndWarehouseManager.NavigateToPage(GardenUI.Instance, GardenUI.Instance.currentPage, true);
                }

                message = string.Format("已恢复快照（共 {0} 株植物）", parsed.allPlants.Count);
                return true;
            }
            catch (Exception ex)
            {
                message = "恢复失败: " + ex.Message;
                return false;
            }
        }

        public static void NormalizeUnifiedData(GardenUnifiedData d)
        {
            if (d == null) return;
            if (d.totalPages < 64) d.totalPages = 64;
            if (d.allPlants == null)
                d.allPlants = new Il2CppSystem.Collections.Generic.List<GardenPlantData>();
            if (d.inventory == null)
                d.inventory = new Inventory();
            if (d.inventory.items == null)
                d.inventory.items = new Il2CppSystem.Collections.Generic.List<ShopItemData>();
        }

        private static void PruneAutoBackups()
        {
            try
            {
                int maxKeep = Plugin.MaxAutoBackups != null ? Math.Max(5, Plugin.MaxAutoBackups.Value) : 20;
                string bkDir = GetBackupDirectory();
                if (!Directory.Exists(bkDir)) return;
                List<FileInfo> autos = new List<FileInfo>();
                string[] files = Directory.GetFiles(bkDir, "Garden_*_auto*.json");
                for (int i = 0; i < files.Length; i++)
                    autos.Add(new FileInfo(files[i]));
                if (autos.Count <= maxKeep) return;
                autos.Sort(delegate(FileInfo a, FileInfo b) { return b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc); });
                for (int i = maxKeep; i < autos.Count; i++)
                {
                    try { autos[i].Delete(); } catch { }
                }
            }
            catch
            {
            }
        }
    }

    public static class SaveProtectionPatches
    {
        private struct StashedPlantEntry
        {
            public int Index;
            public GardenPlantData Data;
        }

        private static readonly List<StashedPlantEntry> _stashedMissingPlants = new List<StashedPlantEntry>();

        [HarmonyPatch(typeof(GardenUnifiedData), "LoadPlants")]
        [HarmonyPrefix]
        public static void LoadPlantsPrefix(GardenUnifiedData __instance, int page)
        {
            _stashedMissingPlants.Clear();
            if (__instance == null || __instance.allPlants == null) return;
            try
            {
                PlantBugFixPatches.EnsureCursePlantsLoaded();
                ResourcesManager rm = GameAPP.resourcesManager;
                if (rm == null || rm.plantPrefabs == null) return;

                for (int i = __instance.allPlants.Count - 1; i >= 0; i--)
                {
                    GardenPlantData pd = __instance.allPlants[i];
                    if (pd == null || pd.page != page) continue;
                    bool hasPref = rm.plantPrefabs.ContainsKey(pd.thePlantType) && rm.plantPrefabs[pd.thePlantType] != null;
                    if (!hasPref)
                    {
                        _stashedMissingPlants.Add(new StashedPlantEntry { Index = i, Data = pd });
                        __instance.allPlants.RemoveAt(i);
                    }
                }
                if (_stashedMissingPlants.Count > 0 && Plugin.LogSource != null)
                {
                    Plugin.LogSource.LogWarning(string.Format(
                        "[ZenGardenPlus] 第 {0} 页发现 {1} 株缺少预制体的植物（如未加载的二创植物），已临时跳过加载以防中断整页，并完整保留存档记录。",
                        page + 1, _stashedMissingPlants.Count));
                }
            }
            catch (Exception ex)
            {
                if (Plugin.LogSource != null)
                    Plugin.LogSource.LogWarning("[ZenGardenPlus] LoadPlantsPrefix 检查异常: " + ex.Message);
            }
        }

        [HarmonyPatch(typeof(GardenUnifiedData), "LoadPlants")]
        [HarmonyFinalizer]
        public static Exception LoadPlantsFinalizer(GardenUnifiedData __instance, Exception __exception)
        {
            if (_stashedMissingPlants.Count > 0 && __instance != null && __instance.allPlants != null)
            {
                for (int i = _stashedMissingPlants.Count - 1; i >= 0; i--)
                {
                    try
                    {
                        int idx = _stashedMissingPlants[i].Index;
                        if (idx >= 0 && idx <= __instance.allPlants.Count)
                            __instance.allPlants.Insert(idx, _stashedMissingPlants[i].Data);
                        else
                            __instance.allPlants.Add(_stashedMissingPlants[i].Data);
                    }
                    catch { }
                }
                _stashedMissingPlants.Clear();
            }
            return __exception;
        }

        [HarmonyPatch(typeof(GardenUnifiedData), "Save")]
        [HarmonyPrefix]
        public static bool SavePrefix(GardenUnifiedData __instance, string reason)
        {
            try
            {
                GardenMetaStore.SafeSaveUnifiedData(__instance, reason);
                return false;
            }
            catch (Exception ex)
            {
                if (Plugin.LogSource != null)
                    Plugin.LogSource.LogError("[ZenGardenPlus] 安全写盘失败，回退原版写入: " + ex);
                return true;
            }
        }

        [HarmonyPatch(typeof(GardenData), "GetData")]
        [HarmonyPrefix]
        public static bool GetDataPrefix(ref GardenUnifiedData __result)
        {
            try
            {
                string unifiedPath = GardenData.GetUnifiedPath();

                // 1. 修复迁移检测：检查全部 0..63 页旧档
                if (!File.Exists(unifiedPath))
                {
                    GardenUnifiedData migrated = TryMigrateAllLegacyPages();
                    if (migrated != null)
                    {
                        GardenMetaStore.SafeSaveUnifiedData(migrated, "安全迁移旧版全部页存档");
                        __result = migrated;
                        return false;
                    }
                }

                // 2. 尝试读取主存档
                if (File.Exists(unifiedPath))
                {
                    try
                    {
                        string text = File.ReadAllText(unifiedPath, new UTF8Encoding(false));
                        GardenUnifiedData loaded = JsonUtility.FromJson<GardenUnifiedData>(text);
                        if (loaded != null)
                        {
                            GardenMetaStore.NormalizeUnifiedData(loaded);
                            __result = loaded;
                            return false;
                        }
                        throw new Exception("JsonUtility.FromJson 返回 null（文件为空或已损坏）");
                    }
                    catch (Exception loadEx)
                    {
                        if (Plugin.LogSource != null)
                            Plugin.LogSource.LogError("[ZenGardenPlus] 主存档读取异常，已保留损坏副本并尝试从备份恢复: " + loadEx.Message);

                        // 保留损坏文件，绝不静默覆盖丢失！
                        try
                        {
                            string bkDir = GardenMetaStore.GetBackupDirectory();
                            Directory.CreateDirectory(bkDir);
                            string corruptPath = Path.Combine(bkDir,
                                "GardenUnifiedData.corrupt_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".json");
                            File.Copy(unifiedPath, corruptPath, true);
                        }
                        catch { }

                        // 自动从最近可用快照恢复
                        List<BackupEntryInfo> backups = GardenMetaStore.ListBackups();
                        for (int i = 0; i < backups.Count; i++)
                        {
                            try
                            {
                                if (backups[i].FileName.Contains(".corrupt_")) continue;
                                string bkText = File.ReadAllText(backups[i].FilePath, new UTF8Encoding(false));
                                GardenUnifiedData recovered = JsonUtility.FromJson<GardenUnifiedData>(bkText);
                                if (recovered != null)
                                {
                                    GardenMetaStore.NormalizeUnifiedData(recovered);
                                    GardenMetaStore.SafeSaveUnifiedData(recovered, "从备份自动恢复: " + backups[i].FileName);
                                    if (Plugin.LogSource != null)
                                        Plugin.LogSource.LogWarning("[ZenGardenPlus] 已自动从备份恢复小花园: " + backups[i].FileName);
                                    __result = recovered;
                                    return false;
                                }
                            }
                            catch { }
                        }
                    }
                }

                // 3. 确实无主档也无可用备份：安全初始化新档
                GardenUnifiedData fresh = new GardenUnifiedData();
                GardenMetaStore.NormalizeUnifiedData(fresh);
                GardenMetaStore.SafeSaveUnifiedData(fresh, "首次运行创建初始存档");
                __result = fresh;
                return false;
            }
            catch (Exception ex)
            {
                if (Plugin.LogSource != null)
                    Plugin.LogSource.LogError("[ZenGardenPlus] GetDataPrefix 异常，回退原版: " + ex);
                return true;
            }
        }

        private static GardenUnifiedData TryMigrateAllLegacyPages()
        {
            bool foundAny = false;
            for (int p = 0; p < 64; p++)
            {
                if (File.Exists(GardenData.GetPath(p)))
                {
                    foundAny = true;
                    break;
                }
            }
            if (!foundAny) return null;

            GardenUnifiedData data = new GardenUnifiedData();
            GardenMetaStore.NormalizeUnifiedData(data);
            for (int p = 0; p < 64; p++)
            {
                string oldPath = GardenData.GetPath(p);
                if (!File.Exists(oldPath)) continue;
                try
                {
                    string json = File.ReadAllText(oldPath, new UTF8Encoding(false));
                    GardenAllData oldPage = JsonUtility.FromJson<GardenAllData>(json);
                    if (oldPage != null && oldPage.plantData != null)
                    {
                        for (int i = 0; i < oldPage.plantData.Count; i++)
                        {
                            GardenPlantData pd = oldPage.plantData[i];
                            if (pd == null) continue;
                            // 修复原版迁移未给跨页植物赋 page 字段的 Bug
                            pd.page = p;
                            data.allPlants.Add(pd);
                        }
                    }
                }
                catch (Exception ex)
                {
                    if (Plugin.LogSource != null)
                        Plugin.LogSource.LogWarning(string.Format("[ZenGardenPlus] 迁移旧页 {0} 失败: {1}", p, ex.Message));
                }
            }
            return data;
        }

        [HarmonyPatch(typeof(GardenPrize), "Active")]
        [HarmonyPostfix]
        public static void GardenPrizeActivePostfix()
        {
            try
            {
                GardenUnifiedData d = GardenUI.Data;
                if (d != null)
                    GardenMetaStore.SafeSaveUnifiedData(d, "局内礼盒获得植物");
            }
            catch
            {
            }
        }
    }
}
