using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;
using ZenGarden;

namespace ZenGardenPlus
{
    public static class PlantBugFixPatches
    {
        public const int PlantIdLilyPad = 12;
        public const int PlantIdHolographicPlant = 217;
        public const int PlantIdApple = 223;
        public const int PlantIdUltimateTallNut = 913;
        public const int PlantIdTreasureMine = 1296;
        public const int PlantIdFireMine = 1422;
        public const float HolographicAlpha = 0.6f;

        // 原版 SetPlantInGarden 仅硬编码了早期 4/1007/1009/1231/1232/1240 出土，
        // 遗漏了焰光土豆雷 (1422) 等后续新增土豆雷；统一补齐检查其 armed / idle2 出土态。
        private static readonly HashSet<int> ExtraMinePlantIds = new HashSet<int>
        {
            983,  // DeathMine
            1162, // CherryMine
            1163, // JalaMine
            1233, // KelpMine_water
            1296, // TreasureMine (原版无常驻出土态，仅一次 rise 挖宝动画后自动缩回)
            1339, // SeaMine_land
            1340, // SeaMine_water
            1364, // PotatoDoom
            1401, // IceMine
            1422, // FireMine (焰光土豆雷)
            1426  // BloverMine
        };

        private static readonly HashSet<int> LoggedMineFallbackIds = new HashSet<int>();

        private const string HoloRootName = "HolographicRoot";
        private static bool _buildingHoloVisual = false;

        // 用于临时仓库取出染色睡莲生成预览时传递染色类型
        public static int PendingPreviewLilyDye = 0;

        // 官方 8 种染色睡莲贴图路径（对应 LilyPad::ChangeSprite 源码）
        public static readonly int[] LilyDyeOrder = new int[] { 0, 1, 3, 7, 11, 13, 14, 16, 17 };

        private static readonly Dictionary<int, string> LilyDyeSpritePaths = new Dictionary<int, string>
        {
            { 1,  "Plants/LilyPad/Lily_Sun" },
            { 3,  "Plants/LilyPad/Lily_Wallnut" },
            { 7,  "Plants/LilyPad/Lily_Fume" },
            { 11, "Plants/LilyPad/Lily_DoomShroom" },
            { 13, "Plants/LilyPad/Lily_Squash" },
            { 14, "Plants/LilyPad/Lily_Three" },
            { 16, "Plants/LilyPad/Lily_Jalapeno" },
            { 17, "Plants/LilyPad/Lily_TorchWood" }
        };

        private static readonly Dictionary<int, string> LilyDyeLabels = new Dictionary<int, string>
        {
            { 0,  "原版绿" },
            { 1,  "向日葵" },
            { 3,  "坚果" },
            { 7,  "大喷菇" },
            { 11, "毁灭菇" },
            { 13, "窝瓜" },
            { 14, "三线" },
            { 16, "辣椒" },
            { 17, "火炬" }
        };

        private static readonly Dictionary<int, Sprite> SpriteCache = new Dictionary<int, Sprite>();
        private static Sprite _defaultLilySprite = null;

        public static bool IsValidLilyDyeType(int typeId)
        {
            return typeId == 0 || LilyDyeSpritePaths.ContainsKey(typeId);
        }

        public static string GetLilyDyeLabel(int dyeType)
        {
            string label;
            if (LilyDyeLabels.TryGetValue(dyeType, out label)) return label;
            return "染色#" + dyeType;
        }

        public static Sprite GetLilySprite(int dyeType)
        {
            if (dyeType <= 0)
            {
                if (_defaultLilySprite == null)
                {
                    try { _defaultLilySprite = Resources.Load<Sprite>("Plants/LilyPad/LilyPad_body"); } catch { }
                }
                return _defaultLilySprite;
            }

            Sprite sp;
            if (SpriteCache.TryGetValue(dyeType, out sp) && sp != null)
                return sp;

            string path;
            if (LilyDyeSpritePaths.TryGetValue(dyeType, out path))
            {
                try
                {
                    sp = Resources.Load<Sprite>(path);
                    if (sp != null)
                    {
                        SpriteCache[dyeType] = sp;
                        return sp;
                    }
                }
                catch { }
            }
            return null;
        }

