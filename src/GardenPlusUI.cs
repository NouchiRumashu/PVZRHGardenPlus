using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ZenGarden;

namespace ZenGardenPlus
{
    public static class GardenPlusUI
    {
        private static GameObject _canvasObj;
        private static GameObject _topBarObj;
        private static GameObject _drawerObj;
        private static GameObject _toastObj;
        private static Text _toastText;
        private static float _toastTimer;
        private static GameObject _pageBadgeObj;
        private static RectTransform _pageBadgeRt;
        private static TextMeshProUGUI _pageBadgeTmp;
        private static TextMeshProUGUI _pageBadgeShadowTmp;
        private static Text _pageBadgeFallbackText;
        private static TMP_FontAsset _cachedGameTmpFont;
        private static bool _loggedPageBadgeFont = false;
        private static int _lastScreenW = -1;
        private static int _lastScreenH = -1;

        private static RectTransform _canvasRt;
        private static RectTransform _topBarRt;
        private static RectTransform _drawerRt;
        private static RectTransform _topDragHandleRt;
        private static RectTransform _drawerDragHandleRt;

        // 面板拖拽状态
        private static int _dragMode = 0; // 0=无, 1=快捷条, 2=主面板
        private static Vector2 _dragStartLocal;
        private static Vector2 _dragStartAnchored;

        private static readonly Vector2 DefaultTopBarPos = new Vector2(168f, 8f);
        private static readonly Vector2 DefaultTopBarSize = new Vector2(656f, 44f);
        private static readonly Vector2 DefaultDrawerPos = new Vector2(-236f, -16f);
        private static readonly Vector2 DefaultDrawerSize = new Vector2(456f, 920f);

        // 顶部条动态按钮文字
        private static Text _topToggleLabel;
        private static Text _topWarehouseLabel;
        private static Text _topPickLabel;
        private static Text _topGloveLabel;
        private static Text _topSwapLabel;
        private static Image _topPickBg;
        private static Image _topGloveBg;
        private static Image _topSwapBg;

        // 主面板页签
        private static int _activeTab = 0; // 0=临时仓库, 1=页面管理, 2=收集目录, 3=护档与睡莲
        private static Image[] _tabBgs = new Image[4];
        private static GameObject[] _tabBodies = new GameObject[4];

        // Tab 0: 临时仓库
        private static Text _whSummaryText;
        private static RectTransform _whListContent;
        private static Text _whPickBtnLabel;
        private static Image _whPickBtnBg;
        private static InputField _whSearchInput;
        private static string _whSearch = "";
        private static int _whPage = 0;
        private static Text _whPageInfoText;
        private const int WhPageSize = 60;

        // Tab 1: 页面管理
        private static Text _pageCurInfoText;
        private static InputField _pageNameInput;
        private static InputField _swapTargetInput;
        private static bool _showAll64Pages = false;
        private static Text _showAllPagesLabel;
        private static RectTransform _pageListContent;

        // Tab 2: 收集目录
        private static int _catalogFilter = 0; // 0=全部, 1=已拥有, 2=缺漏清单
        private static string _catalogSearch = "";
        private static Image[] _catFilterBgs = new Image[3];
        private static GameObject _catExchangeModeRow;
        private static Image _catMatureBtnBg;
        private static Image _catSproutBtnBg;
        private static Text _catProgressText;
        private static InputField _catSearchInput;
        private static RectTransform _catListContent;
        private static string _confirmExchangeKey = null;

        // Tab 3: 护档与睡莲
        private static Text _saveStatusText;
        private static RectTransform _backupListContent;
        private static RectTransform _lilyListContent;
        private static string _confirmRestorePath = null;

        private static bool _drawerOpen = false;
        private static bool _dirty = true;
        private static int _lastObservedPage = -1;
        private static int _lastObservedWarehouseCount = -1;
        private static bool _suppressInputEvents = false;
        private static float _overlayScanTimer = 0f;
        private static bool _cachedOtherBaseMenuOpen = false;

        // 配色
        private static readonly Color ColBgDark = new Color(0.11f, 0.14f, 0.18f, 0.94f);
        private static readonly Color ColBgCard = new Color(0.15f, 0.19f, 0.24f, 0.95f);
        private static readonly Color ColBtn = new Color(0.22f, 0.29f, 0.37f, 1f);
        private static readonly Color ColBtnGreen = new Color(0.18f, 0.50f, 0.30f, 1f);
        private static readonly Color ColBtnBlue = new Color(0.19f, 0.42f, 0.66f, 1f);
        private static readonly Color ColBtnWarn = new Color(0.62f, 0.36f, 0.14f, 1f);
        private static readonly Color ColBtnRed = new Color(0.58f, 0.20f, 0.20f, 1f);
        private static readonly Color ColTabActive = new Color(0.22f, 0.52f, 0.36f, 1f);
        private static readonly Color ColTabIdle = new Color(0.16f, 0.20f, 0.26f, 1f);

        public static void MarkDirty()
        {
            _dirty = true;
        }

        public static void ShowToast(string msg)
        {
            if (string.IsNullOrEmpty(msg)) return;
            EnsureUI();
            if (_toastText != null && _toastObj != null)
            {
                _toastText.text = msg;
                _toastObj.SetActive(true);
                _toastTimer = 3.2f;
            }
        }

        public static void HidePageBadge()
        {
            if (_pageBadgeObj != null && _pageBadgeObj.activeSelf)
                _pageBadgeObj.SetActive(false);
        }

        private static bool TmpFontSupportsChinese(TMP_FontAsset f)
        {
            if (f == null) return false;
            try
            {
                if (f.HasCharacters("小花")) return true;
                string missing;
                if (f.TryAddCharacters("小花", out missing, false) && string.IsNullOrEmpty(missing))
                    return true;
            }
            catch { }
            return false;
        }

        private static TMP_FontAsset ResolveGameChineseTmpFont(GardenUI ui)
        {
            if (_cachedGameTmpFont != null) return _cachedGameTmpFont;

            // 1. 优先复用原版页码自身字体（若已包含或支持动态加载中文字形）
            try
            {
                if (ui != null && ui.currentPageText != null && ui.currentPageText.font != null &&
                    TmpFontSupportsChinese(ui.currentPageText.font))
                {
                    _cachedGameTmpFont = ui.currentPageText.font;
                }
            }
            catch { }

            // 2. 次选游戏原生全局中文字体 GameAPP.font（图鉴/按钮/界面主字体）
            if (_cachedGameTmpFont == null)
            {
                try
                {
                    if (GameAPP.font != null)
                    {
                        _cachedGameTmpFont = GameAPP.font;
                    }
                }
                catch { }
            }

            // 3. 扫描游戏内已加载的支持中文的 TMP_FontAsset
            if (_cachedGameTmpFont == null)
            {
                try
                {
                    TMP_FontAsset[] all = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
                    if (all != null)
                    {
                        for (int i = 0; i < all.Length; i++)
                        {
                            if (TmpFontSupportsChinese(all[i]))
                            {
                                _cachedGameTmpFont = all[i];
                                break;
                            }
                        }
                    }
                }
                catch { }
            }

            if (_cachedGameTmpFont != null && !_loggedPageBadgeFont && Plugin.LogSource != null)
            {
                _loggedPageBadgeFont = true;
                Plugin.LogSource.LogInfo("[ZenGardenPlus] 页名副标题已绑定游戏原生字体: " + _cachedGameTmpFont.name);
            }
            return _cachedGameTmpFont;
        }

        public static void RefreshPageBadge(GardenUI ui)
        {
            if (ui == null || ui.inStore || HasOverlayMenuAboveGarden(ui))
            {
                HidePageBadge();
                return;
            }
            string customName = GardenMetaStore.GetPageName(ui.currentPage);
            if (string.IsNullOrEmpty(customName))
            {
                HidePageBadge();
                return;
            }
            EnsureUI();
            if (_pageBadgeObj == null || _pageBadgeRt == null || _canvasRt == null)
                return;

            TMP_FontAsset gameFont = ResolveGameChineseTmpFont(ui);
            Color faceColor = new Color(0.95f, 0.78f, 0.36f, 1f);
            try
            {
                if (ui.currentPageText != null)
                {
                    Color c = ui.currentPageText.color;
                    if (c.a > 0.5f && (c.r + c.g + c.b) > 0.3f)
                        faceColor = c;
                }
            }
            catch { }

            if (gameFont != null && _pageBadgeTmp != null && _pageBadgeShadowTmp != null)
            {
                if (_pageBadgeFallbackText != null && _pageBadgeFallbackText.gameObject.activeSelf)
                    _pageBadgeFallbackText.gameObject.SetActive(false);

                if (_pageBadgeTmp.font != gameFont)
                {
                    _pageBadgeTmp.font = gameFont;
                    _pageBadgeShadowTmp.font = gameFont;
                    if (gameFont.material != null)
                    {
                        _pageBadgeTmp.fontSharedMaterial = gameFont.material;
                        _pageBadgeShadowTmp.fontSharedMaterial = gameFont.material;
                    }
                }
                if (!_pageBadgeShadowTmp.gameObject.activeSelf) _pageBadgeShadowTmp.gameObject.SetActive(true);
                if (!_pageBadgeTmp.gameObject.activeSelf) _pageBadgeTmp.gameObject.SetActive(true);

                _pageBadgeTmp.color = faceColor;
                _pageBadgeTmp.text = customName;
                _pageBadgeShadowTmp.text = customName;
            }
            else if (_pageBadgeFallbackText != null)
            {
                if (_pageBadgeTmp != null && _pageBadgeTmp.gameObject.activeSelf) _pageBadgeTmp.gameObject.SetActive(false);
                if (_pageBadgeShadowTmp != null && _pageBadgeShadowTmp.gameObject.activeSelf) _pageBadgeShadowTmp.gameObject.SetActive(false);
                if (!_pageBadgeFallbackText.gameObject.activeSelf) _pageBadgeFallbackText.gameObject.SetActive(true);
                _pageBadgeFallbackText.color = faceColor;
                _pageBadgeFallbackText.text = customName;
            }

            float estWidth = Mathf.Clamp(customName.Length * 28f + 48f, 168f, 520f);
            _pageBadgeRt.sizeDelta = new Vector2(estWidth, 34f);

            // 锚定到原版页码文本 (x/64) 正下方居中
            Vector2 anchored = new Vector2(0f, 458f);
            try
            {
                if (ui.currentPageText != null && ui.currentPageText.rectTransform != null)
                {
                    RectTransform baseRt = ui.currentPageText.rectTransform;
                    Canvas srcCanvas = ui.currentPageText.canvas;
                    Camera cam = (srcCanvas != null && srcCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                        ? srcCanvas.worldCamera
                        : null;
                    Vector3 worldCenter = baseRt.TransformPoint(baseRt.rect.center);
                    Vector2 screenPt = RectTransformUtility.WorldToScreenPoint(cam, worldCenter);
                    Vector2 localPt;
                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRt, screenPt, null, out localPt))
                    {
                        anchored = new Vector2(localPt.x, localPt.y - 32f);
                    }
                }
            }
            catch { }

