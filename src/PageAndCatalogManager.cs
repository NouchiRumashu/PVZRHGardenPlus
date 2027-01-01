using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using AlmanacData;
using HarmonyLib;
using TMPro;
using UnityEngine;
using ZenGarden;

namespace ZenGardenPlus
{
    public class PlantCatalogEntry
    {
        public PlantType Type;
        public int TypeId;
        public int LilyDyeType;
        public bool IsCustomPlant;
        public bool InStorePool;
        public string Name;
        public string EnumName;
        public int GardenCount;
        public int WarehouseCount;
        public List<int> Pages;

        public int TotalCount
        {
            get { return GardenCount + WarehouseCount; }
        }

        public PlantCatalogEntry()
        {
            Pages = new List<int>();
        }
    }

    public static class PageHookPatches
    {
        public static void HidePageSubTitle(GardenUI ui)
        {
            GardenPlusUI.HidePageBadge();
        }

        public static void RefreshPageTitle(GardenUI ui)
        {
            if (ui == null || ui.currentPageText == null) return;
            if (ui.inStore)
            {
                GardenPlusUI.HidePageBadge();
                return;
            }
            try
            {
                int page = ui.currentPage;
                // 原版页码框仅保留纯页码，避免左右翻页箭头间狭窄文本强制词中断行与纵向偏位
                ui.currentPageText.enableWordWrapping = false;
                ui.currentPageText.text = string.Format("{0}/64", page + 1);
                GardenPlusUI.RefreshPageBadge(ui);
            }
            catch { }
        }

        [HarmonyPatch(typeof(GardenUI), "Start")]
        [HarmonyPostfix]
        public static void StartPostfix(GardenUI __instance)
        {
            GardenMetaStore.Load();
            RefreshPageTitle(__instance);
            GardenPlusUI.MarkDirty();
        }

        [HarmonyPatch(typeof(GardenUI), "EnterPage")]
        [HarmonyPostfix]
        public static void EnterPagePostfix(GardenUI __instance)
        {
            RefreshPageTitle(__instance);
            GardenPlusUI.MarkDirty();
        }

        [HarmonyPatch(typeof(GardenUI), "EnterNextPage")]
        [HarmonyPostfix]
        public static void EnterNextPagePostfix(GardenUI __instance)
        {
            RefreshPageTitle(__instance);
            GardenPlusUI.MarkDirty();
        }

        [HarmonyPatch(typeof(GardenUI), "EnterLastPage")]
        [HarmonyPostfix]
        public static void EnterLastPagePostfix(GardenUI __instance)
        {
            RefreshPageTitle(__instance);
            GardenPlusUI.MarkDirty();
        }

        [HarmonyPatch(typeof(GardenUI), "ExitStore")]
        [HarmonyPostfix]
        public static void ExitStorePostfix(GardenUI __instance)
        {
            RefreshPageTitle(__instance);
            GardenPlusUI.MarkDirty();
        }
    }

    public static class PageAndWarehouseManager
    {
        // 原版 GardenUI.EnterPage(int page) 接收 1-based 页码 (1..64)，内部会做 page - 1 赋给 0-based currentPage
        // 且首行有 if (currentPage == page - 1) return; 导致同页重载会被跳过
        public static void NavigateToPage(GardenUI ui, int zeroBasedPage, bool forceReload = false)
        {
            if (ui == null || ui.inStore) return;
            if (zeroBasedPage < 0 || zeroBasedPage >= 64) return;
            if (forceReload && ui.currentPage == zeroBasedPage)
            {
                ui.currentPage = -1;
            }
            ui.EnterPage(zeroBasedPage + 1);
            PageHookPatches.RefreshPageTitle(ui);
            GardenPlusUI.MarkDirty();
        }

        public static int GetPagePlantCount(int page)
        {
            GardenUnifiedData data = GardenUI.Data;
            if (data == null || data.allPlants == null) return 0;
            int count = 0;
            for (int i = 0; i < data.allPlants.Count; i++)
            {
                GardenPlantData pd = data.allPlants[i];
                if (pd != null && pd.page == page) count++;
            }
            return count;
        }

