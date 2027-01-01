using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;

namespace ZenGardenPlus
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class Plugin : BasePlugin
    {
        public const string PluginGuid = "com.custom.zengardenplus";
        public const string PluginName = "ZenGardenPlus";
        public const string PluginVersion = "1.0.5";

        public static ManualLogSource LogSource;
        public static Harmony HarmonyInstance;
        public static ConfigEntry<KeyCode> TogglePanelKey;
        public static ConfigEntry<int> MaxAutoBackups;
        public static ConfigEntry<bool> IncludeCursePlantsInCatalog;
        public static ConfigEntry<bool> EnableCatalogExchange;
        public static ConfigEntry<bool> ExchangeOnlyMissing;
        public static ConfigEntry<bool> ExchangeMatureByDefault;
        public static ConfigEntry<int> ExchangePriceNormal;
        public static ConfigEntry<int> ExchangePriceFusion;
        public static ConfigEntry<int> ExchangePriceUltimate;

        public override void Load()
        {
            LogSource = Log;

            TogglePanelKey = Config.Bind(
                "Hotkeys",
                "TogglePanelKey",
                KeyCode.B,
                "在禅境花园中展开/收起花园助手面板的快捷键（默认 B，设为 None 禁用）"
            );

            MaxAutoBackups = Config.Bind(
                "SaveProtection",
                "MaxAutoBackups",
                20,
                "存档防丢自动保留的滚动快照最大份数"
            );

            IncludeCursePlantsInCatalog = Config.Bind(
                "Catalog",
                "IncludeCursePlantsInCatalog",
                true,
                "是否在收集目录与金币兑换中收录诅咒植物（诅咒豌豆射手/诅咒向日葵/诅咒南瓜头）"
            );

            EnableCatalogExchange = Config.Bind(
                "CatalogExchange",
                "EnableCatalogExchange",
                false,
                "是否开启「收集目录」金币兑换功能（默认关闭；开启后可花普通金币补全商店/推关/常规融合无法获得的特殊植物与二创植物，不消耗火红莲币）"
            );

            ExchangeOnlyMissing = Config.Bind(
                "CatalogExchange",
                "ExchangeOnlyMissing",
                true,
                "金币兑换是否仅限尚未收集（缺漏）的植物；设为 false 则已拥有植物也可重复兑换"
            );

            ExchangeMatureByDefault = Config.Bind(
                "CatalogExchange",
                "ExchangeMatureByDefault",
                true,
                "金币兑换放入临时仓库时是否默认选择完全成熟体（true=完全成熟体，false=需要培育的幼年体；也可在收集目录面板中随时切换）"
            );

            ExchangePriceNormal = Config.Bind(
                "CatalogExchange",
                "ExchangePriceNormal",
                3000,
                "金币兑换价格 - 普通/商店池/染色睡莲档（金币）"
            );

            ExchangePriceFusion = Config.Bind(
                "CatalogExchange",
                "ExchangePriceFusion",
                6000,
                "金币兑换价格 - 进阶融合/二创植物档（金币）"
            );

            ExchangePriceUltimate = Config.Bind(
                "CatalogExchange",
                "ExchangePriceUltimate",
                12000,
                "金币兑换价格 - 究极/高费稀有植物档（金币）"
            );

            GardenMetaStore.Load();

            HarmonyInstance = new Harmony(PluginGuid);
            ApplyPatchGroup(typeof(SaveProtectionPatches), "存档防丢补丁");
            ApplyPatchGroup(typeof(GloveAndInteractionPatches), "手套与交互补丁");
            ApplyPatchGroup(typeof(PageHookPatches), "页名与翻页联动补丁");
            ApplyPatchGroup(typeof(PlantBugFixPatches), "花园植物显示/形态/诅咒兼容补丁");

            try
            {
                if (!ClassInjector.IsTypeRegisteredInIl2Cpp<GardenPlusBehaviour>())
                {
                    ClassInjector.RegisterTypeInIl2Cpp<GardenPlusBehaviour>();
                }
                GameObject host = new GameObject("ZenGardenPlus_Host");
                UnityEngine.Object.DontDestroyOnLoad(host);
                host.hideFlags = HideFlags.HideAndDontSave;
                host.AddComponent<GardenPlusBehaviour>();
            }
            catch (Exception ex)
            {
                LogSource.LogError("[ZenGardenPlus] 创建运行时宿主失败: " + ex);
            }

            LogSource.LogInfo(string.Format(
                "[ZenGardenPlus] v{0} 已加载。小花园内按 {1} 或点击底部 [花园助手] 打开面板。",
                PluginVersion, TogglePanelKey.Value));
        }

        private static void ApplyPatchGroup(Type patchType, string label)
        {
            try
            {
                HarmonyInstance.PatchAll(patchType);
                LogSource.LogInfo("[ZenGardenPlus] 已安装: " + label);
            }
            catch (Exception ex)
            {
                LogSource.LogError("[ZenGardenPlus] 安装 " + label + " 失败（不影响其他模块）: " + ex);
            }
        }
    }

    public class GardenPlusBehaviour : MonoBehaviour
    {
        public GardenPlusBehaviour(IntPtr ptr) : base(ptr) { }

        private float _lilyVerifyTimer;

        private void Update()
        {
            try
            {
                GardenPlusUI.Tick();
                GloveAndInteractionPatches.TickUpdate();
            }
            catch (Exception ex)
            {
                if (Plugin.LogSource != null)
                {
                    Plugin.LogSource.LogError("[ZenGardenPlus] Update 异常: " + ex.Message);
                }
            }
        }

        private void LateUpdate()
        {
            try
            {
                PlantBugFixPatches.MaintainDyedLiliesInLateUpdate();
                _lilyVerifyTimer += Time.unscaledDeltaTime;
                if (_lilyVerifyTimer >= 0.5f)
                {
                    _lilyVerifyTimer = 0f;
                    PlantBugFixPatches.VerifyCurrentPageVisualFixes();
                }
            }
            catch
            {
            }
        }
    }
}