        // =================== 1. 平安果白块修复 (Apple = 223) ===================

        [HarmonyPatch(typeof(Apple), "Start")]
        [HarmonyPrefix]
        public static bool AppleStartPrefix(Apple __instance)
        {
            // 根因：SetPlantInGarden 虽隐藏了 shield，但使用延帧 Destroy(plant)，
            // 导致同帧 Apple.Start() 仍会执行并把 shield.gameObject.SetActive(true) 重新打开，
            // 而 Apple.FixedUpdate 不再运行，shield 变成纯白方块盖住平安果。
            try
            {
                if (__instance != null)
                {
                    if (__instance.GetComponentInParent<GardenPlant>() != null ||
                        (GardenUI.Instance != null && Board.Instance == null))
                    {
                        if (__instance.shield != null)
                        {
                            __instance.shield.gameObject.SetActive(false);
                            __instance.shield.enabled = false;
                        }
                        __instance.enabled = false;
                        return false;
                    }
                }
            }
            catch { }
            return true;
        }

        public static void FixAppleWhiteBlock(GardenPlant gp)
        {
            if (gp == null || gp.plantObject == null) return;
            try
            {
                Apple[] apples = gp.plantObject.GetComponentsInChildren<Apple>(true);
                if (apples != null)
                {
                    for (int i = 0; i < apples.Length; i++)
                    {
                        Apple ap = apples[i];
                        if (ap == null) continue;
                        ap.enabled = false;
                        if (ap.shield != null)
                        {
                            ap.shield.enabled = false;
                            ap.shield.gameObject.SetActive(false);
                            if (gp.spriteRenderers != null)
                                gp.spriteRenderers.Remove(ap.shield);
                        }
                    }
                }

                // 兜底：若 Apple 组件已被 Destroy，按名称/材质排查残留的护盾白块 SpriteRenderer
                SpriteRenderer[] srs = gp.plantObject.GetComponentsInChildren<SpriteRenderer>(true);
                if (srs != null)
                {
                    for (int i = 0; i < srs.Length; i++)
                    {
                        SpriteRenderer sr = srs[i];
                        if (sr == null) continue;
                        string n = sr.gameObject.name;
                        bool looksLikeShield =
                            n.IndexOf("shield", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            n.IndexOf("mask", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            n.IndexOf("glow", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            n.IndexOf("aura", StringComparison.OrdinalIgnoreCase) >= 0;
                        if (looksLikeShield && n != "Glow")
                        {
                            sr.enabled = false;
                            sr.gameObject.SetActive(false);
                            if (gp.spriteRenderers != null)
                                gp.spriteRenderers.Remove(sr);
                        }
                    }
                }
            }
            catch { }
        }

        // =================== 2. 焰光土豆雷等新增雷出土修复 & 寻宝雷处理 ===================

        private static readonly string[] ArmedStateCandidates = new string[]
        {
            "armed", "idle2", "Armed", "Idle2", "ready", "Ready", "idle_armed"
        };

        public static void FixMineRise(GardenPlant gp, int plantId)
        {
            if (gp == null) return;
            try
            {
                Animator anim = gp.anim;
                if (anim == null && gp.plantObject != null)
                {
                    anim = gp.plantObject.GetComponentInChildren<Animator>(true);
                }
                if (anim == null) return;

                // 优先直接进入持久出土待机态（armed / idle2 等）
                for (int i = 0; i < ArmedStateCandidates.Length; i++)
                {
                    int hash = Animator.StringToHash(ArmedStateCandidates[i]);
                    if (anim.HasState(0, hash))
                    {
                        anim.Play(hash, 0, 0f);
                        anim.Update(0f);
                        return;
                    }
                }

                // 其次：扫描 RuntimeAnimatorController 中可能带有 armed / idle2 命名的片段
                try
                {
                    RuntimeAnimatorController rac = anim.runtimeAnimatorController;
                    if (rac != null && rac.animationClips != null)
                    {
                        var clips = rac.animationClips;
                        for (int i = 0; i < clips.Length; i++)
                        {
                            AnimationClip clip = clips[i];
                            if (clip == null || string.IsNullOrEmpty(clip.name)) continue;
                            string cn = clip.name;
                            if (cn.IndexOf("armed", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                cn.IndexOf("idle2", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                int h = Animator.StringToHash(cn);
                                if (anim.HasState(0, h))
                                {
                                    anim.Play(h, 0, 0f);
                                    anim.Update(0f);
                                    return;
                                }
                            }
                        }
                    }
                }
                catch { }

                // 兜底：若存在 rise 触发器则触发（例如 TreasureMine 仅有一段挖宝 rise 动画，播完自动回地下 idle）
                bool hasRise = false;
                try
                {
                    var ps = anim.parameters;
                    if (ps != null)
                    {
                        for (int i = 0; i < ps.Length; i++)
                        {
                            if (ps[i] != null && ps[i].name == "rise" && ps[i].type == AnimatorControllerParameterType.Trigger)
                            {
                                hasRise = true;
                                break;
                            }
                        }
                    }
                }
                catch { hasRise = true; }

                if (hasRise)
                {
                    anim.SetTrigger("rise");
                }

                if (plantId == PlantIdFireMine && !LoggedMineFallbackIds.Contains(plantId))
                {
                    LoggedMineFallbackIds.Add(plantId);
                    if (Plugin.LogSource != null)
                        Plugin.LogSource.LogInfo("[ZenGardenPlus] FireMine(1422) 已执行出土兜底 (hasRise=" + hasRise + ")");
                }
            }
            catch { }
        }

        // 禁用二创植物预制体上可能残留的第三方战斗脚本，避免无 Board 环境下产生空指针
        public static void SanitizeCustomPlantInGarden(GardenPlant gp, int plantId)
        {
            if (gp == null || gp.plantObject == null) return;
            if (!PlantCatalogHelper.IsCustomPlantId(plantId)) return;
            try
            {
                var mbs = gp.plantObject.GetComponentsInChildren<MonoBehaviour>(true);
                if (mbs == null) return;
                for (int i = 0; i < mbs.Length; i++)
                {
                    MonoBehaviour mb = mbs[i];
                    if (mb == null) continue;
                    string ns = mb.GetType().Namespace ?? "";
                    if (ns.StartsWith("UnityEngine", StringComparison.Ordinal) ||
                        ns.StartsWith("TMPro", StringComparison.Ordinal) ||
                        ns.StartsWith("Spine", StringComparison.Ordinal) ||
                        ns.StartsWith("ZenGarden", StringComparison.Ordinal))
                        continue;
                    if (mb is GardenPlant) continue;
                    mb.enabled = false;
                }
            }
            catch { }
        }

        // =================== 3. 染色睡莲花园显示与染色修复 (LilyPad = 12) ===================

        [HarmonyPatch(typeof(LilyPad), "Start")]
        [HarmonyPrefix]
        public static bool LilyPadStartPrefix(LilyPad __instance)
        {
            // 在花园中阻止战局 LilyPad.Start 触发 AdvantureConfig/DoomUpdate 等副作用
            try
            {
                if (__instance != null &&
                    (__instance.GetComponentInParent<GardenPlant>() != null ||
                     (GardenUI.Instance != null && Board.Instance == null)))
                {
                    __instance.enabled = false;
                    return false;
                }
            }
            catch { }
            return true;
        }

        public static SpriteRenderer FindLilyBodyRenderer(GardenPlant gp)
        {
            if (gp == null || gp.plantObject == null) return null;
            try
            {
                Transform head = gp.plantObject.transform;
                if (head.childCount > 0)
                {
                    Transform prefabRoot = head.GetChild(0);
                    if (prefabRoot != null && prefabRoot.childCount > 0)
                    {
                        SpriteRenderer first = prefabRoot.GetChild(0).GetComponent<SpriteRenderer>();
                        if (first != null && first.gameObject.name != "Shadow")
                            return first;
                    }
                    SpriteRenderer[] srs = prefabRoot.GetComponentsInChildren<SpriteRenderer>(true);
                    if (srs != null)
                    {
                        for (int i = 0; i < srs.Length; i++)
                        {
                            SpriteRenderer sr = srs[i];
                            if (sr == null) continue;
                            string n = sr.gameObject.name;
                            if (n == "Shadow" || n == "Glow") continue;
                            return sr;
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        public static void FixAndApplyLilyVisual(GardenPlant gp, int explicitDyeType)
        {
            if (gp == null || gp.plantObject == null) return;
            try
            {
                int dyeType = explicitDyeType;
                if (dyeType < 0 && gp.data != null)
                {
                    dyeType = GardenMetaStore.GetLilyDye(gp.data.page, gp.data.thePlantColumn, gp.data.thePlantRow);
                }

                // 确保睡莲整体可见且排序在水盆水面上方（不被水盆遮挡）
                Transform head = gp.plantObject.transform;
                if (head.childCount > 0)
                {
                    GameObject prefabObj = head.GetChild(0).gameObject;
                    if (!prefabObj.activeSelf) prefabObj.SetActive(true);
                    SortingGroup sg = prefabObj.GetComponent<SortingGroup>();
                    if (sg != null && sg.sortingOrder < 5)
                    {
                        sg.sortingOrder = 5;
                    }
                }

                SpriteRenderer bodySr = FindLilyBodyRenderer(gp);
                if (bodySr != null)
                {
                    if (!bodySr.gameObject.activeSelf) bodySr.gameObject.SetActive(true);
                    bodySr.enabled = true;
                    Color c = bodySr.color;
                    if (c.a < 0.99f && !gp.preview)
                        bodySr.color = new Color(c.r, c.g, c.b, 1f);

                    if (dyeType > 0)
                    {
                        Sprite targetSprite = GetLilySprite(dyeType);
                        if (targetSprite != null && bodySr.sprite != targetSprite)
                        {
                            bodySr.sprite = targetSprite;
                        }
                    }
                    else if (bodySr.sprite == null || explicitDyeType == 0)
                    {
                        Sprite defSprite = GetLilySprite(0);
                        if (defSprite != null)
                        {
                            bodySr.sprite = defSprite;
                        }
                    }
                }
            }
            catch { }
        }

        public static bool SetLilyDyeOnPlant(GardenPlant gp, int dyeType)
        {
            if (gp == null || gp.data == null || (int)gp.data.thePlantType != PlantIdLilyPad)
                return false;
            if (!IsValidLilyDyeType(dyeType)) return false;

            GardenMetaStore.SetLilyDye(gp.data.page, gp.data.thePlantColumn, gp.data.thePlantRow, dyeType);
            FixAndApplyLilyVisual(gp, dyeType);
            try { GameAPP.PlaySound(66, 0.5f, 1f); } catch { }
            GardenPlusUI.MarkDirty();
            GardenPlusUI.ShowToast("已将睡莲切换为: " + GetLilyDyeLabel(dyeType) + "睡莲");
            return true;
        }

        public static bool TryDyeLilyByDrag(GardenUI ui, GardenPlant targetPlant, GardenPlant draggedPlant, bool glove)
        {
            if (targetPlant == null || draggedPlant == null || targetPlant.data == null || draggedPlant.data == null)
                return false;
            int tId = (int)targetPlant.data.thePlantType;
            int dId = (int)draggedPlant.data.thePlantType;

            if (tId == PlantIdLilyPad && LilyDyeSpritePaths.ContainsKey(dId))
            {
                return SetLilyDyeOnPlant(targetPlant, dId);
            }
            if (dId == PlantIdLilyPad && LilyDyeSpritePaths.ContainsKey(tId))
            {
                return SetLilyDyeOnPlant(draggedPlant, tId);
            }
            return false;
        }

        // 每帧 LateUpdate 轻量守护：防止睡莲 Animator 动画帧把染色贴图覆盖回原版绿色
        public static void MaintainDyedLiliesInLateUpdate()
        {
            GardenUI ui = GardenUI.Instance;
            if (ui == null || ui.inStore || ui.gardenPlants == null) return;
            if (GardenMetaStore.Data.DyedLilies.Count == 0) return;

            for (int i = 0; i < ui.gardenPlants.Count; i++)
            {
                GardenPlant gp = ui.gardenPlants[i];
                if (gp == null || gp.data == null || (int)gp.data.thePlantType != PlantIdLilyPad) continue;
                int dye = GardenMetaStore.GetLilyDye(gp.data.page, gp.data.thePlantColumn, gp.data.thePlantRow);
                if (dye <= 0) continue;
                Sprite want = GetLilySprite(dye);
                if (want == null) continue;
                SpriteRenderer sr = FindLilyBodyRenderer(gp);
                if (sr != null && sr.sprite != want)
                {
                    sr.sprite = want;
                }
            }
        }

        // =================== 4. 全息黑曜石高坚果显示修复 (HolographicPlant = 217) ===================

        [HarmonyPatch(typeof(HolographicPlant), "Start")]
        [HarmonyPrefix]
        public static bool HolographicPlantStartPrefix(HolographicPlant __instance)
        {
            // 根因：HolographicPlantPrefab 本体下仅有 Shadow 阴影，没有身体贴图；
            // 且 SetPlantInGarden/SetPlantInAlmamac 延帧 Destroy(plant)，导致同帧 HolographicPlant.Start()
            // 因 _holographicType == Nothing(-1) 直接调用 this.Die() 销毁植物并触发空指针。
            try
            {
                if (__instance != null)
                {
                    if (__instance.GetComponentInParent<GardenPlant>() != null ||
                        Board.Instance == null)
                    {
                        __instance.enabled = false;
                        return false;
                    }
                }
            }
            catch { }
            return true;
        }

        private static void ApplyHolographicAlphaToRoot(GameObject holoObj, float alpha)
        {
            if (holoObj == null) return;
            try
            {
                SpriteRenderer[] srs = holoObj.GetComponentsInChildren<SpriteRenderer>(true);
                if (srs == null) return;
                for (int i = 0; i < srs.Length; i++)
                {
                    SpriteRenderer sr = srs[i];
                    if (sr == null) continue;
                    if (sr.gameObject.name == "Shadow")
                    {
                        sr.enabled = false;
                        sr.gameObject.SetActive(false);
                        continue;
                    }
                    sr.enabled = true;
                    Color c = sr.color;
                    sr.color = new Color(c.r, c.g, c.b, alpha);
                }
            }
            catch { }
        }

        private static GameObject EnsureHolographicChildVisual(GameObject prefabRoot, Vector3 anchorPos, bool isPreview, out Animator holoAnim)
        {
            holoAnim = null;
            if (prefabRoot == null) return null;

            Transform existing = prefabRoot.transform.Find(HoloRootName);
            if (existing != null)
            {
                if (!existing.gameObject.activeSelf) existing.gameObject.SetActive(true);
                holoAnim = existing.GetComponent<Animator>();
                return existing.gameObject;
            }

            if (_buildingHoloVisual) return null;
            try
            {
                _buildingHoloVisual = true;
                GameObject holoObj = CreatePlant.SetPlantInAlmamac(anchorPos, PlantIdUltimateTallNut);
                if (holoObj == null) return null;

                holoObj.name = HoloRootName;
                Vector3 origLocalScale = holoObj.transform.localScale;
                Vector3 axisOffset = holoObj.transform.position - anchorPos;
                holoObj.transform.SetParent(prefabRoot.transform, false);
                holoObj.transform.localScale = origLocalScale;
                holoObj.transform.localPosition = prefabRoot.transform.InverseTransformPoint(anchorPos) + axisOffset;

                try { CreatePlant.DestoryParticle(holoObj); } catch { }

                // 清理子碰撞体，防止干扰花园格子/按钮点击
                Collider2D[] cols = holoObj.GetComponentsInChildren<Collider2D>(true);
                if (cols != null)
                {
                    for (int i = 0; i < cols.Length; i++)
                    {
                        if (cols[i] == null) continue;
                        cols[i].enabled = false;
                        UnityEngine.Object.Destroy(cols[i]);
                    }
                }

                // 避免与 HolographicPlantPrefab 自带的 Shadow 重叠出双层阴影
                Transform[] allTransforms = holoObj.GetComponentsInChildren<Transform>(true);
                if (allTransforms != null)
                {
                    for (int i = 0; i < allTransforms.Length; i++)
                    {
                        if (allTransforms[i] != null && allTransforms[i].gameObject.name == "Shadow")
                        {
                            allTransforms[i].gameObject.SetActive(false);
                        }
                    }
                }

                // 同步 SortingGroup 层级，防止被花盆遮挡
                SortingGroup hostSg = prefabRoot.GetComponent<SortingGroup>();
                SortingGroup holoSg = holoObj.GetComponent<SortingGroup>();
                if (holoSg != null && hostSg != null)
                {
                    holoSg.sortingLayerName = hostSg.sortingLayerName;
                    holoSg.sortingOrder = hostSg.sortingOrder;
                }

                holoAnim = holoObj.GetComponent<Animator>();
                if (holoAnim != null)
                {
                    if (isPreview)
                    {
                        try { holoAnim.SetFloat("Speed", 0f); } catch { }
                        holoAnim.speed = 0f;
                    }
                    else
                    {
                        holoAnim.updateMode = AnimatorUpdateMode.Normal;
                        try { holoAnim.SetFloat("Speed", UnityEngine.Random.Range(0.85f, 1.15f)); } catch { }
                    }
                }

                ApplyHolographicAlphaToRoot(holoObj, isPreview ? HolographicAlpha * 0.75f : HolographicAlpha);
                return holoObj;
            }
            catch (Exception ex)
            {
                if (Plugin.LogSource != null)
                    Plugin.LogSource.LogWarning("[ZenGardenPlus] 生成全息黑曜石高坚果视觉体失败: " + ex.Message);
                return null;
            }
            finally
            {
                _buildingHoloVisual = false;
            }
        }

        public static void FixHolographicPlantVisual(GardenPlant gp)
        {
            if (gp == null || gp.plantObject == null) return;
            try
            {
                Transform head = gp.plantObject.transform;
                if (head.childCount <= 0) return;

                GameObject prefabRoot = head.GetChild(0).gameObject;
                if (!prefabRoot.activeSelf) prefabRoot.SetActive(true);

                // 确保外层 HolographicPlant 脚本禁用，防止任何时机触发自毁
                HolographicPlant hp = prefabRoot.GetComponent<HolographicPlant>();
                if (hp != null) hp.enabled = false;

                Vector3 anchorPos = gp.plantAxis != null
                    ? gp.plantAxis.position
                    : (gp.plantTargetAxis != null ? gp.plantTargetAxis.position : prefabRoot.transform.position);

                Animator holoAnim;
                GameObject holoObj = EnsureHolographicChildVisual(prefabRoot, anchorPos, gp.preview, out holoAnim);
                if (holoObj == null) return;

                if (holoAnim != null && (gp.anim == null || gp.anim.gameObject == prefabRoot))
                {
                    gp.anim = holoAnim;
                }

                // 将全息体 SpriteRenderer 纳入 GardenPlant.spriteRenderers，确保高亮/变暗交互正常
                if (gp.spriteRenderers != null)
                {
                    SpriteRenderer[] srs = holoObj.GetComponentsInChildren<SpriteRenderer>(true);
                    if (srs != null)
                    {
                        for (int i = 0; i < srs.Length; i++)
                        {
                            SpriteRenderer sr = srs[i];
                            if (sr == null || sr.gameObject.name == "Shadow") continue;
                            if (!gp.spriteRenderers.Contains(sr))
                                gp.spriteRenderers.Add(sr);
                        }
                    }
                }

                ApplyHolographicAlphaToRoot(holoObj, gp.preview ? HolographicAlpha * 0.75f : HolographicAlpha);
            }
            catch { }
        }

        [HarmonyPatch(typeof(GardenPlant), "SetColor")]
        [HarmonyPostfix]
        public static void GardenPlantSetColorPostfix(GardenPlant __instance, float r, float g, float b, float a)
        {
            if (__instance == null || __instance.data == null) return;
            if ((int)__instance.data.thePlantType != PlantIdHolographicPlant) return;
            try
            {
                if (__instance.plantObject == null || __instance.plantObject.transform.childCount <= 0) return;
                Transform prefabRoot = __instance.plantObject.transform.GetChild(0);
                Transform holo = prefabRoot.Find(HoloRootName);
                if (holo == null) return;
                float scaledAlpha = Mathf.Clamp01(a) * HolographicAlpha;
                ApplyHolographicAlphaToRoot(holo.gameObject, scaledAlpha);
            }
            catch { }
        }

        [HarmonyPatch(typeof(CreatePlant), "SetPlantInAlmamac")]
        [HarmonyPostfix]
        public static void SetPlantInAlmamacPostfix(GameObject __result, Vector3 position, int theSeedType)
        {
            if (__result == null || _buildingHoloVisual) return;
            if (theSeedType != PlantIdHolographicPlant) return;
            try
            {
                HolographicPlant hp = __result.GetComponent<HolographicPlant>();
                if (hp != null) hp.enabled = false;
                Animator dummy;
                GameObject holoObj = EnsureHolographicChildVisual(__result, position, false, out dummy);
                if (holoObj != null)
                {
                    if (dummy != null) dummy.updateMode = AnimatorUpdateMode.UnscaledTime;
                    ApplyHolographicAlphaToRoot(holoObj, HolographicAlpha);
                }
            }
            catch { }
        }

        public static void VerifyCurrentPageVisualFixes()
        {
            GardenUI ui = GardenUI.Instance;
            if (ui == null || ui.gardenPlants == null) return;
            for (int i = 0; i < ui.gardenPlants.Count; i++)
            {
                GardenPlant gp = ui.gardenPlants[i];
                if (gp == null || gp.data == null) continue;
                int id = (int)gp.data.thePlantType;
                if (id == PlantIdApple) FixAppleWhiteBlock(gp);
                else if (id == PlantIdLilyPad) FixAndApplyLilyVisual(gp, -1);
                else if (id == PlantIdHolographicPlant) FixHolographicPlantVisual(gp);
            }
        }

        // =================== 统一挂载点 ===================

        [HarmonyPatch(typeof(CreatePlant), "SetPlantInGarden")]
        [HarmonyPostfix]
        public static void SetPlantInGardenPostfix(
            GardenPlant __result, int column, int row, PlantType theSeedType, bool preview)
        {
            if (__result == null) return;
            int id = (int)theSeedType;
            if (id == PlantIdApple)
            {
                FixAppleWhiteBlock(__result);
            }
            else if (ExtraMinePlantIds.Contains(id))
            {
                FixMineRise(__result, id);
            }
            else if (id == PlantIdLilyPad)
            {
                int dye = preview ? PendingPreviewLilyDye : -1;
                if (!preview && GardenUI.Instance != null && !GardenUI.Instance.inStore)
                {
                    dye = GardenMetaStore.GetLilyDye(GardenUI.Instance.currentPage, column, row);
                }
                FixAndApplyLilyVisual(__result, dye);
            }
            else if (id == PlantIdHolographicPlant)
            {
                FixHolographicPlantVisual(__result);
            }
            else
            {
                SanitizeCustomPlantInGarden(__result, id);
            }
        }

        [HarmonyPatch(typeof(GardenPlant), "Start")]
        [HarmonyPostfix]
        public static void GardenPlantStartPostfix(GardenPlant __instance)
        {
            if (__instance == null || __instance.data == null) return;
            int id = (int)__instance.data.thePlantType;
            if (id == PlantIdApple)
            {
                FixAppleWhiteBlock(__instance);
            }
            else if (ExtraMinePlantIds.Contains(id))
            {
                FixMineRise(__instance, id);
            }
            else if (id == PlantIdLilyPad)
            {
                FixAndApplyLilyVisual(__instance, -1);
            }
            else if (id == PlantIdHolographicPlant)
            {
                FixHolographicPlantVisual(__instance);
            }
            else
            {
                SanitizeCustomPlantInGarden(__instance, id);
            }
        }
    }
}