        public static bool SwapPages(int pageA, int pageB, out string message)
        {
            message = "";
            GardenUI ui = GardenUI.Instance;
            GardenUnifiedData data = GardenUI.Data;
            if (ui == null || data == null || data.allPlants == null)
            {
                message = "未处于禅境花园中";
                return false;
            }
            if (ui.inStore)
            {
                message = "请先退出商店再调整页面顺序";
                return false;
            }
            if (pageA < 0 || pageA >= 64 || pageB < 0 || pageB >= 64)
            {
                message = "页码超出 1~64 范围";
                return false;
            }
            if (pageA == pageB)
            {
                message = "源页与目标页相同";
                return false;
            }

            GloveAndInteractionPatches.CleanupGloveAndPreviews(ui);
            for (int i = 0; i < data.allPlants.Count; i++)
            {
                GardenPlantData pd = data.allPlants[i];
                if (pd == null) continue;
                if (pd.page == pageA) pd.page = pageB;
                else if (pd.page == pageB) pd.page = pageA;
            }

            GardenMetaStore.SwapPagesMetadata(pageA, pageB);
            data.Save(string.Format("互换第{0}页与第{1}页", pageA + 1, pageB + 1));

            PageAndWarehouseManager.NavigateToPage(ui, pageB, true);
            message = string.Format("已将第 {0} 页与第 {1} 页互换", pageA + 1, pageB + 1);
            return true;
        }

        // 添加空页：把后面最近的空页插到 insertAt 位置，[insertAt .. emptyPage-1] 全部顺延 +1
        public static bool InsertBlankPageAt(int insertAt, out string message)
        {
            message = "";
            GardenUI ui = GardenUI.Instance;
            GardenUnifiedData data = GardenUI.Data;
            if (ui == null || data == null || data.allPlants == null)
            {
                message = "未处于禅境花园中";
                return false;
            }
            if (ui.inStore)
            {
                message = "请先退出商店再插入空页";
                return false;
            }
            if (insertAt < 0 || insertAt >= 64)
            {
                message = "插入位置超出 1~64 范围";
                return false;
            }

            // 找 insertAt 及之后最近的空页
            int emptyPage = -1;
            for (int p = insertAt; p < 64; p++)
            {
                if (GetPagePlantCount(p) == 0)
                {
                    emptyPage = p;
                    break;
                }
            }

            if (emptyPage < 0)
            {
                message = string.Format("第 {0}~64 页全有植物，后面没有空页可插入", insertAt + 1);
                return false;
            }

            if (emptyPage == insertAt)
            {
                PageAndWarehouseManager.NavigateToPage(ui, insertAt, false);
                message = string.Format("第 {0} 页本身就是空页", insertAt + 1);
                return true;
            }

            GloveAndInteractionPatches.CleanupGloveAndPreviews(ui);
            for (int i = 0; i < data.allPlants.Count; i++)
            {
                GardenPlantData pd = data.allPlants[i];
                if (pd != null && pd.page >= insertAt && pd.page < emptyPage)
                {
                    pd.page += 1;
                }
            }

            GardenMetaStore.ShiftPagesMetadata(insertAt, emptyPage, 1);
            GardenMetaStore.SetPageName(insertAt, "");
            data.Save(string.Format("将第{0}页空页插入到第{1}页", emptyPage + 1, insertAt + 1));

            PageAndWarehouseManager.NavigateToPage(ui, insertAt, true);
            message = string.Format("已把后面第 {0} 页空页插入到第 {1} 页（中间页自动后移）", emptyPage + 1, insertAt + 1);
            return true;
        }

        // 移除当前空页：后面页面整体前移 1 页，当前页移到末尾变成空页
        public static bool RemoveBlankPageAt(int page, out string message)
        {
            message = "";
            GardenUI ui = GardenUI.Instance;
            GardenUnifiedData data = GardenUI.Data;
            if (ui == null || data == null || data.allPlants == null)
            {
                message = "未处于禅境花园中";
                return false;
            }
            if (ui.inStore)
            {
                message = "请先退出商店";
                return false;
            }
            if (GetPagePlantCount(page) > 0)
            {
                message = "当前页还有植物，仅空页可执行移除前移";
                return false;
            }
            if (page >= 63)
            {
                message = "已是最后一页";
                return false;
            }

            GloveAndInteractionPatches.CleanupGloveAndPreviews(ui);
            for (int i = 0; i < data.allPlants.Count; i++)
            {
                GardenPlantData pd = data.allPlants[i];
                if (pd != null && pd.page > page && pd.page < 64)
                {
                    pd.page -= 1;
                }
            }

            GardenMetaStore.ShiftPagesMetadata(page + 1, 64, -1);
            GardenMetaStore.SetPageName(63, "");
            data.Save(string.Format("移除第{0}页空页并前移后续页", page + 1));

            PageAndWarehouseManager.NavigateToPage(ui, page, true);
            message = string.Format("已移除第 {0} 页空页，后续页面已前移", page + 1);
            return true;
        }

