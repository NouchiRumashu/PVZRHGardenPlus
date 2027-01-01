using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;
using ZenGarden;

namespace ZenGardenPlus
{
    public static class GloveAndInteractionPatches
    {
        public static bool StorePickMode = false;
        public static StoredPlantRecord PendingPlaceRecord = null;
        public static GameObject PendingPlaceFollow = null;
        public static GameObject PendingPlacePreview = null;

        private static GardenTool _cachedGloveTool = null;
        private static bool _suppressNextAutoRePickup = false;
        private static int _moveOldPage = -1;
        private static int _moveOldCol = -1;
        private static int _moveOldRow = -1;
        private static bool _moveHandledBySwap = false;

        // 定位闪烁效果
        private static GardenPlant _highlightTarget = null;
        private static float _highlightTimer = 0f;

        public static void HighlightPlant(GardenPlant plant, float seconds)
        {
            _highlightTarget = plant;
            _highlightTimer = seconds;
        }

        public static GardenTool FindGloveTool(GardenUI ui)
        {
            if (_cachedGloveTool != null) return _cachedGloveTool;
            try
            {
                GardenTool[] tools = UnityEngine.Object.FindObjectsOfType<GardenTool>();
                if (tools != null)
                {
                    for (int i = 0; i < tools.Length; i++)
                    {
                        if (tools[i] != null && tools[i].type == GardenToolType.Glove)
                        {
                            _cachedGloveTool = tools[i];
                            return _cachedGloveTool;
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        public static void StartWarehousePlace(StoredPlantRecord rec)
        {
            GardenUI ui = GardenUI.Instance;
            if (ui == null || rec == null) return;
            if (ui.inStore)
            {
                GardenPlusUI.ShowToast("请先退出商店再摆放临时仓库中的植物");
                return;
            }
            StorePickMode = false;
            CleanupGloveAndPreviews(ui);
            if (ui.toolOnMouse != null)
            {
                try { ui.toolOnMouse.PutDown(); } catch { }
                ui.toolOnMouse = null;
            }
            PendingPlaceRecord = rec;
            CreateWarehousePreviews(ui, rec);
            GardenPlusUI.ShowToast(string.Format("已取出 [{0}]：可自由翻页，左键点击空位摆放，右键取消",
                PlantCatalogHelper.GetPlantDisplayName((PlantType)rec.PlantTypeId, rec.LilyDyeType, rec.VariantForm)));
        }

        public static void CancelWarehousePlace()
        {
            PendingPlaceRecord = null;
            if (PendingPlaceFollow != null)
            {
                UnityEngine.Object.Destroy(PendingPlaceFollow);
                PendingPlaceFollow = null;
            }
            if (PendingPlacePreview != null)
            {
                UnityEngine.Object.Destroy(PendingPlacePreview);
                PendingPlacePreview = null;
            }
        }

        private static void CreateWarehousePreviews(GardenUI ui, StoredPlantRecord rec)
        {
            CancelWarehousePlace();
            PendingPlaceRecord = rec;
            try
            {
                PlantType pt = (PlantType)rec.PlantTypeId;
                Transform parent = ui.background != null ? ui.background.transform : ui.transform;
                PlantBugFixPatches.PendingPreviewLilyDye = rec.LilyDyeType;
                PlantBugFixPatches.PendingPreviewMagicSnowForm = rec.VariantForm;
                GardenPlant follow = CreatePlant.SetPlantInGarden(0, 0, pt, parent, true, true, false);
                PlantBugFixPatches.PendingPreviewLilyDye = rec.LilyDyeType;
                PlantBugFixPatches.PendingPreviewMagicSnowForm = rec.VariantForm;
                GardenPlant preview = CreatePlant.SetPlantInGarden(0, 0, pt, parent, true, true, false);
                PlantBugFixPatches.PendingPreviewLilyDye = 0;
                PlantBugFixPatches.PendingPreviewMagicSnowForm = 0;

                if (follow != null)
                {
                    follow.data = BuildPlantDataFromRecord(rec, ui.currentPage, 0, 0);
                    follow.SetColor(1f, 1f, 1f, 0.85f);
                    PendingPlaceFollow = follow.gameObject;
                }
                if (preview != null)
                {
                    preview.data = BuildPlantDataFromRecord(rec, ui.currentPage, 0, 0);
                    preview.SetColor(0.7f, 1f, 0.7f, 0.5f);
                    preview.transform.position = new Vector3(100f, 0f, 0f);
                    PendingPlacePreview = preview.gameObject;
                }
            }
            catch (Exception ex)
            {
                PlantBugFixPatches.PendingPreviewLilyDye = 0;
                PlantBugFixPatches.PendingPreviewMagicSnowForm = 0;
                if (Plugin.LogSource != null)
                    Plugin.LogSource.LogWarning("[ZenGardenPlus] 生成临时仓库预览失败: " + ex.Message);
            }
        }

        public static GardenPlantData BuildPlantDataFromRecord(StoredPlantRecord rec, int page, int col, int row)
        {
            GardenPlantData d = new GardenPlantData(col, row, (PlantType)rec.PlantTypeId, page);
            d.growStage = rec.GrowStage;
            d.waterLevel = rec.WaterLevel;
            d.love = rec.Love;
            d.nextTime = rec.NextTime;
            d.needTool = (GardenToolType)rec.NeedTool;
            return d;
        }

        public static StoredPlantRecord BuildRecordFromPlantData(GardenPlantData d)
        {
            StoredPlantRecord rec = new StoredPlantRecord();
            rec.PlantTypeId = (int)d.thePlantType;
            rec.GrowStage = d.growStage;
            rec.WaterLevel = d.waterLevel;
            rec.Love = d.love;
            rec.NextTime = d.nextTime;
            rec.NeedTool = (int)d.needTool;
            rec.OrigPage = d.page;
            rec.OrigColumn = d.thePlantColumn;
            rec.OrigRow = d.thePlantRow;
            rec.LilyDyeType = GardenMetaStore.GetLilyDye(d.page, d.thePlantColumn, d.thePlantRow);
            rec.VariantForm = PlantBugFixPatches.IsMagicSnowPlantId(rec.PlantTypeId)
                ? GardenMetaStore.GetMagicSnowForm(d.page, d.thePlantColumn, d.thePlantRow)
                : 0;
            return rec;
        }

        public static bool StorePlantToWarehouse(GardenUI ui, GardenPlant plant, bool saveNow)
        {
            if (ui == null || plant == null || plant.data == null) return false;
            if (plant.onWheelBarrow) return false;
            GardenUnifiedData data = GardenUI.Data;
            if (data == null || data.allPlants == null) return false;

            GardenPlantData pd = plant.data;
            StoredPlantRecord rec = BuildRecordFromPlantData(pd);
            GardenMetaStore.Data.WarehousePlants.Add(rec);
            GardenMetaStore.SetLilyDye(pd.page, pd.thePlantColumn, pd.thePlantRow, 0);
            if (PlantBugFixPatches.IsMagicSnowPlantId((int)pd.thePlantType))
                GardenMetaStore.SetMagicSnowForm(pd.page, pd.thePlantColumn, pd.thePlantRow, 0);

            data.allPlants.Remove(pd);
            if (ui.gardenPlants != null) ui.gardenPlants.Remove(plant);
            if (ui.plantOnGlove == plant) CleanupGloveAndPreviews(ui);
            plant.Die();

            if (saveNow)
            {
                GardenMetaStore.Save();
                data.Save("移入临时仓库");
            }
            return true;
        }

        public static bool PlaceRecordAt(GardenUI ui, StoredPlantRecord rec, int page, int col, int row, bool saveNow)
        {
            if (ui == null || rec == null) return false;
            GardenUnifiedData data = GardenUI.Data;
            if (data == null || data.allPlants == null) return false;

            // 检查目标格是否为空
            for (int i = 0; i < data.allPlants.Count; i++)
            {
                GardenPlantData existing = data.allPlants[i];
                if (existing != null && existing.page == page && existing.thePlantColumn == col && existing.thePlantRow == row)
                    return false;
            }

            GardenPlantData pd = BuildPlantDataFromRecord(rec, page, col, row);
            data.allPlants.Add(pd);
            if (rec.LilyDyeType > 0)
                GardenMetaStore.SetLilyDye(page, col, row, rec.LilyDyeType);
            if (PlantBugFixPatches.IsMagicSnowPlantId(rec.PlantTypeId) && rec.VariantForm > 0)
                GardenMetaStore.SetMagicSnowForm(page, col, row, rec.VariantForm);

            GardenMetaStore.Data.WarehousePlants.Remove(rec);

            if (page == ui.currentPage && !ui.inStore)
            {
                GardenPlant gp = pd.CreatePlant(ui);
                if (gp != null && ui.gardenPlants != null)
                {
                    ui.gardenPlants.Add(gp);
                }
            }

            if (saveNow)
            {
                GardenMetaStore.Save();
                data.Save("从临时仓库摆放植物");
            }
            return true;
        }

        public static void CleanupGloveAndPreviews(GardenUI ui)
        {
            if (ui == null) return;
            try
            {
                if (ui.plantOnGlove != null)
                {
                    try { ui.plantOnGlove.SetColor(1f, 1f, 1f, 1f); } catch { }
                    ui.plantOnGlove = null;
                }
                if (ui.plantFollowMouse != null)
                {
                    UnityEngine.Object.Destroy(ui.plantFollowMouse);
                    ui.plantFollowMouse = null;
                }
                if (ui.plantPreview != null)
                {
                    UnityEngine.Object.Destroy(ui.plantPreview);
                    ui.plantPreview = null;
                }
            }
            catch { }
        }

        public static bool IsPointerBlockedByUI()
        {
            if (GardenPlusUI.IsPointerOverOurUI()) return true;
            try
            {
                EventSystem es = EventSystem.current;
                if (es == null) return false;
                PointerEventData ped = new PointerEventData(es);
                ped.position = new Vector2(Input.mousePosition.x, Input.mousePosition.y);
                Il2CppSystem.Collections.Generic.List<RaycastResult> results =
                    new Il2CppSystem.Collections.Generic.List<RaycastResult>();
                es.RaycastAll(ped, results);
                for (int i = 0; i < results.Count; i++)
                {
                    GameObject go = results[i].gameObject;
                    if (go == null) continue;
                    // 允许点击原版 GardenTool（它们既是 UI 又有 Collider2D）
                    if (go.GetComponentInParent<GardenTool>() != null) continue;
                    // 拦截按钮、输入框、滑块等真正可交互 UI，防止穿透到花园格子
                    if (go.GetComponentInParent<Button>() != null ||
                        go.GetComponentInParent<InputField>() != null ||
                        go.GetComponentInParent<ScrollRect>() != null ||
                        go.GetComponentInParent<Scrollbar>() != null)
                    {
                        return true;
                    }
                }
            }
            catch { }
            return false;
        }

        public static GardenBox RaycastBoxUnderMouse()
        {
            Camera cam = Camera.main;
            if (cam == null) return null;
            Vector3 wp = cam.ScreenToWorldPoint(Input.mousePosition);
            RaycastHit2D[] hits = Physics2D.RaycastAll(new Vector2(wp.x, wp.y), Vector2.zero);
            if (hits == null) return null;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D c = hits[i].collider;
                if (c == null) continue;
                GardenBox box = c.GetComponent<GardenBox>();
                if (box != null) return box;
            }
            return null;
        }

        public static GardenPlant FindPlantAtBox(GardenUI ui, int col, int row)
        {
            if (ui == null || ui.gardenPlants == null) return null;
            for (int i = 0; i < ui.gardenPlants.Count; i++)
            {
                GardenPlant p = ui.gardenPlants[i];
                if (p != null && p.data != null && !p.onWheelBarrow &&
                    p.data.thePlantColumn == col && p.data.thePlantRow == row)
                {
                    return p;
                }
            }
            return null;
        }

        public static void TickUpdate()
        {
            GardenUI ui = GardenUI.Instance;
            if (ui == null)
            {
                _cachedGloveTool = null;
                StorePickMode = false;
                CancelWarehousePlace();
                return;
            }

            // 闪烁定位动画
            if (_highlightTarget != null && _highlightTimer > 0f)
            {
                _highlightTimer -= Time.unscaledDeltaTime;
                try
                {
                    float pulse = 1.0f + 0.65f * Mathf.Abs(Mathf.Sin(_highlightTimer * 8f));
                    _highlightTarget.SetBrightness(pulse);
                }
                catch { _highlightTarget = null; }
                if (_highlightTimer <= 0f && _highlightTarget != null)
                {
                    try { _highlightTarget.SetBrightness(1f); } catch { }
                    _highlightTarget = null;
                }
            }

            // 精确实时更新 currentBox（解决原版离格不清空、50Hz 滞后问题）
            bool overUI = IsPointerBlockedByUI();
            if (overUI)
            {
                ui.currentBox = null;
            }
            else
            {
                ui.currentBox = RaycastBoxUnderMouse();
            }

            // 处理“从临时仓库取出摆放”预览与点击
            if (PendingPlaceRecord != null)
            {
                UpdateWarehousePlacement(ui, overUI);
                return;
            }

            // 处理“点选入库”模式
            if (StorePickMode)
            {
                UpdateStorePickMode(ui, overUI);
                return;
            }
        }

        private static void UpdateWarehousePlacement(GardenUI ui, bool overUI)
        {
            Camera cam = Camera.main;
            if (cam != null && PendingPlaceFollow != null)
            {
                Vector3 wp = cam.ScreenToWorldPoint(Input.mousePosition);
                PendingPlaceFollow.transform.position = new Vector3(wp.x, wp.y, 0f);
            }

            if (PendingPlacePreview != null)
            {
                if (!overUI && !ui.inStore && ui.currentBox != null &&
                    FindPlantAtBox(ui, ui.currentBox.column, ui.currentBox.row) == null)
                {
                    PendingPlacePreview.transform.position = ui.currentBox.transform.position;
                }
                else
                {
                    PendingPlacePreview.transform.position = new Vector3(100f, 0f, 0f);
                }
            }

            if (Input.GetMouseButtonDown(1))
            {
                CancelWarehousePlace();
                GardenPlusUI.ShowToast("已取消摆放，植物仍保留在临时仓库");
                return;
            }

            if (!overUI && Input.GetMouseButtonDown(0))
            {
                if (ui.inStore)
                {
                    GardenPlusUI.ShowToast("请先退出商店再摆放");
                    return;
                }
                if (ui.currentBox == null) return;
                GardenPlant occupied = FindPlantAtBox(ui, ui.currentBox.column, ui.currentBox.row);
                if (occupied != null)
                {
                    GardenPlusUI.ShowToast("该格子已有植物，请点击空花盆位");
                    return;
                }
                StoredPlantRecord rec = PendingPlaceRecord;
                CancelWarehousePlace();
                if (PlaceRecordAt(ui, rec, ui.currentPage, ui.currentBox.column, ui.currentBox.row, true))
                {
                    try { GameAPP.PlaySound(114, 0.5f, 1f); } catch { }
                    GardenPlusUI.MarkDirty();
                    GardenPlusUI.ShowToast("摆放成功");
                }
            }
        }

        private static void UpdateStorePickMode(GardenUI ui, bool overUI)
        {
            if (Input.GetMouseButtonDown(1))
            {
                StorePickMode = false;
                GardenPlusUI.MarkDirty();
                GardenPlusUI.ShowToast("已退出点选入库模式");
                return;
            }

            if (!overUI && !ui.inStore && ui.currentBox != null)
            {
                GardenPlant hovered = FindPlantAtBox(ui, ui.currentBox.column, ui.currentBox.row);
                if (hovered != null)
                {
                    try { hovered.SetBrightness(1.35f); } catch { }
                }

                if (Input.GetMouseButtonDown(0) && hovered != null)
                {
                    int hId = (int)hovered.data.thePlantType;
                    string name = PlantCatalogHelper.GetPlantDisplayName(
                        hovered.data.thePlantType,
                        GardenMetaStore.GetLilyDye(hovered.data.page, hovered.data.thePlantColumn, hovered.data.thePlantRow),
                        PlantBugFixPatches.IsMagicSnowPlantId(hId)
                            ? GardenMetaStore.GetMagicSnowForm(hovered.data.page, hovered.data.thePlantColumn, hovered.data.thePlantRow)
                            : 0);
                    if (StorePlantToWarehouse(ui, hovered, true))
                    {
                        try { GameAPP.PlaySound(114, 0.5f, 1f); } catch { }
                        GardenPlusUI.MarkDirty();
                        GardenPlusUI.ShowToast("已收进临时仓库: " + name);
                    }
                }
            }
        }

        // =================== 拦截底层 BoxCollider2D 按钮鼠标穿透 ===================

        private static bool ShouldBlockWorldMouseForOurUI()
        {
            return GardenUI.Instance != null && GardenPlusUI.IsPointerOverOurUI();
        }

        [HarmonyPatch(typeof(UIButton), "OnMouseEnter")]
        [HarmonyPrefix]
        public static bool UIButtonOnMouseEnterPrefix()
        {
            return !ShouldBlockWorldMouseForOurUI();
        }

        [HarmonyPatch(typeof(UIButton), "OnMouseDown")]
        [HarmonyPrefix]
        public static bool UIButtonOnMouseDownPrefix()
        {
            return !ShouldBlockWorldMouseForOurUI();
        }

        [HarmonyPatch(typeof(UIButton), "OnMouseUp")]
        [HarmonyPrefix]
        public static bool UIButtonOnMouseUpPrefix()
        {
            return !ShouldBlockWorldMouseForOurUI();
        }

        [HarmonyPatch(typeof(UIButton), "OnMouseUpAsButton")]
        [HarmonyPrefix]
        public static bool UIButtonOnMouseUpAsButtonPrefix()
        {
            return !ShouldBlockWorldMouseForOurUI();
        }

        [HarmonyPatch(typeof(UIBtn), "OnMouseEnter")]
        [HarmonyPrefix]
        public static bool UIBtnOnMouseEnterPrefix()
        {
            return !ShouldBlockWorldMouseForOurUI();
        }

        [HarmonyPatch(typeof(UIBtn), "OnMouseDown")]
        [HarmonyPrefix]
        public static bool UIBtnOnMouseDownPrefix()
        {
            return !ShouldBlockWorldMouseForOurUI();
        }

        [HarmonyPatch(typeof(UIBtn), "OnMouseUpAsButton")]
        [HarmonyPrefix]
        public static bool UIBtnOnMouseUpAsButtonPrefix()
        {
            return !ShouldBlockWorldMouseForOurUI();
        }

        [HarmonyPatch(typeof(GardenTool), "OnMouseEnter")]
        [HarmonyPrefix]
        public static bool GardenToolOnMouseEnterPrefix()
        {
            return !ShouldBlockWorldMouseForOurUI();
        }

        // 输入框聚焦时拦截原版花园工具的数字键 1~8 快捷键，防止命名/搜索时误触工具
        [HarmonyPatch(typeof(GardenTool), "InputUpdate")]
        [HarmonyPrefix]
        public static bool GardenToolInputUpdatePrefix()
        {
            return !GardenPlusUI.IsTypingInInputField();
        }

        // =================== Harmony Patches ===================

        [HarmonyPatch(typeof(GardenUI), "MouseUpdate")]
        [HarmonyPrefix]
        public static bool MouseUpdatePrefix(GardenUI __instance)
        {
            // 若正在使用临时仓库摆放或点选入库，完全接管鼠标输入
            if (PendingPlaceRecord != null || StorePickMode)
                return false;

            // 鼠标在可交互 UI 或花园助手面板上时，同帧清空 currentBox 并拦截左键防止穿透误放/误融合
            if (IsPointerBlockedByUI())
            {
                __instance.currentBox = null;
                return false;
            }

            // 右键精细化：如果正在拿植物（plantOnGlove != null），右键先放回植物，并保持手套（或再次右键放下手套）
            if (Input.GetMouseButtonDown(1) && __instance.plantOnGlove != null)
            {
                CleanupGloveAndPreviews(__instance);
                if (GardenMetaStore.Data.ContinuousGlove)
                {
                    GardenTool glove = FindGloveTool(__instance);
                    if (glove != null && __instance.toolOnMouse == null && !__instance.inStore)
                    {
                        try { glove.PickUp(); } catch { }
                    }
                }
                return false;
            }

            return true;
        }

        [HarmonyPatch(typeof(GardenUI), "FixedUpdate")]
        [HarmonyPostfix]
        public static void FixedUpdatePostfix(GardenUI __instance)
        {
            if (IsPointerBlockedByUI())
            {
                __instance.currentBox = null;
                return;
            }
            GardenBox box = RaycastBoxUnderMouse();
            if (box == null)
            {
                __instance.currentBox = null;
            }
        }

        [HarmonyPatch(typeof(GardenUI), "MovePlant")]
        [HarmonyPrefix]
        public static bool MovePlantPrefix(GardenUI __instance, GardenPlant plant, bool glove)
        {
            _moveHandledBySwap = false;
            if (plant == null || plant.data == null) return false;

            // 修复：商店内严禁放下植物（防叠种）
            if (__instance.inStore)
            {
                GardenPlusUI.ShowToast("请先退出商店再放置植物");
                return false;
            }

            if (__instance.currentBox == null) return false;

            _moveOldPage = plant.data.page;
            _moveOldCol = plant.data.thePlantColumn;
            _moveOldRow = plant.data.thePlantRow;

            int targetCol = __instance.currentBox.column;
            int targetRow = __instance.currentBox.row;

            GardenPlant targetPlant = FindPlantAtBox(__instance, targetCol, targetRow);
            if (targetPlant != null && targetPlant != plant)
            {
                bool shiftHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

                // Shift + 拖到睡莲（或睡莲拖到对应植物）→ 触发染色睡莲染色！
                if (shiftHeld && PlantBugFixPatches.TryDyeLilyByDrag(__instance, targetPlant, plant, glove))
                {
                    _moveHandledBySwap = true;
                    CleanupGloveAndPreviews(__instance);
                    TryRePickupGlove(__instance, glove);
                    GardenPlusUI.MarkDirty();
                    return false;
                }

                // 手套模式：默认直接互换位置（按住 Shift 才走原版融合）
                if (glove && GardenMetaStore.Data.SwapOnDrop && !shiftHeld)
                {
                    PerformSwapPlants(__instance, plant, targetPlant);
                    _moveHandledBySwap = true;
                    TryRePickupGlove(__instance, true);
                    GardenPlusUI.MarkDirty();
                    return false;
                }
            }

            return true;
        }

        [HarmonyPatch(typeof(GardenUI), "MovePlant")]
        [HarmonyPostfix]
        public static void MovePlantPostfix(GardenUI __instance, GardenPlant plant, bool glove)
        {
            if (_moveHandledBySwap) return;
            try
            {
                // 确保销毁后立刻置空，避免同帧 MouseToolUpdate 残影
                if (__instance.plantOnGlove == null)
                {
                    __instance.plantFollowMouse = null;
                    __instance.plantPreview = null;
                }

                if (plant != null && plant.data != null)
                {
                    GardenMetaStore.MoveLilyDye(
                        _moveOldPage, _moveOldCol, _moveOldRow,
                        plant.data.page, plant.data.thePlantColumn, plant.data.thePlantRow);
                    GardenMetaStore.MoveMagicSnowForm(
                        _moveOldPage, _moveOldCol, _moveOldRow,
                        plant.data.page, plant.data.thePlantColumn, plant.data.thePlantRow);
                }

                TryRePickupGlove(__instance, glove);
                GardenPlusUI.MarkDirty();
            }
            catch { }
        }

        private static void PerformSwapPlants(GardenUI ui, GardenPlant a, GardenPlant b)
        {
            GardenPlantData da = a.data;
            GardenPlantData db = b.data;

            int colA = da.thePlantColumn, rowA = da.thePlantRow, pageA = da.page;
            int colB = db.thePlantColumn, rowB = db.thePlantRow, pageB = db.page;

            Vector3 posA = a.transform.position;
            Vector3 posB = b.transform.position;

            // 保持各自 axis 相对格子的偏移量，确保水生/陆生互换也精准居中
            GardenBox boxA = FindBox(ui, colA, rowA);
            GardenBox boxB = FindBox(ui, colB, rowB);
            if (boxA != null && boxB != null)
            {
                Vector3 offA = posA - boxA.transform.position;
                Vector3 offB = posB - boxB.transform.position;
                a.transform.position = boxB.transform.position + offA;
                b.transform.position = boxA.transform.position + offB;
            }
            else
            {
                a.transform.position = posB;
                b.transform.position = posA;
            }

            da.thePlantColumn = colB; da.thePlantRow = rowB;
            db.thePlantColumn = colA; db.thePlantRow = rowA;

            ApplySortingOrder(a);
            ApplySortingOrder(b);

            try { a.SetColor(1f, 1f, 1f, 1f); } catch { }
            try { b.SetColor(1f, 1f, 1f, 1f); } catch { }

            GardenMetaStore.SwapLilyDye(pageA, colA, rowA, pageB, colB, rowB);
            GardenMetaStore.SwapMagicSnowForm(pageA, colA, rowA, pageB, colB, rowB);
            CleanupGloveAndPreviews(ui);

            try { GameAPP.PlaySound(114, 0.5f, 1f); } catch { }
            if (GardenUI.Data != null) GardenUI.Data.Save("交换植物位置");
        }

        private static GardenBox FindBox(GardenUI ui, int col, int row)
        {
            if (ui == null || ui.gardenBoxes == null) return null;
            for (int i = 0; i < ui.gardenBoxes.Count; i++)
            {
                GardenBox b = ui.gardenBoxes[i];
                if (b != null && b.column == col && b.row == row) return b;
            }
            return null;
        }

        private static void ApplySortingOrder(GardenPlant p)
        {
            if (p == null || p.sortingGroup == null || p.data == null) return;
            p.sortingGroup.sortingLayerName = string.Format("plant{0}", p.data.thePlantRow);
            p.sortingGroup.sortingOrder = 10 - p.data.thePlantColumn;
        }

        private static void TryRePickupGlove(GardenUI ui, bool wasGlove)
        {
            if (!wasGlove || _suppressNextAutoRePickup) return;
            if (!GardenMetaStore.Data.ContinuousGlove) return;
            if (ui == null || ui.inStore || ui.plantOnGlove != null || ui.toolOnMouse != null) return;
            GardenTool glove = FindGloveTool(ui);
            if (glove != null)
            {
                try { glove.PickUp(); } catch { }
            }
        }

        [HarmonyPatch(typeof(GardenUI), "TryMixPlant")]
        [HarmonyPostfix]
        public static void TryMixPlantPostfix(GardenUI __instance)
        {
            // 修复原版手推车融合后 plantOnWheel 与 toolOnMouse 未清理的 Bug
            try
            {
                if (__instance.plantOnGlove == null)
                {
                    __instance.plantFollowMouse = null;
                    __instance.plantPreview = null;
                }
                if (__instance.plantOnWheel == null && __instance.toolOnMouse != null &&
                    __instance.toolOnMouse.type == GardenToolType.WheelBarrow)
                {
                    __instance.toolOnMouse.PutDown();
                    __instance.toolOnMouse = null;
                }
                GardenPlusUI.MarkDirty();
            }
            catch { }
        }

        [HarmonyPatch(typeof(GardenUI), "EnterPage")]
        [HarmonyPrefix]
        public static void EnterPagePrefix(GardenUI __instance)
        {
            CleanupGloveAndPreviews(__instance);
        }

        [HarmonyPatch(typeof(GardenUI), "EnterNextPage")]
        [HarmonyPrefix]
        public static void EnterNextPagePrefix(GardenUI __instance)
        {
            CleanupGloveAndPreviews(__instance);
        }

        [HarmonyPatch(typeof(GardenUI), "EnterLastPage")]
        [HarmonyPrefix]
        public static void EnterLastPagePrefix(GardenUI __instance)
        {
            CleanupGloveAndPreviews(__instance);
        }

        [HarmonyPatch(typeof(GardenUI), "EnterStore")]
        [HarmonyPrefix]
        public static void EnterStorePrefix(GardenUI __instance)
        {
            PageHookPatches.HidePageSubTitle(__instance);
            StorePickMode = false;
            CancelWarehousePlace();
            CleanupGloveAndPreviews(__instance);
            // 修复：禁止携工具进商店刷币
            if (__instance.toolOnMouse != null && __instance.toolOnMouse.type != GardenToolType.WheelBarrow)
            {
                try { __instance.toolOnMouse.PutDown(); } catch { }
                __instance.toolOnMouse = null;
            }
        }

        [HarmonyPatch(typeof(GardenUI), "OnDestroy")]
        [HarmonyPrefix]
        public static void OnDestroyPrefix(GardenUI __instance)
        {
            _suppressNextAutoRePickup = false;
            _cachedGloveTool = null;
            StorePickMode = false;
            CancelWarehousePlace();
            CleanupGloveAndPreviews(__instance);
            GardenPlusUI.OnGardenClosed();
        }
    }
}