            _pageBadgeRt.anchoredPosition = anchored;
            if (!_pageBadgeObj.activeSelf) _pageBadgeObj.SetActive(true);
        }

        public static void OnGardenClosed()
        {
            _dragMode = 0;
            _drawerOpen = false;
            _confirmRestorePath = null;
            if (_canvasObj != null) _canvasObj.SetActive(false);
        }

        public static bool IsPointerOverOurUI()
        {
            if (_canvasObj == null || !_canvasObj.activeInHierarchy) return false;
            if (_dragMode != 0) return true;
            Vector2 pos = new Vector2(Input.mousePosition.x, Input.mousePosition.y);
            if (_topBarObj != null && _topBarObj.activeInHierarchy && _topBarRt != null)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(_topBarRt, pos, null))
                    return true;
            }
            if (_drawerObj != null && _drawerObj.activeInHierarchy && _drawerRt != null)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(_drawerRt, pos, null))
                    return true;
            }
            return false;
        }

        public static bool IsTypingInInputField()
        {
            try
            {
                if ((_pageNameInput != null && _pageNameInput.isFocused) ||
                    (_swapTargetInput != null && _swapTargetInput.isFocused) ||
                    (_whSearchInput != null && _whSearchInput.isFocused) ||
                    (_catSearchInput != null && _catSearchInput.isFocused))
                {
                    return true;
                }

                EventSystem es = EventSystem.current;
                if (es == null || es.currentSelectedGameObject == null) return false;
                GameObject sel = es.currentSelectedGameObject;
                InputField uguiInput = sel.GetComponentInParent<InputField>();
                if (uguiInput != null && uguiInput.isFocused) return true;
                TMPro.TMP_InputField tmpInput = sel.GetComponentInParent<TMPro.TMP_InputField>();
                if (tmpInput != null && tmpInput.isFocused) return true;
                return false;
            }
            catch { return false; }
        }

        private static bool HasOverlayMenuAboveGarden(GardenUI ui)
        {
            if (ui == null) return false;
            try
            {
                // GardenUI 继承自 BaseMenu：当上层弹出道具商店(GardenStoreMenu)、背包(GardenBagMenu)、
                // 帮助、设置、暂停等模态菜单时，下层 GardenUI.Interactable 会变为 false
                if (!ui.Interactable) return true;
            }
            catch { }

            // 兜底：每 0.15s 扫一次是否有其他未关闭的激活 BaseMenu 弹窗
            _overlayScanTimer -= Time.unscaledDeltaTime;
            if (_overlayScanTimer <= 0f)
            {
                _overlayScanTimer = 0.15f;
                _cachedOtherBaseMenuOpen = false;
                try
                {
                    BaseMenu[] menus = UnityEngine.Object.FindObjectsOfType<BaseMenu>();
                    if (menus != null)
                    {
                        for (int i = 0; i < menus.Length; i++)
                        {
                            BaseMenu m = menus[i];
                            if (m == null || m == ui) continue;
                            if (m.gameObject != null && m.gameObject.activeInHierarchy && !m.poped)
                            {
                                _cachedOtherBaseMenuOpen = true;
                                break;
                            }
                        }
                    }
                }
                catch { }
            }
            return _cachedOtherBaseMenuOpen;
        }

        public static void Tick()
        {
            GardenUI ui = GardenUI.Instance;
            if (ui == null)
            {
                _dragMode = 0;
                _cachedOtherBaseMenuOpen = false;
                if (_canvasObj != null && _canvasObj.activeSelf)
                    _canvasObj.SetActive(false);
                return;
            }

            // 当道具商店 / 背包 / 暂停 / 帮助等游戏弹窗盖在花园上方时，自动隐藏助手 UI 避免挡住按钮或拦截输入
            if (HasOverlayMenuAboveGarden(ui))
            {
                _dragMode = 0;
                if (_canvasObj != null && _canvasObj.activeSelf)
                    _canvasObj.SetActive(false);
                return;
            }

            EnsureUI();
            if (_canvasObj != null && !_canvasObj.activeSelf)
            {
                _canvasObj.SetActive(true);
                _dirty = true;
            }

            // Toast 计时
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _toastObj != null)
                    _toastObj.SetActive(false);
            }

            // 面板自由拖拽（快捷条左侧 ≡ 抓手 / 主面板标题栏）
            UpdatePanelDrag();

            // 快捷键（输入框聚焦时不拦截打字）
            if (!IsTypingInInputField())
            {
                KeyCode key = Plugin.TogglePanelKey != null ? Plugin.TogglePanelKey.Value : KeyCode.B;
                if (key != KeyCode.None && Input.GetKeyDown(key))
                {
                    ToggleDrawer();
                }
                else if (_drawerOpen && Input.GetKeyDown(KeyCode.Escape))
                {
                    _drawerOpen = false;
                    ApplyDrawerVisibility();
                }
            }

            int whCnt = GardenMetaStore.Data.WarehousePlants.Count;
            if (_lastObservedPage != ui.currentPage || _lastObservedWarehouseCount != whCnt ||
                _lastScreenW != Screen.width || _lastScreenH != Screen.height)
            {
                _lastObservedPage = ui.currentPage;
                _lastObservedWarehouseCount = whCnt;
                _lastScreenW = Screen.width;
                _lastScreenH = Screen.height;
                _dirty = true;
            }

            if (_dirty)
            {
                _dirty = false;
                RefreshTopBar();
                RefreshPageBadge(ui);
                if (_drawerOpen) RefreshActiveTab();
            }
        }

        private static void ToggleDrawer()
        {
            _drawerOpen = !_drawerOpen;
            ApplyDrawerVisibility();
            if (_drawerOpen)
            {
                _dirty = true;
                RefreshActiveTab();
            }
        }

        private static void ApplyDrawerVisibility()
        {
            if (_drawerObj != null) _drawerObj.SetActive(_drawerOpen);
            RefreshTopBar();
        }

        private static void SwitchTab(int tabIndex)
        {
            _activeTab = tabIndex;
            _confirmRestorePath = null;
            _confirmExchangeKey = null;
            for (int i = 0; i < 4; i++)
            {
                if (_tabBgs[i] != null) _tabBgs[i].color = (i == _activeTab) ? ColTabActive : ColTabIdle;
                if (_tabBodies[i] != null) _tabBodies[i].SetActive(i == _activeTab);
            }
            if (!_drawerOpen)
            {
                _drawerOpen = true;
                ApplyDrawerVisibility();
            }
            RefreshActiveTab();
        }

        private static void RefreshTopBar()
        {
            int whCnt = GardenMetaStore.Data.WarehousePlants.Count;
            if (_topToggleLabel != null)
                _topToggleLabel.text = _drawerOpen ? "收起助手 (B)" : "花园助手 (B)";
            if (_topWarehouseLabel != null)
                _topWarehouseLabel.text = string.Format("临时仓库:{0}", whCnt);
            if (_topPickLabel != null)
                _topPickLabel.text = GloveAndInteractionPatches.StorePickMode ? "点选入库:开" : "点选入库:关";
            if (_topPickBg != null)
                _topPickBg.color = GloveAndInteractionPatches.StorePickMode ? ColBtnWarn : ColBtn;
            if (_topGloveLabel != null)
                _topGloveLabel.text = GardenMetaStore.Data.ContinuousGlove ? "连续手套:开" : "连续手套:关";
            if (_topGloveBg != null)
                _topGloveBg.color = GardenMetaStore.Data.ContinuousGlove ? ColBtnGreen : ColBtn;
            if (_topSwapLabel != null)
                _topSwapLabel.text = GardenMetaStore.Data.SwapOnDrop ? "拖拽互换:开" : "拖拽互换:关";
            if (_topSwapBg != null)
                _topSwapBg.color = GardenMetaStore.Data.SwapOnDrop ? ColBtnBlue : ColBtn;
        }

        private static void RefreshActiveTab()
        {
            if (_activeTab == 0) RefreshWarehouseTab();
            else if (_activeTab == 1) RefreshPageTab();
            else if (_activeTab == 2) RefreshCatalogTab();
            else if (_activeTab == 3) RefreshBackupAndLilyTab();
        }

        // =================== 构建整体 uGUI ===================

        private static void EnsureUI()
        {
            if (_canvasObj != null) return;

            _canvasObj = new GameObject("ZenGardenPlus_Canvas");
            UnityEngine.Object.DontDestroyOnLoad(_canvasObj);

            Canvas canvas = _canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 25000;

            CanvasScaler scaler = _canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _canvasObj.AddComponent<GraphicRaycaster>();
            _canvasRt = _canvasObj.GetComponent<RectTransform>();

            BuildTopBar(_canvasObj.transform);
            BuildPageBadge(_canvasObj.transform);
            BuildDrawer(_canvasObj.transform);
            BuildToast(_canvasObj.transform);
            ApplySavedPositions();

            ApplyDrawerVisibility();
            SwitchTab(0);
            _drawerOpen = false;
            ApplyDrawerVisibility();
        }

        private static void ApplySavedPositions()
        {
            if (_topBarRt != null)
            {
                Vector2 p = GardenMetaStore.Data.HasCustomTopBarPos
                    ? new Vector2(GardenMetaStore.Data.TopBarX, GardenMetaStore.Data.TopBarY)
                    : DefaultTopBarPos;
                _topBarRt.anchoredPosition = ClampTopBarPos(p);
            }
            if (_drawerRt != null)
            {
                Vector2 p = GardenMetaStore.Data.HasCustomDrawerPos
                    ? new Vector2(GardenMetaStore.Data.DrawerX, GardenMetaStore.Data.DrawerY)
                    : DefaultDrawerPos;
                _drawerRt.anchoredPosition = ClampDrawerPos(p);
            }
        }

        private static void ResetPanelPositions()
        {
            GardenMetaStore.Data.HasCustomTopBarPos = false;
            GardenMetaStore.Data.HasCustomDrawerPos = false;
            GardenMetaStore.Save();
            if (_topBarRt != null) _topBarRt.anchoredPosition = ClampTopBarPos(DefaultTopBarPos);
            if (_drawerRt != null) _drawerRt.anchoredPosition = ClampDrawerPos(DefaultDrawerPos);
            ShowToast("已重置花园助手面板到默认安全位置");
        }

        private static Vector2 ClampTopBarPos(Vector2 pos)
        {
            if (_canvasRt == null || _topBarRt == null) return pos;
            Vector2 cSize = _canvasRt.rect.size;
            Vector2 size = _topBarRt.sizeDelta;
            if (cSize.x < 100f || cSize.y < 100f) return pos;
            float maxX = Math.Max(4f, cSize.x - size.x - 4f);
            float maxY = Math.Max(4f, cSize.y - size.y - 4f);
            return new Vector2(Mathf.Clamp(pos.x, 4f, maxX), Mathf.Clamp(pos.y, 4f, maxY));
        }

        private static Vector2 ClampDrawerPos(Vector2 pos)
        {
            if (_canvasRt == null || _drawerRt == null) return pos;
            Vector2 cSize = _canvasRt.rect.size;
            Vector2 size = _drawerRt.sizeDelta;
            if (cSize.x < 100f || cSize.y < 100f) return pos;
            // anchor=(1,1), pivot=(1,1) => x in [-(cSize.x - size.x - 4), -4], y in [-(cSize.y - size.y - 4), -4]
            float minX = Math.Min(-4f, -(cSize.x - size.x - 4f));
            float minY = Math.Min(-4f, -(cSize.y - size.y - 4f));
            return new Vector2(Mathf.Clamp(pos.x, minX, -4f), Mathf.Clamp(pos.y, minY, -4f));
        }

        private static void UpdatePanelDrag()
        {
            if (_canvasRt == null) return;
            Vector2 mousePos = new Vector2(Input.mousePosition.x, Input.mousePosition.y);

            if (_dragMode == 0)
            {
                if (!Input.GetMouseButtonDown(0)) return;
                if (_topBarObj != null && _topBarObj.activeInHierarchy && _topDragHandleRt != null &&
                    RectTransformUtility.RectangleContainsScreenPoint(_topDragHandleRt, mousePos, null))
                {
                    Vector2 localPt;
                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRt, mousePos, null, out localPt))
                    {
                        _dragMode = 1;
                        _dragStartLocal = localPt;
                        _dragStartAnchored = _topBarRt.anchoredPosition;
                    }
                }
                else if (_drawerObj != null && _drawerObj.activeInHierarchy && _drawerDragHandleRt != null &&
                         RectTransformUtility.RectangleContainsScreenPoint(_drawerDragHandleRt, mousePos, null))
                {
                    Vector2 localPt;
                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRt, mousePos, null, out localPt))
                    {
                        _dragMode = 2;
                        _dragStartLocal = localPt;
                        _dragStartAnchored = _drawerRt.anchoredPosition;
                    }
                }
                return;
            }

            if (Input.GetMouseButton(0))
            {
                Vector2 localPt;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRt, mousePos, null, out localPt))
                {
                    Vector2 next = _dragStartAnchored + (localPt - _dragStartLocal);
                    if (_dragMode == 1 && _topBarRt != null)
                        _topBarRt.anchoredPosition = ClampTopBarPos(next);
                    else if (_dragMode == 2 && _drawerRt != null)
                        _drawerRt.anchoredPosition = ClampDrawerPos(next);
                }
            }
            else
            {
                if (_dragMode == 1 && _topBarRt != null)
                {
                    GardenMetaStore.Data.HasCustomTopBarPos = true;
                    GardenMetaStore.Data.TopBarX = _topBarRt.anchoredPosition.x;
                    GardenMetaStore.Data.TopBarY = _topBarRt.anchoredPosition.y;
                    GardenMetaStore.Save();
                }
                else if (_dragMode == 2 && _drawerRt != null)
                {
                    GardenMetaStore.Data.HasCustomDrawerPos = true;
                    GardenMetaStore.Data.DrawerX = _drawerRt.anchoredPosition.x;
                    GardenMetaStore.Data.DrawerY = _drawerRt.anchoredPosition.y;
                    GardenMetaStore.Save();
                }
                _dragMode = 0;
            }
        }

        private static void BuildTopBar(Transform root)
        {
            // 停靠底部偏左安全空档（避开左侧 Upper2 道具栏、右侧原版按钮栏与底部中央 MoneyBank），支持按住左侧 ≡ 自由拖拽
            _topBarObj = UiFactory.CreatePanel(
                "TopBar", root, new Color(0.09f, 0.12f, 0.16f, 0.90f),
                new Vector2(0f, 0f), new Vector2(0f, 0f),
                Vector2.zero, Vector2.zero);
            _topBarRt = _topBarObj.GetComponent<RectTransform>();
            _topBarRt.pivot = new Vector2(0f, 0f);
            _topBarRt.sizeDelta = DefaultTopBarSize;
            _topBarRt.anchoredPosition = DefaultTopBarPos;

            HorizontalLayoutGroup hlg = _topBarObj.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(6, 6, 4, 4);
            hlg.spacing = 6f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            GameObject dragHandle = new GameObject("DragHandle");
            _topDragHandleRt = dragHandle.AddComponent<RectTransform>();
            _topDragHandleRt.SetParent(_topBarObj.transform, false);
            LayoutElement dhLe = dragHandle.AddComponent<LayoutElement>();
            dhLe.preferredWidth = 26f;
            dhLe.minWidth = 26f;
            Image dhImg = dragHandle.AddComponent<Image>();
            dhImg.color = new Color(0.18f, 0.24f, 0.31f, 0.95f);
            UiFactory.CreateText("DragIcon", dragHandle.transform, "≡", 18, new Color(0.76f, 0.86f, 0.94f, 1f), TextAnchor.MiddleCenter);

            Button bToggle = UiFactory.CreateButton("BtnToggle", _topBarObj.transform, "花园助手 (B)", 15, ColBtnGreen, Color.white, ToggleDrawer, 118f, 30f);
            _topToggleLabel = bToggle.GetComponentInChildren<Text>();

            Button bWh = UiFactory.CreateButton("BtnWh", _topBarObj.transform, "临时仓库:0", 15, ColBtnBlue, Color.white, delegate { SwitchTab(0); }, 114f, 30f);
            _topWarehouseLabel = bWh.GetComponentInChildren<Text>();

            Button bPick = UiFactory.CreateButton("BtnPick", _topBarObj.transform, "点选入库:关", 15, ColBtn, Color.white, ToggleStorePickMode, 114f, 30f);
            _topPickLabel = bPick.GetComponentInChildren<Text>();
            _topPickBg = bPick.GetComponent<Image>();

            Button bGlove = UiFactory.CreateButton("BtnGlove", _topBarObj.transform, "连续手套:开", 15, ColBtnGreen, Color.white, delegate
            {
                GardenMetaStore.Data.ContinuousGlove = !GardenMetaStore.Data.ContinuousGlove;
                GardenMetaStore.Save();
                MarkDirty();
                ShowToast(GardenMetaStore.Data.ContinuousGlove ? "已开启手套连续摆放" : "已关闭手套连续摆放");
            }, 114f, 30f);
            _topGloveLabel = bGlove.GetComponentInChildren<Text>();
            _topGloveBg = bGlove.GetComponent<Image>();

            Button bSwap = UiFactory.CreateButton("BtnSwap", _topBarObj.transform, "拖拽互换:开", 15, ColBtnBlue, Color.white, delegate
            {
                GardenMetaStore.Data.SwapOnDrop = !GardenMetaStore.Data.SwapOnDrop;
                GardenMetaStore.Save();
                MarkDirty();
                ShowToast(GardenMetaStore.Data.SwapOnDrop ? "拖拽互换已开（按住 Shift 可融合/染色）" : "拖拽互换已关（恢复原版直接融合）");
            }, 114f, 30f);
            _topSwapLabel = bSwap.GetComponentInChildren<Text>();
            _topSwapBg = bSwap.GetComponent<Image>();
        }

        private static void ToggleStorePickMode()
        {
            GardenUI ui = GardenUI.Instance;
            if (ui != null && ui.inStore)
            {
                ShowToast("商店界面下不能点选入库");
                return;
            }
            GloveAndInteractionPatches.CancelWarehousePlace();
            GloveAndInteractionPatches.StorePickMode = !GloveAndInteractionPatches.StorePickMode;
            if (GloveAndInteractionPatches.StorePickMode && ui != null)
            {
                GloveAndInteractionPatches.CleanupGloveAndPreviews(ui);
                if (ui.toolOnMouse != null)
                {
                    try { ui.toolOnMouse.PutDown(); } catch { }
                    ui.toolOnMouse = null;
                }
                ShowToast("点选入库已开启：直接左键点花园植物收进临时仓库，右键退出");
            }
            else
            {
                ShowToast("已退出点选入库模式");
            }
            MarkDirty();
        }

        private static void BuildToast(Transform root)
        {
            _toastObj = UiFactory.CreatePanel(
                "Toast", root, new Color(0.06f, 0.16f, 0.12f, 0.94f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-340f, -68f), new Vector2(340f, -20f));
            _toastText = UiFactory.CreateText("ToastText", _toastObj.transform, "", 18, new Color(0.85f, 1f, 0.88f, 1f), TextAnchor.MiddleCenter);
            _toastObj.SetActive(false);
        }

        private static void BuildPageBadge(Transform root)
        {
            _pageBadgeObj = new GameObject("PageSubTitleBadge");
            _pageBadgeRt = _pageBadgeObj.AddComponent<RectTransform>();
            _pageBadgeRt.SetParent(root, false);
            _pageBadgeRt.anchorMin = new Vector2(0.5f, 0.5f);
            _pageBadgeRt.anchorMax = new Vector2(0.5f, 0.5f);
            _pageBadgeRt.pivot = new Vector2(0.5f, 0.5f);
            _pageBadgeRt.sizeDelta = new Vector2(240f, 34f);
            _pageBadgeRt.anchoredPosition = new Vector2(0f, 458f);

            // 1. 偏移纯黑投影层（无矩形黑底板，贴近原版页码投影观感）
            GameObject shadowObj = new GameObject("ShadowLabel");
            RectTransform srt = shadowObj.AddComponent<RectTransform>();
            srt.SetParent(_pageBadgeObj.transform, false);
            srt.anchorMin = Vector2.zero;
            srt.anchorMax = Vector2.one;
            srt.offsetMin = new Vector2(2.2f, -2.2f);
            srt.offsetMax = new Vector2(2.2f, -2.2f);

            _pageBadgeShadowTmp = shadowObj.AddComponent<TextMeshProUGUI>();
            _pageBadgeShadowTmp.fontSize = 23f;
            _pageBadgeShadowTmp.enableAutoSizing = true;
            _pageBadgeShadowTmp.fontSizeMin = 15f;
            _pageBadgeShadowTmp.fontSizeMax = 24f;
            _pageBadgeShadowTmp.fontStyle = FontStyles.Bold;
            _pageBadgeShadowTmp.color = new Color(0f, 0f, 0f, 0.88f);
            _pageBadgeShadowTmp.alignment = TextAlignmentOptions.Center;
            _pageBadgeShadowTmp.enableWordWrapping = false;
            _pageBadgeShadowTmp.raycastTarget = false;

            // 2. 游戏原生 TMP 主文字层
            GameObject txtObj = new GameObject("Label");
            RectTransform trt = txtObj.AddComponent<RectTransform>();
            trt.SetParent(_pageBadgeObj.transform, false);
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            _pageBadgeTmp = txtObj.AddComponent<TextMeshProUGUI>();
            _pageBadgeTmp.fontSize = 23f;
            _pageBadgeTmp.enableAutoSizing = true;
            _pageBadgeTmp.fontSizeMin = 15f;
            _pageBadgeTmp.fontSizeMax = 24f;
            _pageBadgeTmp.fontStyle = FontStyles.Bold;
            _pageBadgeTmp.color = new Color(0.95f, 0.78f, 0.36f, 1f);
            _pageBadgeTmp.alignment = TextAlignmentOptions.Center;
            _pageBadgeTmp.enableWordWrapping = false;
            _pageBadgeTmp.raycastTarget = false;

            // 3. 极端兜底 UGUI Text（同样无矩形底板，仅保留细描边与阴影）
            GameObject fbObj = new GameObject("FallbackLabel");
            RectTransform frt = fbObj.AddComponent<RectTransform>();
            frt.SetParent(_pageBadgeObj.transform, false);
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;

            _pageBadgeFallbackText = fbObj.AddComponent<Text>();
            _pageBadgeFallbackText.font = UiFactory.GetFont();
            _pageBadgeFallbackText.fontSize = 22;
            _pageBadgeFallbackText.fontStyle = FontStyle.Bold;
            _pageBadgeFallbackText.color = new Color(0.95f, 0.78f, 0.36f, 1f);
            _pageBadgeFallbackText.alignment = TextAnchor.MiddleCenter;
            _pageBadgeFallbackText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _pageBadgeFallbackText.verticalOverflow = VerticalWrapMode.Overflow;
            _pageBadgeFallbackText.raycastTarget = false;

            Shadow sh = fbObj.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.90f);
            sh.effectDistance = new Vector2(2f, -2f);
            Outline ol = fbObj.AddComponent<Outline>();
            ol.effectColor = new Color(0f, 0f, 0f, 0.75f);
            ol.effectDistance = new Vector2(1f, -1f);
            fbObj.SetActive(false);

            _pageBadgeObj.SetActive(false);
        }

        private static void BuildDrawer(Transform root)
        {
            // 默认停靠在右侧原版按钮列（宽约225px）左侧，完全不遮挡返回主菜单/翻页/商店/帮助/保卫战/切换场景按钮
            _drawerObj = UiFactory.CreatePanel(
                "Drawer", root, ColBgDark,
                new Vector2(1f, 1f), new Vector2(1f, 1f),
                Vector2.zero, Vector2.zero);
            _drawerRt = _drawerObj.GetComponent<RectTransform>();
            _drawerRt.pivot = new Vector2(1f, 1f);
            _drawerRt.sizeDelta = DefaultDrawerSize;
            _drawerRt.anchoredPosition = DefaultDrawerPos;

            VerticalLayoutGroup vlg = _drawerObj.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(10, 10, 10, 10);
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // 标题栏（左侧标题区支持按住拖动整个面板）
            GameObject header = UiFactory.CreateHorizontalRow("Header", _drawerObj.transform, 6f, 34f);
            GameObject titleDragBox = new GameObject("TitleDragBox");
            _drawerDragHandleRt = titleDragBox.AddComponent<RectTransform>();
            _drawerDragHandleRt.SetParent(header.transform, false);
            LayoutElement titleLe = titleDragBox.AddComponent<LayoutElement>();
            titleLe.flexibleWidth = 1f;
            titleLe.preferredHeight = 30f;
            titleLe.minHeight = 30f;
            titleDragBox.AddComponent<Image>().color = new Color(0.16f, 0.21f, 0.27f, 0.55f);
            UiFactory.CreateText("Title", titleDragBox.transform, " ≡ 禅境花园助手  (可拖动)", 18, new Color(0.75f, 0.96f, 0.80f, 1f), TextAnchor.MiddleLeft);

            UiFactory.CreateButton("BtnResetPos", header.transform, "归位", 14, ColBtn, Color.white, ResetPanelPositions, 54f, 30f);
            UiFactory.CreateButton("BtnClose", header.transform, "收起", 15, ColBtnRed, Color.white, delegate
            {
                _drawerOpen = false;
                ApplyDrawerVisibility();
            }, 60f, 30f);

            // 4 个页签按钮
            GameObject tabRow = UiFactory.CreateHorizontalRow("Tabs", _drawerObj.transform, 4f, 34f);
            string[] tabNames = new string[] { "临时仓库", "页面管理", "收集目录", "护档/外观" };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                Button tb = UiFactory.CreateButton("Tab" + i, tabRow.transform, tabNames[i], 15, ColTabIdle, Color.white, delegate { SwitchTab(idx); }, 0f, 32f);
                LayoutElement le = tb.gameObject.AddComponent<LayoutElement>();
                le.flexibleWidth = 1f;
                _tabBgs[i] = tb.GetComponent<Image>();
            }

            // 4 个页签内容容器
            _tabBodies[0] = BuildWarehouseTab(_drawerObj.transform);
            _tabBodies[1] = BuildPageTab(_drawerObj.transform);
            _tabBodies[2] = BuildCatalogTab(_drawerObj.transform);
            _tabBodies[3] = BuildBackupAndLilyTab(_drawerObj.transform);
        }

        // =================== Tab 0: 临时仓库 / 跨页托盘 ===================

        private static GameObject BuildWarehouseTab(Transform parent)
        {
            GameObject body = CreateTabContainer("TabWarehouse", parent);

            _whSummaryText = AddInfoLabel(body.transform, "临时仓库（跨页多格暂存托盘，持久化防丢）：0 株", 15, new Color(0.85f, 0.92f, 1f, 1f), 24f);

            GameObject row1 = UiFactory.CreateHorizontalRow("WhRow1", body.transform, 6f, 32f);
            Button bPick = UiFactory.CreateButton("WhPick", row1.transform, "开启点选入库", 14, ColBtn, Color.white, ToggleStorePickMode, 0f, 30f);
            bPick.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            _whPickBtnLabel = bPick.GetComponentInChildren<Text>();
            _whPickBtnBg = bPick.GetComponent<Image>();

            Button bAll = UiFactory.CreateButton("WhAll", row1.transform, "整页收进仓库", 14, ColBtnWarn, Color.white, delegate
            {
                int n = PageAndWarehouseManager.StoreCurrentPageOrRow(-1);
                ShowToast(n > 0 ? string.Format("已将当前页 {0} 株植物收进临时仓库", n) : "当前页没有可收入仓库的植物");
            }, 0f, 30f);
            bAll.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            // 按行收入
            GameObject row2 = UiFactory.CreateHorizontalRow("WhRow2", body.transform, 4f, 30f);
            for (int r = 0; r < 4; r++)
            {
                int rowIdx = r;
                Button rb = UiFactory.CreateButton("WhR" + r, row2.transform, string.Format("收第{0}行", r + 1), 14, ColBtn, Color.white, delegate
                {
                    int n = PageAndWarehouseManager.StoreCurrentPageOrRow(rowIdx);
                    ShowToast(n > 0 ? string.Format("已收第 {0} 行共 {1} 株进仓库", rowIdx + 1, n) : string.Format("第 {0} 行没有植物", rowIdx + 1));
                }, 0f, 28f);
                rb.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            }

            // 批量放回
            GameObject row3 = UiFactory.CreateHorizontalRow("WhRow3", body.transform, 6f, 32f);
            Button bPutAll = UiFactory.CreateButton("WhPutAll", row3.transform, "全部放回当前页", 14, ColBtnGreen, Color.white, delegate
            {
                int n = PageAndWarehouseManager.PlaceAllWarehouseToCurrentPage(false);
                ShowToast(n > 0 ? string.Format("已放回 {0} 株到当前页空位", n) : "无法放回（仓库为空或当前页已满）");
            }, 0f, 30f);
            bPutAll.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            Button bPutOrig = UiFactory.CreateButton("WhPutOrig", row3.transform, "按原位放回当前页", 14, ColBtnBlue, Color.white, delegate
            {
                int n = PageAndWarehouseManager.PlaceAllWarehouseToCurrentPage(true);
                ShowToast(n > 0 ? string.Format("已按原位置优先放回 {0} 株到当前页", n) : "无法放回（仓库为空或当前页已满）");
            }, 0f, 30f);
            bPutOrig.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            // 仓库搜索与分页栏（支持 700+ 株秒开检索）
            GameObject whSearchRow = UiFactory.CreateHorizontalRow("WhSearchRow", body.transform, 5f, 32f);
            _whSearchInput = UiFactory.CreateInputField("WhSearch", whSearchRow.transform, "搜索仓库植物（中文名/ID/染色）...", 14, 0f, 30f, delegate(string val)
            {
                if (_suppressInputEvents) return;
                _whSearch = val == null ? "" : val.Trim();
                _whPage = 0;
                RefreshWarehouseTab();
            });
            UiFactory.CreateButton("WhSearchClr", whSearchRow.transform, "清空", 13, ColBtn, Color.white, delegate
            {
                _whSearch = "";
                _whPage = 0;
                _suppressInputEvents = true;
                _whSearchInput.text = "";
                _suppressInputEvents = false;
                RefreshWarehouseTab();
            }, 50f, 30f);

            GameObject whPageRow = UiFactory.CreateHorizontalRow("WhPageRow", body.transform, 5f, 28f);
            UiFactory.CreateButton("WhPrev", whPageRow.transform, "←上页", 13, ColBtn, Color.white, delegate
            {
                if (_whPage > 0) { _whPage--; RefreshWarehouseTab(); }
            }, 64f, 26f);
            _whPageInfoText = UiFactory.CreateText("WhPageInfo", whPageRow.transform, "第 1/1 页", 13, new Color(0.84f, 0.90f, 0.96f, 1f), TextAnchor.MiddleCenter);
            _whPageInfoText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UiFactory.CreateButton("WhNext", whPageRow.transform, "下页→", 13, ColBtn, Color.white, delegate
            {
                _whPage++;
                RefreshWarehouseTab();
            }, 64f, 26f);

            ScrollRect sr;
            _whListContent = UiFactory.CreateScrollView("WhScroll", body.transform, out sr);
            return body;
        }

        private static void RefreshWarehouseTab()
        {
            List<StoredPlantRecord> list = GardenMetaStore.Data.WarehousePlants;
            if (_whSummaryText != null)
                _whSummaryText.text = string.Format("临时仓库 / 跨页托盘：共 {0} 株（点[单独摆放]可自由翻页摆到任意空位）", list.Count);
            if (_whPickBtnLabel != null)
                _whPickBtnLabel.text = GloveAndInteractionPatches.StorePickMode ? "点选入库中（点此退出）" : "开启点选入库";
            if (_whPickBtnBg != null)
                _whPickBtnBg.color = GloveAndInteractionPatches.StorePickMode ? ColBtnWarn : ColBtn;

            UiFactory.ClearChildren(_whListContent);
            if (list.Count == 0)
            {
                if (_whPageInfoText != null) _whPageInfoText.text = "第 0/0 页 (0 株)";
                AddInfoLabel(_whListContent, "临时仓库为空。可点击“开启点选入库”或“整页收进仓库”将多株植物暂存到这里。", 14, new Color(0.68f, 0.72f, 0.78f, 1f), 46f);
                return;
            }

            string kw = _whSearch == null ? "" : _whSearch.Trim();
            List<StoredPlantRecord> filtered = new List<StoredPlantRecord>();
            for (int i = 0; i < list.Count; i++)
            {
                StoredPlantRecord rec = list[i];
                if (!string.IsNullOrEmpty(kw))
                {
                    PlantType pt = (PlantType)rec.PlantTypeId;
                    string disp = PlantCatalogHelper.GetPlantDisplayName(pt, rec.LilyDyeType, rec.VariantForm);
                    string en = pt.ToString();
                    bool hit =
                        (disp != null && disp.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0) ||
                        (en != null && en.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0) ||
                        rec.PlantTypeId.ToString().IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!hit) continue;
                }
                filtered.Add(rec);
            }

            int totalPages = Math.Max(1, (filtered.Count + WhPageSize - 1) / WhPageSize);
            if (_whPage >= totalPages) _whPage = totalPages - 1;
            if (_whPage < 0) _whPage = 0;

            if (_whPageInfoText != null)
                _whPageInfoText.text = string.Format("第 {0}/{1} 页  (匹配 {2} 株)", _whPage + 1, totalPages, filtered.Count);

            if (filtered.Count == 0)
            {
                AddInfoLabel(_whListContent, "仓库中没有匹配的植物，请更换关键词。", 14, new Color(0.68f, 0.72f, 0.78f, 1f), 34f);
                return;
            }

            int start = _whPage * WhPageSize;
            int end = Math.Min(filtered.Count, start + WhPageSize);
            for (int i = start; i < end; i++)
            {
                StoredPlantRecord rec = filtered[i];
                GameObject card = UiFactory.CreateHorizontalRow("WhItem" + i, _whListContent, 5f, 36f);
                Image cardBg = card.AddComponent<Image>();
                cardBg.color = ColBgCard;
                HorizontalLayoutGroup chlg = card.GetComponent<HorizontalLayoutGroup>();
                chlg.padding = new RectOffset(6, 6, 3, 3);

                string pName = PlantCatalogHelper.GetPlantDisplayName((PlantType)rec.PlantTypeId, rec.LilyDyeType, rec.VariantForm);
                string info = string.Format("#{0} {1}  阶{2}/好感{3}", rec.PlantTypeId, pName, rec.GrowStage, rec.Love);
                Text lbl = UiFactory.CreateText("Txt", card.transform, info, 14, Color.white, TextAnchor.MiddleLeft);
                lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                UiFactory.CreateButton("BtnTake", card.transform, "单独摆放", 13, ColBtnGreen, Color.white, delegate
                {
                    GloveAndInteractionPatches.StartWarehousePlace(rec);
                }, 76f, 28f);

                UiFactory.CreateButton("BtnQuickPut", card.transform, "放空位", 13, ColBtnBlue, Color.white, delegate
                {
                    GardenUI ui = GardenUI.Instance;
                    if (ui == null || ui.inStore) { ShowToast("请先退出商店"); return; }
                    for (int r = 0; r < 4; r++)
                    {
                        for (int c = 0; c < 8; c++)
                        {
                            if (GloveAndInteractionPatches.FindPlantAtBox(ui, c, r) == null)
                            {
                                if (GloveAndInteractionPatches.PlaceRecordAt(ui, rec, ui.currentPage, c, r, true))
                                {
                                    try { GameAPP.PlaySound(114, 0.5f, 1f); } catch { }
                                    MarkDirty();
                                    ShowToast(string.Format("已放至当前页 ({0}行{1}列)", r + 1, c + 1));
                                    return;
                                }
                            }
                        }
                    }
                    ShowToast("当前页已满，无空位可放");
                }, 60f, 28f);
            }
        }

        // =================== Tab 1: 页面管理（页名/插空页/整页调序） ===================

        private static GameObject BuildPageTab(Transform parent)
        {
            GameObject body = CreateTabContainer("TabPage", parent);

            _pageCurInfoText = AddInfoLabel(body.transform, "当前页：第 1/64 页", 16, new Color(0.82f, 0.96f, 0.85f, 1f), 26f);

            // 自定义页名
            GameObject nameRow = UiFactory.CreateHorizontalRow("NameRow", body.transform, 5f, 34f);
            _pageNameInput = UiFactory.CreateInputField("PageNameInput", nameRow.transform, "输入当前页自定义名称（最多20字）...", 15, 0f, 32f, null);
            _pageNameInput.characterLimit = GardenMetaStore.MaxPageNameLength;
            UiFactory.CreateButton("BtnSaveName", nameRow.transform, "保存页名", 14, ColBtnGreen, Color.white, delegate
            {
                GardenUI ui = GardenUI.Instance;
                if (ui == null) return;
                GardenMetaStore.SetPageName(ui.currentPage, _pageNameInput.text);
                PageHookPatches.RefreshPageTitle(ui);
                MarkDirty();
                ShowToast(string.Format("第 {0} 页名称已保存", ui.currentPage + 1));
            }, 78f, 32f);
            UiFactory.CreateButton("BtnClearName", nameRow.transform, "清除", 14, ColBtn, Color.white, delegate
            {
                GardenUI ui = GardenUI.Instance;
                if (ui == null) return;
                GardenMetaStore.SetPageName(ui.currentPage, "");
                _pageNameInput.text = "";
                PageHookPatches.RefreshPageTitle(ui);
                MarkDirty();
                ShowToast("已清除当前页名");
            }, 52f, 32f);

            // 添加空页（把后面的空页插进来）
            AddInfoLabel(body.transform, "添加空页（将后面最近的空页插进来，中间页自动顺延）", 13, new Color(0.72f, 0.80f, 0.88f, 1f), 20f);
            GameObject insRow = UiFactory.CreateHorizontalRow("InsRow", body.transform, 5f, 32f);
            Button bInsHere = UiFactory.CreateButton("InsHere", insRow.transform, "当前页插入空页", 14, ColBtnGreen, Color.white, delegate
            {
                GardenUI ui = GardenUI.Instance;
                if (ui == null) return;
                string msg;
                PageAndWarehouseManager.InsertBlankPageAt(ui.currentPage, out msg);
                ShowToast(msg);
            }, 0f, 30f);
            bInsHere.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            Button bInsNext = UiFactory.CreateButton("InsNext", insRow.transform, "下一页插入空页", 14, ColBtnBlue, Color.white, delegate
            {
                GardenUI ui = GardenUI.Instance;
                if (ui == null) return;
                string msg;
                PageAndWarehouseManager.InsertBlankPageAt(ui.currentPage + 1, out msg);
                ShowToast(msg);
            }, 0f, 30f);
            bInsNext.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            Button bRemEmpty = UiFactory.CreateButton("RemEmpty", insRow.transform, "移除当前空页", 13, ColBtnWarn, Color.white, delegate
            {
                GardenUI ui = GardenUI.Instance;
                if (ui == null) return;
                string msg;
                PageAndWarehouseManager.RemoveBlankPageAt(ui.currentPage, out msg);
                ShowToast(msg);
            }, 102f, 30f);

            // 整页调序
            AddInfoLabel(body.transform, "整页调序（同步移动植物、页名、睡莲染色与魔法寒冰形态）", 13, new Color(0.72f, 0.80f, 0.88f, 1f), 20f);
            GameObject swapRow = UiFactory.CreateHorizontalRow("SwapRow", body.transform, 5f, 32f);
            Button bPrev = UiFactory.CreateButton("SwapPrev", swapRow.transform, "←前移一页", 14, ColBtn, Color.white, delegate
            {
                GardenUI ui = GardenUI.Instance;
                if (ui == null) return;
                string msg;
                PageAndWarehouseManager.SwapPages(ui.currentPage, ui.currentPage - 1, out msg);
                ShowToast(msg);
            }, 96f, 30f);
            Button bNext = UiFactory.CreateButton("SwapNext", swapRow.transform, "后移一页→", 14, ColBtn, Color.white, delegate
            {
                GardenUI ui = GardenUI.Instance;
                if (ui == null) return;
                string msg;
                PageAndWarehouseManager.SwapPages(ui.currentPage, ui.currentPage + 1, out msg);
                ShowToast(msg);
            }, 96f, 30f);
            _swapTargetInput = UiFactory.CreateInputField("SwapTarget", swapRow.transform, "目标页(1-64)", 14, 0f, 30f, null);
            UiFactory.CreateButton("SwapGo", swapRow.transform, "互换", 14, ColBtnBlue, Color.white, delegate
            {
                GardenUI ui = GardenUI.Instance;
                if (ui == null) return;
                int targetNum;
                if (!int.TryParse(_swapTargetInput.text.Trim(), out targetNum) || targetNum < 1 || targetNum > 64)
                {
                    ShowToast("请输入 1~64 之间的有效页码");
                    return;
                }
                string msg;
                PageAndWarehouseManager.SwapPages(ui.currentPage, targetNum - 1, out msg);
                ShowToast(msg);
            }, 60f, 30f);

            // 64 页列表标题行
            GameObject listHead = UiFactory.CreateHorizontalRow("PageListHead", body.transform, 6f, 28f);
            Text lh = UiFactory.CreateText("LH", listHead.transform, "页面导航目录（点击直达）", 14, new Color(0.85f, 0.90f, 0.96f, 1f), TextAnchor.MiddleLeft);
            lh.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Button bShowAll = UiFactory.CreateButton("BtnShowAll64", listHead.transform, "显示全部64页", 13, ColBtn, Color.white, delegate
            {
                _showAll64Pages = !_showAll64Pages;
                RefreshPageTab();
            }, 116f, 26f);
            _showAllPagesLabel = bShowAll.GetComponentInChildren<Text>();

            ScrollRect sr;
            _pageListContent = UiFactory.CreateScrollView("PageScroll", body.transform, out sr);
            return body;
        }

        private static void RefreshPageTab()
        {
            GardenUI ui = GardenUI.Instance;
            int curPage = ui != null ? ui.currentPage : 0;
            string curName = GardenMetaStore.GetPageName(curPage);
            int curCnt = PageAndWarehouseManager.GetPagePlantCount(curPage);

            if (_pageCurInfoText != null)
            {
                _pageCurInfoText.text = string.IsNullOrEmpty(curName)
                    ? string.Format("当前：第 {0}/64 页  ({1}/32 株)", curPage + 1, curCnt)
                    : string.Format("当前：第 {0}/64 页 [{1}]  ({2}/32 株)", curPage + 1, curName, curCnt);
            }
            if (_pageNameInput != null && !IsTypingInInputField())
            {
                _pageNameInput.text = curName;
            }
            if (_showAllPagesLabel != null)
            {
                _showAllPagesLabel.text = _showAll64Pages ? "仅看非空/已命名" : "显示全部64页";
            }

            UiFactory.ClearChildren(_pageListContent);
            for (int p = 0; p < 64; p++)
            {
                int cnt = PageAndWarehouseManager.GetPagePlantCount(p);
                string nm = GardenMetaStore.GetPageName(p);
                if (!_showAll64Pages && cnt == 0 && string.IsNullOrEmpty(nm) && p != curPage)
                    continue;

                int pageIdx = p;
                GameObject row = UiFactory.CreateHorizontalRow("PItem" + p, _pageListContent, 6f, 32f);
                Image rbg = row.AddComponent<Image>();
                rbg.color = (p == curPage) ? new Color(0.18f, 0.36f, 0.25f, 0.96f) : ColBgCard;
                row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(8, 6, 2, 2);

                string label = string.IsNullOrEmpty(nm)
                    ? string.Format("第 {0:D2} 页   ({1}/32 株)", p + 1, cnt)
                    : string.Format("第 {0:D2} 页  {1}   ({2}/32 株)", p + 1, nm, cnt);
                Text t = UiFactory.CreateText("PTxt", row.transform, label, 14,
                    cnt == 0 ? new Color(0.68f, 0.74f, 0.80f, 1f) : Color.white, TextAnchor.MiddleLeft);
                t.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                UiFactory.CreateButton("PGo", row.transform, p == curPage ? "当前" : "跳转", 13,
                    p == curPage ? ColBtnGreen : ColBtnBlue, Color.white, delegate
                {
                    if (GardenUI.Instance != null && !GardenUI.Instance.inStore)
                    {
                        PageAndWarehouseManager.NavigateToPage(GardenUI.Instance, pageIdx, false);
                    }
                    else
                    {
                        ShowToast("请先退出商店再翻页");
                    }
                }, 56f, 26f);
            }
        }

        // =================== Tab 2: 收集目录 / 搜索定位 / 缺漏清单 ===================

        private static GameObject BuildCatalogTab(Transform parent)
        {
            GameObject body = CreateTabContainer("TabCatalog", parent);

            _catProgressText = AddInfoLabel(body.transform, "正在统计图鉴收集进度...", 15, new Color(0.96f, 0.90f, 0.62f, 1f), 24f);

            GameObject filterRow = UiFactory.CreateHorizontalRow("CatFilters", body.transform, 5f, 30f);
            string[] fNames = new string[] { "全部图鉴", "已拥有", "缺漏清单" };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                Button fb = UiFactory.CreateButton("CatF" + i, filterRow.transform, fNames[i], 14, ColTabIdle, Color.white, delegate
                {
                    _catalogFilter = idx;
                    _confirmExchangeKey = null;
                    RefreshCatalogTab();
                }, 0f, 28f);
                fb.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                _catFilterBgs[i] = fb.GetComponent<Image>();
            }

            GameObject searchRow = UiFactory.CreateHorizontalRow("CatSearchRow", body.transform, 5f, 34f);
            _catSearchInput = UiFactory.CreateInputField("CatSearch", searchRow.transform, "搜索中文名 / ID / 英文名...", 15, 0f, 32f, delegate(string val)
            {
                if (_suppressInputEvents) return;
                _catalogSearch = val == null ? "" : val.Trim();
                RefreshCatalogTab();
            });
            UiFactory.CreateButton("CatSearchClr", searchRow.transform, "清空", 14, ColBtn, Color.white, delegate
            {
                _catalogSearch = "";
                _suppressInputEvents = true;
                _catSearchInput.text = "";
                _suppressInputEvents = false;
                RefreshCatalogTab();
            }, 56f, 32f);

            // 金币兑换成长形态选择栏（仅开启金币兑换时显示）
            _catExchangeModeRow = UiFactory.CreateHorizontalRow("CatExchangeModeRow", body.transform, 5f, 28f);
            Text modeLbl = UiFactory.CreateText("ModeLbl", _catExchangeModeRow.transform, "兑换入库形态：", 13, new Color(0.84f, 0.92f, 0.98f, 1f), TextAnchor.MiddleLeft);
            LayoutElement modeLe = modeLbl.gameObject.AddComponent<LayoutElement>();
            modeLe.preferredWidth = 100f;
            modeLe.minWidth = 100f;

            Button bMature = UiFactory.CreateButton("BtnExMature", _catExchangeModeRow.transform, "完全成熟体", 13, ColTabActive, Color.white, delegate
            {
                if (Plugin.ExchangeMatureByDefault != null) Plugin.ExchangeMatureByDefault.Value = true;
                _confirmExchangeKey = null;
                ShowToast("已切换兑换入库形态：完全成熟体（取出即成年满好感）");
                RefreshCatalogTab();
            }, 0f, 26f);
            bMature.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            _catMatureBtnBg = bMature.GetComponent<Image>();

            Button bSprout = UiFactory.CreateButton("BtnExSprout", _catExchangeModeRow.transform, "幼年体(需培育)", 13, ColTabIdle, Color.white, delegate
            {
                if (Plugin.ExchangeMatureByDefault != null) Plugin.ExchangeMatureByDefault.Value = false;
                _confirmExchangeKey = null;
                ShowToast("已切换兑换入库形态：幼年体（保留浇水培育过程）");
                RefreshCatalogTab();
            }, 0f, 26f);
            bSprout.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            _catSproutBtnBg = bSprout.GetComponent<Image>();

            ScrollRect sr;
            _catListContent = UiFactory.CreateScrollView("CatScroll", body.transform, out sr);
            return body;
        }

        private static void RefreshCatalogTab()
        {
            for (int i = 0; i < 3; i++)
            {
                if (_catFilterBgs[i] != null)
                    _catFilterBgs[i].color = (i == _catalogFilter) ? ColTabActive : ColTabIdle;
            }

            int ownedSpecies, totalSpecies;
            List<PlantCatalogEntry> all = PlantCatalogHelper.BuildCatalog(out ownedSpecies, out totalSpecies);
            int missing = Math.Max(0, totalSpecies - ownedSpecies);
            float pct = totalSpecies > 0 ? (100f * ownedSpecies / totalSpecies) : 0f;
            bool exchangeEnabled = Plugin.EnableCatalogExchange != null && Plugin.EnableCatalogExchange.Value;
            bool exchangeOnlyMissing = Plugin.ExchangeOnlyMissing == null || Plugin.ExchangeOnlyMissing.Value;
            bool exchangeMature = Plugin.ExchangeMatureByDefault == null || Plugin.ExchangeMatureByDefault.Value;

            if (_catExchangeModeRow != null)
            {
                _catExchangeModeRow.SetActive(exchangeEnabled);
                if (exchangeEnabled)
                {
                    if (_catMatureBtnBg != null) _catMatureBtnBg.color = exchangeMature ? ColTabActive : ColTabIdle;
                    if (_catSproutBtnBg != null) _catSproutBtnBg.color = exchangeMature ? ColTabIdle : ColTabActive;
                }
            }

            if (_catProgressText != null)
            {
                if (exchangeEnabled)
                {
                    _catProgressText.text = string.Format("进度：{0}/{1} ({2:F1}%) · 缺漏 {3} · 金币：{4}",
                        ownedSpecies, totalSpecies, pct, missing, PlantCatalogHelper.GetCurrentCoins());
                }
                else
                {
                    _catProgressText.text = string.Format("收集进度：{0} / {1} 种 ({2:F1}%)  ·  缺漏 {3} 种",
                        ownedSpecies, totalSpecies, pct, missing);
                }
            }

            UiFactory.ClearChildren(_catListContent);
            string kw = _catalogSearch == null ? "" : _catalogSearch.Trim();
            int shown = 0;
            const int MaxVisibleRows = 160;

            for (int i = 0; i < all.Count; i++)
            {
                PlantCatalogEntry e = all[i];
                if (_catalogFilter == 1 && e.TotalCount == 0) continue;
                if (_catalogFilter == 2 && e.TotalCount > 0) continue;

                if (!string.IsNullOrEmpty(kw))
                {
                    bool hit =
                        (e.Name != null && e.Name.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0) ||
                        (e.EnumName != null && e.EnumName.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0) ||
                        e.TypeId.ToString().IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!hit) continue;
                }

                shown++;
                if (shown > MaxVisibleRows) continue;

                PlantCatalogEntry cap = e;
                GameObject row = UiFactory.CreateHorizontalRow("CatRow" + e.TypeId, _catListContent, 5f, 34f);
                Image rbg = row.AddComponent<Image>();
                rbg.color = e.TotalCount > 0 ? ColBgCard : new Color(0.20f, 0.14f, 0.14f, 0.92f);
                row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(6, 6, 2, 2);

                string locText;
                if (e.TotalCount == 0)
                {
                    locText = "未收集";
                }
                else
                {
                    List<string> locs = new List<string>();
                    for (int k = 0; k < e.Pages.Count && k < 3; k++)
                        locs.Add((e.Pages[k] + 1) + "页");
                    if (e.Pages.Count > 3) locs.Add("...");
                    if (e.WarehouseCount > 0) locs.Add("仓×" + e.WarehouseCount);
                    locText = string.Format("×{0} [{1}]", e.TotalCount, string.Join(",", locs.ToArray()));
                }

                string line = string.Format("#{0} {1}   {2}", e.TypeId, e.Name, locText);
                Text t = UiFactory.CreateText("CTxt", row.transform, line, 14,
                    e.TotalCount > 0 ? Color.white : new Color(1f, 0.72f, 0.72f, 1f), TextAnchor.MiddleLeft);
                t.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                if (e.GardenCount > 0)
                {
                    UiFactory.CreateButton("CLoc", row.transform, "定位", 13, ColBtnGreen, Color.white, delegate
                    {
                        PlantCatalogHelper.JumpAndLocatePlant(cap.Type, cap.LilyDyeType);
                    }, 54f, 26f);
                }
                else if (e.WarehouseCount > 0)
                {
                    UiFactory.CreateButton("CWh", row.transform, "去仓库", 13, ColBtnBlue, Color.white, delegate
                    {
                        SwitchTab(0);
                    }, 60f, 26f);
                }

                bool canExchange = exchangeEnabled && (e.TotalCount == 0 || !exchangeOnlyMissing);
                if (canExchange)
                {
                    int price = PlantCatalogHelper.GetExchangePrice(cap);
                    string exKey = PlantCatalogHelper.GetEntryKey(cap);
                    bool isConfirming = (_confirmExchangeKey == exKey);
                    string btnText = isConfirming
                        ? string.Format("确认?({0})", price)
                        : string.Format("兑换({0})", price);
                    UiFactory.CreateButton("CEx", row.transform, btnText, 12,
                        isConfirming ? ColBtnRed : ColBtnWarn, Color.white, delegate
                    {
                        bool buyMature = Plugin.ExchangeMatureByDefault == null || Plugin.ExchangeMatureByDefault.Value;
                        string stageDesc = buyMature ? "完全成熟体" : "幼年体·需培育";
                        if (_confirmExchangeKey != exKey)
                        {
                            _confirmExchangeKey = exKey;
                            ShowToast(string.Format("再次点击确认：花费 {0} 金币兑换 [{1}]（{2}）到临时仓库", price, cap.Name, stageDesc));
                            RefreshCatalogTab();
                            return;
                        }
                        _confirmExchangeKey = null;
                        string msg;
                        PlantCatalogHelper.ExchangePlantWithCoins(cap, buyMature, out msg);
                        ShowToast(msg);
                        MarkDirty();
                        RefreshCatalogTab();
                    }, isConfirming ? 92f : 86f, 26f);
                }
            }

            if (shown == 0)
            {
                AddInfoLabel(_catListContent, "没有匹配的植物条目。", 14, new Color(0.70f, 0.74f, 0.80f, 1f), 32f);
            }
            else if (shown > MaxVisibleRows)
            {
                AddInfoLabel(_catListContent, string.Format("当前共匹配 {0} 项，仅显示前 {1} 项，请输入关键词缩小范围。", shown, MaxVisibleRows),
                    13, new Color(0.95f, 0.84f, 0.55f, 1f), 34f);
            }

            if (!exchangeEnabled && _catalogFilter == 2 && missing > 0)
            {
                AddInfoLabel(_catListContent, "提示：如需用花园金币补全特殊/二创植物，可在 BepInEx/config/com.custom.zengardenplus.cfg 中将 EnableCatalogExchange 改为 true。",
                    12, new Color(0.70f, 0.78f, 0.86f, 1f), 36f);
            }
        }

        // =================== Tab 3: 存档防丢 & 染色睡莲 ===================

        private static GameObject BuildBackupAndLilyTab(Transform parent)
        {
            GameObject body = CreateTabContainer("TabBackup", parent);

            _saveStatusText = AddInfoLabel(body.transform, "存档保护已启用：原子写盘 + 自动滚动快照 + 损坏隔离恢复", 14, new Color(0.76f, 0.96f, 0.82f, 1f), 36f);

            GameObject bkBtnRow = UiFactory.CreateHorizontalRow("BkRow", body.transform, 6f, 32f);
            Button bManual = UiFactory.CreateButton("BtnManualBk", bkBtnRow.transform, "立即手动备份", 14, ColBtnGreen, Color.white, delegate
            {
                string outPath = GardenMetaStore.CreateManualBackup("manual");
                ShowToast(!string.IsNullOrEmpty(outPath) ? "已创建手动备份快照" : "备份失败，请查看日志");
                RefreshBackupAndLilyTab();
            }, 0f, 30f);
            bManual.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            Button bRef = UiFactory.CreateButton("BtnRefBk", bkBtnRow.transform, "刷新快照列表", 14, ColBtnBlue, Color.white, delegate
            {
                _confirmRestorePath = null;
                RefreshBackupAndLilyTab();
            }, 0f, 30f);
            bRef.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            AddInfoLabel(body.transform, "历史快照（点击两次[恢复]即可回档，恢复前自动备份当前存档）", 13, new Color(0.74f, 0.82f, 0.90f, 1f), 20f);
            ScrollRect bkSr;
            _backupListContent = UiFactory.CreateScrollView("BkScroll", body.transform, out bkSr);

            AddInfoLabel(body.transform, "当前页外观切换（魔法寒冰射手形态 / 睡莲染色，睡莲也可 Shift 拖拽染色）", 13, new Color(0.76f, 0.95f, 0.85f, 1f), 22f);
            ScrollRect lilySr;
            _lilyListContent = UiFactory.CreateScrollView("LilyScroll", body.transform, out lilySr);

            return body;
        }

        private static void RefreshBackupAndLilyTab()
        {
            List<BackupEntryInfo> backups = GardenMetaStore.ListBackups();
            if (_saveStatusText != null)
            {
                _saveStatusText.text = string.Format("状态：{0}  |  可用快照：{1} 份\n已修复：平安果 · 新土豆雷 · 染色睡莲 · 全息黑曜石 · 魔法寒冰多形态 · 诅咒植物",
                    GardenMetaStore.LastSaveStatus, backups.Count);
            }

            // 1. 快照列表
            UiFactory.ClearChildren(_backupListContent);
            if (backups.Count == 0)
            {
                AddInfoLabel(_backupListContent, "暂无历史快照，可点上方“立即手动备份”留存首份快照。", 13, new Color(0.7f, 0.75f, 0.8f, 1f), 30f);
            }
            else
            {
                int limit = Math.Min(backups.Count, 25);
                for (int i = 0; i < limit; i++)
                {
                    BackupEntryInfo bk = backups[i];
                    bool isConfirming = (_confirmRestorePath == bk.FilePath);
                    GameObject row = UiFactory.CreateHorizontalRow("BkItem" + i, _backupListContent, 5f, 32f);
                    Image rbg = row.AddComponent<Image>();
                    rbg.color = ColBgCard;
                    row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(6, 6, 2, 2);

                    string txt = string.Format("{0}  ({1}株)  {2}",
                        bk.LastWriteTime.ToString("MM-dd HH:mm:ss"), bk.PlantCount, bk.FileName);
                    Text t = UiFactory.CreateText("BT", row.transform, txt, 13, Color.white, TextAnchor.MiddleLeft);
                    t.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                    UiFactory.CreateButton("BRest", row.transform, isConfirming ? "确认恢复?" : "恢复", 13,
                        isConfirming ? ColBtnRed : ColBtnWarn, Color.white, delegate
                    {
                        if (_confirmRestorePath != bk.FilePath)
                        {
                            _confirmRestorePath = bk.FilePath;
                            ShowToast("再次点击 [确认恢复?] 执行回档（当前存档会自动先备份）");
                            RefreshBackupAndLilyTab();
                            return;
                        }
                        _confirmRestorePath = null;
                        string msg;
                        GardenMetaStore.RestoreBackup(bk.FilePath, out msg);
                        ShowToast(msg);
                        MarkDirty();
                        RefreshBackupAndLilyTab();
                    }, isConfirming ? 82f : 56f, 26f);
                }
            }

            // 2. 当前页外观切换区（魔法寒冰射手形态 + 染色睡莲）
            UiFactory.ClearChildren(_lilyListContent);
            GardenUI ui = GardenUI.Instance;
            int foundAppearanceCards = 0;
            if (ui != null && !ui.inStore && ui.gardenPlants != null)
            {
                // 2a. 魔法寒冰射手形态切换
                for (int i = 0; i < ui.gardenPlants.Count; i++)
                {
                    GardenPlant gp = ui.gardenPlants[i];
                    if (gp == null || gp.data == null || !PlantBugFixPatches.IsMagicSnowPlantId((int)gp.data.thePlantType))
                        continue;
                    foundAppearanceCards++;
                    GardenPlant capGp = gp;
                    int curForm = GardenMetaStore.GetMagicSnowForm(gp.data.page, gp.data.thePlantColumn, gp.data.thePlantRow);

                    GameObject card = new GameObject("MagicSnowCard" + i);
                    RectTransform crt = card.AddComponent<RectTransform>();
                    crt.SetParent(_lilyListContent, false);
                    card.AddComponent<Image>().color = ColBgCard;
                    VerticalLayoutGroup cv = card.AddComponent<VerticalLayoutGroup>();
                    cv.padding = new RectOffset(6, 6, 4, 4);
                    cv.spacing = 4f;
                    cv.childControlWidth = true;
                    cv.childControlHeight = true;
                    cv.childForceExpandWidth = true;
                    cv.childForceExpandHeight = false;

                    AddInfoLabel(card.transform, string.Format("魔法寒冰射手 ({0}行{1}列)  当前：{2}",
                        gp.data.thePlantRow + 1, gp.data.thePlantColumn + 1, PlantBugFixPatches.GetMagicSnowFormLabel(curForm)),
                        14, new Color(0.76f, 0.92f, 1f, 1f), 22f);

                    GameObject brow = UiFactory.CreateHorizontalRow("MSR", card.transform, 4f, 26f);
                    for (int k = 0; k < PlantBugFixPatches.MagicSnowFormOrder.Length; k++)
                    {
                        int formId = PlantBugFixPatches.MagicSnowFormOrder[k];
                        string fLabel = PlantBugFixPatches.GetMagicSnowFormLabel(formId);
                        Button fb = UiFactory.CreateButton("MSF" + formId, brow.transform, fLabel, 12,
                            formId == curForm ? ColBtnBlue : ColBtn, Color.white, delegate
                        {
                            PlantBugFixPatches.SetMagicSnowFormOnPlant(capGp, formId);
                            RefreshBackupAndLilyTab();
                        }, 0f, 24f);
                        fb.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                    }
                }

                // 2b. 染色睡莲换色
                for (int i = 0; i < ui.gardenPlants.Count; i++)
                {
                    GardenPlant gp = ui.gardenPlants[i];
                    if (gp == null || gp.data == null || (int)gp.data.thePlantType != PlantBugFixPatches.PlantIdLilyPad)
                        continue;
                    foundAppearanceCards++;
                    GardenPlant capGp = gp;
                    int curDye = GardenMetaStore.GetLilyDye(gp.data.page, gp.data.thePlantColumn, gp.data.thePlantRow);

                    GameObject card = new GameObject("LilyCard" + i);
                    RectTransform crt = card.AddComponent<RectTransform>();
                    crt.SetParent(_lilyListContent, false);
                    card.AddComponent<Image>().color = ColBgCard;
                    VerticalLayoutGroup cv = card.AddComponent<VerticalLayoutGroup>();
                    cv.padding = new RectOffset(6, 6, 4, 4);
                    cv.spacing = 4f;
                    cv.childControlWidth = true;
                    cv.childControlHeight = true;
                    cv.childForceExpandWidth = true;
                    cv.childForceExpandHeight = false;

                    AddInfoLabel(card.transform, string.Format("睡莲 ({0}行{1}列)  当前：{2}",
                        gp.data.thePlantRow + 1, gp.data.thePlantColumn + 1, PlantBugFixPatches.GetLilyDyeLabel(curDye)),
                        14, new Color(0.82f, 1f, 0.88f, 1f), 22f);

                    // 分两行放 9 个染色按钮
                    for (int r = 0; r < 2; r++)
                    {
                        GameObject brow = UiFactory.CreateHorizontalRow("LR" + r, card.transform, 4f, 26f);
                        int start = r == 0 ? 0 : 5;
                        int end = r == 0 ? 5 : PlantBugFixPatches.LilyDyeOrder.Length;
                        for (int k = start; k < end; k++)
                        {
                            int dyeId = PlantBugFixPatches.LilyDyeOrder[k];
                            string dLabel = PlantBugFixPatches.GetLilyDyeLabel(dyeId);
                            Button db = UiFactory.CreateButton("D" + dyeId, brow.transform, dLabel, 12,
                                dyeId == curDye ? ColBtnGreen : ColBtn, Color.white, delegate
                            {
                                PlantBugFixPatches.SetLilyDyeOnPlant(capGp, dyeId);
                                RefreshBackupAndLilyTab();
                            }, 0f, 24f);
                            db.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                        }
                    }
                }
            }
            if (foundAppearanceCards == 0)
            {
                AddInfoLabel(_lilyListContent, "当前页没有可切换外观的植物。翻到含魔法寒冰射手（1443）或睡莲（12）的页面即可在此一键切换。",
                    13, new Color(0.70f, 0.75f, 0.80f, 1f), 34f);
            }
        }

        private static GameObject CreateTabContainer(string name, Transform parent)
        {
            GameObject body = new GameObject(name);
            RectTransform rt = body.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            LayoutElement le = body.AddComponent<LayoutElement>();
            le.flexibleHeight = 1f;
            le.flexibleWidth = 1f;
            VerticalLayoutGroup vlg = body.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            return body;
        }

        private static Text AddInfoLabel(Transform parent, string text, int fontSize, Color color, float height)
        {
            GameObject go = new GameObject("InfoLbl");
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            Text t = UiFactory.CreateText("Txt", go.transform, text, fontSize, color, TextAnchor.MiddleLeft);
            return t;
        }
    }
}