        public static int StoreCurrentPageOrRow(int rowFilter)
        {
            GardenUI ui = GardenUI.Instance;
            if (ui == null || ui.inStore || ui.gardenPlants == null) return 0;

            GloveAndInteractionPatches.CleanupGloveAndPreviews(ui);
            List<GardenPlant> targets = new List<GardenPlant>();
            for (int i = 0; i < ui.gardenPlants.Count; i++)
            {
                GardenPlant p = ui.gardenPlants[i];
                if (p == null || p.data == null || p.onWheelBarrow) continue;
                if (rowFilter >= 0 && p.data.thePlantRow != rowFilter) continue;
                targets.Add(p);
            }

            int moved = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                if (GloveAndInteractionPatches.StorePlantToWarehouse(ui, targets[i], false))
                    moved++;
            }

            if (moved > 0)
            {
                GardenMetaStore.Save();
                if (GardenUI.Data != null) GardenUI.Data.Save("批量移入临时仓库");
                try { GameAPP.PlaySound(114, 0.5f, 1f); } catch { }
                GardenPlusUI.MarkDirty();
            }
            return moved;
        }

        public static int PlaceAllWarehouseToCurrentPage(bool tryOriginalPosition)
        {
            GardenUI ui = GardenUI.Instance;
            GardenUnifiedData data = GardenUI.Data;
            if (ui == null || ui.inStore || data == null || data.allPlants == null) return 0;

            List<StoredPlantRecord> list = new List<StoredPlantRecord>(GardenMetaStore.Data.WarehousePlants);
            if (list.Count == 0) return 0;

            int page = ui.currentPage;
            bool[,] occupied = new bool[8, 4];
            for (int i = 0; i < data.allPlants.Count; i++)
            {
                GardenPlantData pd = data.allPlants[i];
                if (pd != null && pd.page == page &&
                    pd.thePlantColumn >= 0 && pd.thePlantColumn < 8 &&
                    pd.thePlantRow >= 0 && pd.thePlantRow < 4)
                {
                    occupied[pd.thePlantColumn, pd.thePlantRow] = true;
                }
            }

            int placed = 0;
            // 第一遍：如果勾选按原位还原，先放原位没被占的
            List<StoredPlantRecord> remaining = new List<StoredPlantRecord>();
            for (int i = 0; i < list.Count; i++)
            {
                StoredPlantRecord rec = list[i];
                if (tryOriginalPosition &&
                    rec.OrigColumn >= 0 && rec.OrigColumn < 8 &&
                    rec.OrigRow >= 0 && rec.OrigRow < 4 &&
                    !occupied[rec.OrigColumn, rec.OrigRow])
                {
                    if (GloveAndInteractionPatches.PlaceRecordAt(ui, rec, page, rec.OrigColumn, rec.OrigRow, false))
                    {
                        occupied[rec.OrigColumn, rec.OrigRow] = true;
                        placed++;
                        continue;
                    }
                }
                remaining.Add(rec);
            }

            // 第二遍：按从上到下、从左到右填入空位
            for (int i = 0; i < remaining.Count; i++)
            {
                bool found = false;
                for (int r = 0; r < 4 && !found; r++)
                {
                    for (int c = 0; c < 8 && !found; c++)
                    {
                        if (!occupied[c, r])
                        {
                            if (GloveAndInteractionPatches.PlaceRecordAt(ui, remaining[i], page, c, r, false))
                            {
                                occupied[c, r] = true;
                                placed++;
                                found = true;
                            }
                        }
                    }
                }
                if (!found) break;
            }

            if (placed > 0)
            {
                GardenMetaStore.Save();
                data.Save("从临时仓库批量放回当前页");
                try { GameAPP.PlaySound(114, 0.5f, 1f); } catch { }
                GardenPlusUI.MarkDirty();
            }
            return placed;
        }
    }

    public static class PlantCatalogHelper
    {
        private static readonly Dictionary<int, string> NameCache = new Dictionary<int, string>();
        private static readonly Dictionary<string, int> JumpCycleIndex = new Dictionary<string, int>();
        private static readonly Regex TrailingIdParenRegex = new Regex(@"\(\d+\)\s*$", RegexOptions.Compiled);

        private static bool _customCoreChecked = false;
        private static Type _customCoreType = null;
        private static PropertyInfo _customPlantsProp = null;
        private static PropertyInfo _plantsAlmanacProp = null;
        private static PropertyInfo _customPlantNamesProp = null;

        private static void EnsureCustomCoreReflection()
        {
            if (_customCoreChecked) return;
            _customCoreChecked = true;
            try
            {
                _customCoreType = Type.GetType("CustomizeLib.BepInEx.CustomCore, CustomizeLib.BepInEx", false);
                if (_customCoreType == null)
                {
                    Assembly[] asms = AppDomain.CurrentDomain.GetAssemblies();
                    for (int i = 0; i < asms.Length; i++)
                    {
                        _customCoreType = asms[i].GetType("CustomizeLib.BepInEx.CustomCore", false);
                        if (_customCoreType != null) break;
                    }
                }
                if (_customCoreType != null)
                {
                    BindingFlags bf = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
                    _customPlantsProp = _customCoreType.GetProperty("CustomPlants", bf);
                    _plantsAlmanacProp = _customCoreType.GetProperty("PlantsAlmanac", bf);
                    _customPlantNamesProp = _customCoreType.GetProperty("CustomPlantNames", bf);
                }
            }
            catch { }
        }

        private static string CleanCustomPlantTitle(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            string trimmed = raw.Trim();
            string cleaned = TrailingIdParenRegex.Replace(trimmed, "").Trim();
            return string.IsNullOrEmpty(cleaned) ? trimmed : cleaned;
        }

        public static Dictionary<int, string> GetRegisteredCustomPlants()
        {
            Dictionary<int, string> result = new Dictionary<int, string>();
            EnsureCustomCoreReflection();
            if (_customCoreType == null) return result;

            try
            {
                if (_customPlantsProp != null)
                {
                    IDictionary dict = _customPlantsProp.GetValue(null, null) as IDictionary;
                    if (dict != null)
                    {
                        foreach (DictionaryEntry de in dict)
                        {
                            int id = Convert.ToInt32(de.Key);
                            if (!result.ContainsKey(id)) result[id] = "";
                        }
                    }
                }

                if (_customPlantNamesProp != null)
                {
                    IDictionary namesDict = _customPlantNamesProp.GetValue(null, null) as IDictionary;
                    if (namesDict != null)
                    {
                        foreach (DictionaryEntry de in namesDict)
                        {
                            int id = Convert.ToInt32(de.Key);
                            string nm = CleanCustomPlantTitle(de.Value as string);
                            if (!string.IsNullOrEmpty(nm) && result.ContainsKey(id))
                                result[id] = nm;
                        }
                    }
                }

                if (_plantsAlmanacProp != null)
                {
                    IDictionary almDict = _plantsAlmanacProp.GetValue(null, null) as IDictionary;
                    if (almDict != null)
                    {
                        foreach (DictionaryEntry de in almDict)
                        {
                            int id = Convert.ToInt32(de.Key);
                            object alm = de.Value;
                            if (alm == null) continue;
                            FieldInfo nf = alm.GetType().GetField("name", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                            string raw = nf != null ? (nf.GetValue(alm) as string) : null;
                            string nm = CleanCustomPlantTitle(raw);
                            if (!string.IsNullOrEmpty(nm))
                            {
                                result[id] = nm;
                                NameCache[id] = nm;
                            }
                        }
                    }
                }
            }
            catch { }

            return result;
        }

        public static bool IsCustomPlantId(int id)
        {
            Dictionary<int, string> custom = GetRegisteredCustomPlants();
            return custom.ContainsKey(id);
        }

        public static string GetPlantDisplayName(PlantType pt, int lilyDyeType, int variantForm = 0)
        {
            string baseName = GetPlantName(pt);
            int id = (int)pt;
            if (id == PlantBugFixPatches.PlantIdLilyPad && lilyDyeType > 0)
            {
                string dyeName = PlantBugFixPatches.GetLilyDyeLabel(lilyDyeType);
                return baseName + "[" + dyeName + "]";
            }
            if (PlantBugFixPatches.IsMagicSnowPlantId(id) && variantForm > 0)
            {
                string formName = PlantBugFixPatches.GetMagicSnowFormLabel(variantForm);
                return baseName + "[" + formName + "]";
            }
            return baseName;
        }

        public static string GetPlantName(PlantType pt)
        {
            int id = (int)pt;
            if (id == 221) return "融合动画占位(MixAnim)";

            string cached;
            if (NameCache.TryGetValue(id, out cached) && !string.IsNullOrEmpty(cached))
                return cached;

            try
            {
                PlantInfo info = AlmanacDataLoader.GetPlantData(pt);
                if (info != null && !string.IsNullOrEmpty(info.name))
                {
                    NameCache[id] = info.name;
                    return info.name;
                }
            }
            catch { }

            // 诅咒植物与特殊变体中文名兜底
            if (id == PlantBugFixPatches.PlantIdCursePeashooter) { NameCache[id] = "诅咒豌豆射手"; return NameCache[id]; }
            if (id == PlantBugFixPatches.PlantIdCurseSunflower) { NameCache[id] = "诅咒向日葵"; return NameCache[id]; }
            if (id == PlantBugFixPatches.PlantIdCursePumpkin) { NameCache[id] = "诅咒南瓜头"; return NameCache[id]; }
            if (id == PlantBugFixPatches.PlantIdMagicSnowPea2) { NameCache[id] = "魔法寒冰射手(进阶)"; return NameCache[id]; }

            // 尝试从 CustomizeLib 二创植物图鉴读取名称
            try
            {
                Dictionary<int, string> custom = GetRegisteredCustomPlants();
                string customName;
                if (custom.TryGetValue(id, out customName) && !string.IsNullOrEmpty(customName))
                {
                    NameCache[id] = customName;
                    return customName;
                }
            }
            catch { }

            string fallback = pt.ToString();
            NameCache[id] = fallback;
            return fallback;
        }

        private static bool IsInternalNonCollectible(PlantType pt)
        {
            int id = (int)pt;
            if (id < 0) return true;
            // 有效诅咒植物按配置开关决定是否计入收集目录
            if (PlantBugFixPatches.IsCursePlantId(id))
            {
                bool allowCurse = Plugin.IncludeCursePlantsInCatalog == null || Plugin.IncludeCursePlantsInCatalog.Value;
                return !allowCurse;
            }
            // 排除动画/炸弹/占位/刷新/抽卡/羁绊/塔防等非正常收集条目
            if (id == 221 || id == 244 || id == 257 || id == 258 || id == 259 || id == 260) return true;
            if (id >= 261 && id <= 299) return true;
            if (id >= 350 && id <= 399) return true;
            if (id >= 3500 && id <= 3599) return true;
            string name = pt.ToString();
            if (name.StartsWith("Tower_") || name.StartsWith("Curse_") || name.StartsWith("Synergy_")) return true;
            return false;
        }

        private static string MakeCatalogKey(int typeId, int lilyDyeType)
        {
            return lilyDyeType > 0 ? (typeId + ":" + lilyDyeType) : typeId.ToString();
        }

        public static List<PlantCatalogEntry> BuildCatalog(out int ownedSpecies, out int totalSpecies)
        {
            Dictionary<string, PlantCatalogEntry> map = new Dictionary<string, PlantCatalogEntry>();
            Dictionary<int, string> customPlants = GetRegisteredCustomPlants();

            // 1. 优先从图鉴字典与资源表动态采集所有可收集植物（自动适配新版本新植物）
            try
            {
                if (AlmanacDataLoader.plantDatas != null)
                {
                    foreach (Il2CppSystem.Collections.Generic.KeyValuePair<PlantType, PlantInfo> kv in AlmanacDataLoader.plantDatas)
                    {
                        PlantType pt = kv.Key;
                        if (IsInternalNonCollectible(pt)) continue;
                        if (GameAPP.resourcesManager != null && GameAPP.resourcesManager.plantPrefabs != null &&
                            !GameAPP.resourcesManager.plantPrefabs.ContainsKey(pt))
                            continue;
                        AddOrGetEntry(map, pt, 0, kv.Value != null ? kv.Value.name : null, customPlants.ContainsKey((int)pt));
                    }
                }
            }
            catch { }

            // 补充商店池中存在但可能不在图鉴字典里的植物，并标记 InStorePool
            try
            {
                if (GardenUI.Instance != null)
                {
                    Il2CppSystem.Collections.Generic.List<PlantType> storeList = GardenUI.Instance.GetStorePlants();
                    if (storeList != null)
                    {
                        for (int i = 0; i < storeList.Count; i++)
                        {
                            PlantType pt = storeList[i];
                            if (IsInternalNonCollectible(pt)) continue;
                            PlantCatalogEntry se = AddOrGetEntry(map, pt, 0, null, customPlants.ContainsKey((int)pt));
                            se.InStorePool = true;
                        }
                    }
                }
            }
            catch { }

            // 补充 8 种染色睡莲独立收集条目
            for (int i = 0; i < PlantBugFixPatches.LilyDyeOrder.Length; i++)
            {
                int dye = PlantBugFixPatches.LilyDyeOrder[i];
                if (dye <= 0) continue;
                AddOrGetEntry(map, (PlantType)PlantBugFixPatches.PlantIdLilyPad, dye, null, false);
            }

            // 补充诅咒植物条目（按配置开关控制，确保未进入诅咒关卡前也能加载预制体并收录）
            if (Plugin.IncludeCursePlantsInCatalog == null || Plugin.IncludeCursePlantsInCatalog.Value)
            {
                try
                {
                    PlantBugFixPatches.EnsureCursePlantsLoaded();
                    List<PlantType> curseIds = PlantBugFixPatches.GetCursePlantIds();
                    for (int i = 0; i < curseIds.Count; i++)
                    {
                        PlantType pt = curseIds[i];
                        if (GameAPP.resourcesManager != null && GameAPP.resourcesManager.plantPrefabs != null &&
                            GameAPP.resourcesManager.plantPrefabs.ContainsKey(pt))
                        {
                            AddOrGetEntry(map, pt, 0, null, false);
                        }
                    }
                }
                catch { }
            }

            // 补充所有已安装的 CustomizeLib 二创植物
            foreach (KeyValuePair<int, string> kv in customPlants)
            {
                PlantType pt = (PlantType)kv.Key;
                AddOrGetEntry(map, pt, 0, kv.Value, true);
            }

            // 2. 统计花园现有植物
            GardenUnifiedData unified = GardenUI.Data;
            if (unified != null && unified.allPlants != null)
            {
                for (int i = 0; i < unified.allPlants.Count; i++)
                {
                    GardenPlantData pd = unified.allPlants[i];
                    if (pd == null) continue;
                    int typeId = (int)pd.thePlantType;
                    int dye = (typeId == PlantBugFixPatches.PlantIdLilyPad)
                        ? GardenMetaStore.GetLilyDye(pd.page, pd.thePlantColumn, pd.thePlantRow)
                        : 0;
                    PlantCatalogEntry entry = AddOrGetEntry(map, pd.thePlantType, dye, null, customPlants.ContainsKey(typeId));
                    entry.GardenCount++;
                    if (pd.page >= 0 && !entry.Pages.Contains(pd.page))
                        entry.Pages.Add(pd.page);
                }
            }

            // 3. 统计临时仓库里的植物
            List<StoredPlantRecord> wh = GardenMetaStore.Data.WarehousePlants;
            for (int i = 0; i < wh.Count; i++)
            {
                int typeId = wh[i].PlantTypeId;
                int dye = (typeId == PlantBugFixPatches.PlantIdLilyPad) ? wh[i].LilyDyeType : 0;
                PlantCatalogEntry entry = AddOrGetEntry(map, (PlantType)typeId, dye, null, customPlants.ContainsKey(typeId));
                entry.WarehouseCount++;
            }

            List<PlantCatalogEntry> result = new List<PlantCatalogEntry>(map.Values);
            ownedSpecies = 0;
            totalSpecies = result.Count;
            for (int i = 0; i < result.Count; i++)
            {
                result[i].Pages.Sort();
                if (result[i].TotalCount > 0) ownedSpecies++;
            }
            result.Sort(delegate(PlantCatalogEntry a, PlantCatalogEntry b)
            {
                int c = a.TypeId.CompareTo(b.TypeId);
                if (c != 0) return c;
                return a.LilyDyeType.CompareTo(b.LilyDyeType);
            });
            return result;
        }

        private static PlantCatalogEntry AddOrGetEntry(Dictionary<string, PlantCatalogEntry> map, PlantType pt, int lilyDyeType, string knownName, bool isCustom)
        {
            int id = (int)pt;
            string key = MakeCatalogKey(id, lilyDyeType);
            PlantCatalogEntry entry;
            if (!map.TryGetValue(key, out entry))
            {
                entry = new PlantCatalogEntry();
                entry.Type = pt;
                entry.TypeId = id;
                entry.LilyDyeType = lilyDyeType;
                entry.IsCustomPlant = isCustom;
                entry.EnumName = pt.ToString();
                if (id == PlantBugFixPatches.PlantIdLilyPad && lilyDyeType > 0)
                {
                    entry.Name = GetPlantDisplayName(pt, lilyDyeType);
                    entry.EnumName = "DyedLily_" + PlantBugFixPatches.GetLilyDyeLabel(lilyDyeType) + "_染色睡莲";
                }
                else
                {
                    string baseName = !string.IsNullOrEmpty(knownName) ? knownName : GetPlantName(pt);
                    if (!string.IsNullOrEmpty(knownName)) NameCache[id] = knownName;
                    entry.Name = isCustom ? ("[二创] " + baseName) : baseName;
                    if (isCustom) entry.EnumName = "CustomPlant_二创_" + baseName + "_" + id;
                }
                map[key] = entry;
            }
            return entry;
        }

        public static void JumpAndLocatePlant(PlantType pt, int lilyDyeType = 0)
        {
            GardenUI ui = GardenUI.Instance;
            GardenUnifiedData data = GardenUI.Data;
            if (ui == null || data == null || data.allPlants == null) return;
            if (ui.inStore)
            {
                GardenPlusUI.ShowToast("请先退出商店再定位植物");
                return;
            }

            List<GardenPlantData> matches = new List<GardenPlantData>();
            for (int i = 0; i < data.allPlants.Count; i++)
            {
                GardenPlantData pd = data.allPlants[i];
                if (pd == null || pd.thePlantType != pt || pd.page < 0 || pd.page >= 64) continue;
                if ((int)pt == PlantBugFixPatches.PlantIdLilyPad)
                {
                    int actualDye = GardenMetaStore.GetLilyDye(pd.page, pd.thePlantColumn, pd.thePlantRow);
                    if (actualDye != lilyDyeType) continue;
                }
                matches.Add(pd);
            }

            if (matches.Count == 0)
            {
                GardenPlusUI.ShowToast("该植物目前在临时仓库中，不在花园页面上");
                return;
            }

            string cycleKey = MakeCatalogKey((int)pt, lilyDyeType);
            int idx = 0;
            if (JumpCycleIndex.TryGetValue(cycleKey, out idx))
                idx = (idx + 1) % matches.Count;
            else
                idx = 0;
            JumpCycleIndex[cycleKey] = idx;

            GardenPlantData target = matches[idx];
            if (ui.currentPage != target.page)
            {
                PageAndWarehouseManager.NavigateToPage(ui, target.page, false);
            }

            GardenPlant live = GloveAndInteractionPatches.FindPlantAtBox(ui, target.thePlantColumn, target.thePlantRow);
            if (live != null)
            {
                GloveAndInteractionPatches.HighlightPlant(live, 2.5f);
            }

            string pageName = GardenMetaStore.GetPageName(target.page);
            string pLabel = string.IsNullOrEmpty(pageName)
                ? string.Format("第 {0} 页", target.page + 1)
                : string.Format("第 {0} 页({1})", target.page + 1, pageName);
            GardenPlusUI.ShowToast(string.Format("已定位 [{0}] → {1} ({2}行{3}列) [{4}/{5}]",
                GetPlantDisplayName(pt, lilyDyeType), pLabel, target.thePlantRow + 1, target.thePlantColumn + 1, idx + 1, matches.Count));
        }

        public static string GetEntryKey(PlantCatalogEntry entry)
        {
            if (entry == null) return "";
            return MakeCatalogKey(entry.TypeId, entry.LilyDyeType);
        }

        public static long GetCurrentCoins()
        {
            try
            {
                return GameAPP.theMoneyCount;
            }
            catch
            {
                return 0L;
            }
        }

        public static int GetExchangePrice(PlantCatalogEntry entry)
        {
            int normal = Plugin.ExchangePriceNormal != null ? Math.Max(0, Plugin.ExchangePriceNormal.Value) : 3000;
            int fusion = Plugin.ExchangePriceFusion != null ? Math.Max(0, Plugin.ExchangePriceFusion.Value) : 6000;
            int ultimate = Plugin.ExchangePriceUltimate != null ? Math.Max(0, Plugin.ExchangePriceUltimate.Value) : 12000;

            if (entry == null) return fusion;
            if (entry.LilyDyeType > 0 || entry.InStorePool || entry.TypeId < 200)
                return normal;
            if (entry.IsCustomPlant || PlantBugFixPatches.IsCursePlantId(entry.TypeId))
                return fusion;

            if (entry.TypeId >= 900 && entry.TypeId < 1000)
                return ultimate;

            try
            {
                PlantInfo info = AlmanacDataLoader.GetPlantData(entry.Type);
                if (info != null && !string.IsNullOrEmpty(info.cost))
                {
                    Match m = Regex.Match(info.cost, @"\d+");
                    int sunCost;
                    if (m.Success && int.TryParse(m.Value, out sunCost) && sunCost >= 500)
                        return ultimate;
                }
            }
            catch { }

            return fusion;
        }

        public static bool ExchangePlantWithCoins(PlantCatalogEntry entry, out string message)
        {
            bool mature = Plugin.ExchangeMatureByDefault == null || Plugin.ExchangeMatureByDefault.Value;
            return ExchangePlantWithCoins(entry, mature, out message);
        }

        public static bool ExchangePlantWithCoins(PlantCatalogEntry entry, bool mature, out string message)
        {
            message = "";
            if (Plugin.EnableCatalogExchange == null || !Plugin.EnableCatalogExchange.Value)
            {
                message = "金币兑换未开启（可在 BepInEx/config/com.custom.zengardenplus.cfg 开启）";
                return false;
            }
            if (entry == null)
            {
                message = "无效的植物条目";
                return false;
            }

            GardenUI ui = GardenUI.Instance;
            GardenUnifiedData data = GardenUI.Data;
            if (ui == null || data == null)
            {
                message = "未处于禅境花园中";
                return false;
            }

            bool onlyMissing = Plugin.ExchangeOnlyMissing == null || Plugin.ExchangeOnlyMissing.Value;
            if (onlyMissing && entry.TotalCount > 0)
            {
                message = "该植物已收集（如需重复兑换可将配置 ExchangeOnlyMissing 设为 false）";
                return false;
            }

            int price = GetExchangePrice(entry);
            long curCoins = GetCurrentCoins();
            if (curCoins < price)
            {
                message = string.Format("普通金币不足：需要 {0}，当前仅有 {1}", price, curCoins);
                return false;
            }

            try
            {
                StoredPlantRecord rec = new StoredPlantRecord();
                rec.PlantTypeId = entry.TypeId;
                if (mature)
                {
                    rec.GrowStage = 2;
                    rec.WaterLevel = 0;
                    rec.Love = 100;
                    rec.NextTime = 0;
                    rec.NeedTool = 1;
                }
                else
                {
                    GardenPlantData fresh = new GardenPlantData(0, 0, entry.Type, 0);
                    rec.GrowStage = fresh.growStage;
                    rec.WaterLevel = fresh.waterLevel;
                    rec.Love = fresh.love;
                    rec.NextTime = fresh.nextTime;
                    rec.NeedTool = (int)fresh.needTool;
                }
                rec.OrigPage = ui.currentPage;
                rec.OrigColumn = 0;
                rec.OrigRow = 0;
                rec.LilyDyeType = entry.LilyDyeType;

                long newCoins = curCoins - price;
                GameAPP.theMoneyCount = newCoins;
                try
                {
                    if (SaveInfo.Instance != null)
                        SaveInfo.Instance.SavePlayerData();
                }
                catch { }

                GardenMetaStore.Data.WarehousePlants.Add(rec);
                GardenMetaStore.Save();

                try { GameAPP.PlaySound(114, 0.5f, 1f); } catch { }

                string disp = GetPlantDisplayName(entry.Type, entry.LilyDyeType);
                string stageLabel = mature ? "完全成熟体" : "幼年体";
                message = string.Format("已花费 {0} 金币兑换 [{1}]({2}) 并存入临时仓库（剩余金币 {3}）", price, disp, stageLabel, newCoins);
                return true;
            }
            catch (Exception ex)
            {
                message = "兑换失败: " + ex.Message;
                return false;
            }
        }
    }
}
