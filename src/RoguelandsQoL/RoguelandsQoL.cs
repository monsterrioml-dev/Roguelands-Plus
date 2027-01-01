using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

namespace RoguelandsQoL
{
    [BepInPlugin("com.antigravity.roguelands.qol", "Roguelands Plus QoL Suite", "1.6.0")]
    public class RoguelandsQoLPlugin : BaseUnityPlugin
    {
        // ==================== Config Entries ====================
        private ConfigEntry<KeyCode> _keyMenu;
        private ConfigEntry<KeyCode> _keyToggleHP;
        private ConfigEntry<KeyCode> _keyToggleMap;
        private ConfigEntry<KeyCode> _keyToggleFog;
        private ConfigEntry<KeyCode> _keySort;

        // Enemy HP
        private ConfigEntry<bool> _hpEnabled;
        private ConfigEntry<bool> _hpOnlyDamaged;
        private ConfigEntry<bool> _hpShowNumbers;
        private ConfigEntry<float> _hpScale;
        private ConfigEntry<float> _hpYOffset;

        // Minimap
        private ConfigEntry<bool> _mapEnabled;
        private ConfigEntry<bool> _mapFogOfWar;
        private ConfigEntry<bool> _mapShowEnemies;
        private ConfigEntry<bool> _mapShowResources;
        private ConfigEntry<bool> _mapShowChestsLoot;
        private ConfigEntry<bool> _mapDynamicFX;
        private ConfigEntry<float> _mapWidth;
        private ConfigEntry<float> _mapHeight;
        private ConfigEntry<float> _mapMarginR;
        private ConfigEntry<float> _mapMarginT;

        // Inventory / Storage Sorter & Emblem Auto-Forge & Tooltips
        private ConfigEntry<bool> _sortEnabled;
        private ConfigEntry<bool> _sortProtectHotbar;
        private ConfigEntry<bool> _sortAllStoragePages;
        private ConfigEntry<int> _sortMode;
        private ConfigEntry<bool> _emblemAutoBtnEnabled;
        private ConfigEntry<bool> _emblemIncludeHotbar;
        private ConfigEntry<bool> _tierBadgeEnabled;
        private ConfigEntry<bool> _recipeTooltipEnabled;
        private ConfigEntry<bool> _bossPopupBlockEnabled;
        private ConfigEntry<bool> _quickStorageBarEnabled;
        private ConfigEntry<bool> _charCreateGuideEnabled;
        private ConfigEntry<bool> _levelUpSummaryEnabled;
        private ConfigEntry<int> _salvageMaxTier;
        private ConfigEntry<int> _salvageTypeFilter;

        // ==================== Reflection Caches ====================
        private static readonly BindingFlags BF = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly FieldInfo FiEnemyMaxHp = typeof(EnemyScript).GetField("maxhp", BF);
        private static readonly FieldInfo FiEnemyHeight = typeof(EnemyScript).GetField("height", BF);
        private static readonly FieldInfo FiChunkSidesOpen = typeof(Chunk).GetField("sidesOpen", BF);
        private static readonly FieldInfo FiPortalShip = typeof(PortalScript).GetField("shipPortal", BF);
        private static readonly FieldInfo FiChestOpened = typeof(ChestScript).GetField("opened", BF);
        private static readonly FieldInfo FiChestGold = typeof(ChestScript).GetField("isGold", BF);
        private static readonly FieldInfo FiObjDying = typeof(ObjectScript).GetField("dying", BF);
        private static readonly FieldInfo FiObjHp = typeof(ObjectScript).GetField("hp", BF);
        private static readonly FieldInfo FiItemPickedUp = typeof(ItemScript).GetField("pickedUp", BF);
        private static readonly FieldInfo FiItemDead = typeof(ItemScript).GetField("dead", BF);
        private static readonly FieldInfo FiGroundIsBG = typeof(GroundScript).GetField("isBG", BF);
        private static readonly FieldInfo FiObjectiveCompleted = typeof(ObjectiveScript).GetField("completed", BF);

        private static readonly FieldInfo FiGsInventory = typeof(GameScript).GetField("inventory", BF);
        private static readonly FieldInfo FiGsStorage = typeof(GameScript).GetField("storage", BF);
        private static readonly FieldInfo FiGsCurStoragePage = typeof(GameScript).GetField("curStoragePage", BF);
        private static readonly FieldInfo FiGsStorageLevel = typeof(GameScript).GetField("storageLevel", BF);
        private static readonly FieldInfo FiGsHoldingItem = typeof(GameScript).GetField("holdingItem", BF);

        private static readonly MethodInfo MiGsRefreshInventory = typeof(GameScript).GetMethod("RefreshInventory", BF);
        private static readonly MethodInfo MiGsRefreshStoragePage = typeof(GameScript).GetMethod("RefreshStoragePage", BF);
        private static readonly MethodInfo MiGsSaveStorage = typeof(GameScript).GetMethod("SaveStorage", BF);
        private static readonly MethodInfo MiGsGetEmblemID = typeof(GameScript).GetMethod("GetEmblemID", BF);
        private static readonly MethodInfo MiGsGetRecipeItem = typeof(GameScript).GetMethod("GetRecipeItem", BF);
        private static readonly MethodInfo MiGsGetItemName = typeof(GameScript).GetMethod("GetItemName", BF);
        private static readonly MethodInfo MiGsGetItemDesc = typeof(GameScript).GetMethod("GetItemDesc", BF);
        private static readonly MethodInfo MiGsGetItemWorth = typeof(GameScript).GetMethod("GetItemWorth", BF);
        private static readonly MethodInfo MiGsGetGearBaseStats = typeof(GameScript).GetMethod("GetGearBaseStats", BF);
        private static readonly MethodInfo MiGsExitTalking = typeof(GameScript).GetMethod("ExitTalking", BF);
        private static readonly MethodInfo MiGsStorage = typeof(GameScript).GetMethod("Storage", BF);
        private static readonly FieldInfo FiGsCurRecipePage = typeof(GameScript).GetField("curRecipePage", BF);
        private static readonly FieldInfo FiGsCurA = typeof(GameScript).GetField("curA", BF);

        private string _bossBannerText;
        private float _bossBannerTimer;
        private int _lastPlayerLevel = -1;
        private readonly int[] _lastBaseStats = new int[6];
        private readonly int[] _levelUpGains = new int[6];
        private int _levelUpNewLevel;
        private float _levelUpCardTimer;
        private bool _vanillaStatUpHidden;
        private Menuu _cachedMenuu;
        private float _menuuFindTimer;

        private static MethodInfo _miZhTranslate;
        private static bool _zhLookupTried;
        private int _hoveredTier = -1; // -1=none/non-gear, 0=Common, 1=Rare, 2=Epic, 3=Legendary
        private string _lastDecoratedItemText = "";

        private static Texture2D _emblemBtnTex;
        private static Texture2D _emblemBtnHoverTex;
        private bool _autoRepairedOnce;
        private GameScript _cachedGS;
        private float _gsFindTimer;

        private static readonly Dictionary<Type, FieldInfo> FiHpCache = new Dictionary<Type, FieldInfo>();
        private static readonly Dictionary<Type, FieldInfo> FiDyingCache = new Dictionary<Type, FieldInfo>();
        private static readonly Dictionary<Type, FieldInfo> FiDeadCache = new Dictionary<Type, FieldInfo>();

        // ==================== Shared Pixel-Art UI & Toast ====================
        private static Texture2D _whiteTex;
        private static Texture2D _pxPanelTex;
        private static Texture2D _pxPanelHeaderTex;
        private static Texture2D _pxPanelAlertTex;
        private static Texture2D _pxBtnNormalTex;
        private static Texture2D _pxBtnHoverTex;
        private static Texture2D _pxBtnActiveTex;
        private static Texture2D _pxBtnActiveHoverTex;
        private static Texture2D _pxSliderTrackTex;
        private static Texture2D _pxSliderThumbTex;
        private static Texture2D _pxIconSkull;
        private static Texture2D _pxIconChest;
        private static Texture2D _pxIconPortal;
        private static Texture2D _pxIconPlayer;
        private static Texture2D _pxIconGear;
        private static Texture2D _pxIconEnemy;
        private static Texture2D _pxIconFlying;
        private static Texture2D _pxIconPlant;
        private static Texture2D _pxIconOre;
        private static Texture2D _pxIconBug;

        private static GUIStyle _titleStyle;
        private static GUIStyle _legendStyle;
        private static GUIStyle _labelStyle;
        private static GUIStyle _headerStyle;
        private static GUIStyle _btnStyle;
        private static GUIStyle _btnActiveStyle;
        private static GUIStyle _sliderTrackStyle;
        private static GUIStyle _sliderThumbStyle;
        private static GUIStyle _toastStyle;
        private static GUIStyle _shadowStyle;

        private bool _menuOpen;
        private int _menuTab;
        private Rect _menuRect = new Rect(60f, 60f, 450f, 480f);
        private string _rebindingKey;
        private string _toastText;
        private float _toastTimer;

        // ==================== Enemy HP State ====================
        private readonly Dictionary<int, BarInstance> _bars = new Dictionary<int, BarInstance>();
        private readonly List<int> _barsToRemove = new List<int>();
        private float _hpScanTimer;
        private static Material _matBorder, _matBg, _matFillNormal, _matFillBoss, _matHighlight;
        private static Mesh _quadMesh;
        private static Font _hpFont;

        private class BarInstance
        {
            public MonoBehaviour Target;
            public Func<int> GetHp;
            public Func<bool> IsDead;
            public bool IsBoss;
            public int MaxHp;
            public float FallbackHalfHeight;
            public Collider Col;
            public GameObject Root;
            public Transform FillTransform;
            public Transform HighlightTransform;
            public TextMesh TxtMain;
            public TextMesh TxtShadow;
            public int LastShownHp = -1;
            public int LastShownMax = -1;
            public float LastAppliedScale = -1f;
        }

        // ==================== Minimap Pixel Terrain State ====================
        private const float ChunkW = 128f;
        private const float ChunkH = 64f;
        private const int TexW = 240;
        private const int TexH = 144;

        private struct BiomePalette
        {
            public Color BgVoid;
            public Color RoomFill;
            public Color RoomUnvisited;
            public Color TerrainBody;
            public Color TerrainTop;
            public Color WallEdge;
            public Color FrameAccent;
        }

        private class RoomInfo
        {
            public int InstanceId;
            public Vector2 Center;
            public float Width;
            public float Height;
            public bool OpenUp, OpenRight, OpenDown, OpenLeft;
            public bool Visited;
            public bool IsStart;
        }

        private class MarkerInfo
        {
            public Vector2 Pos;
            public MarkerType Type;
        }

        private enum MarkerType
        {
            PortalStart,
            PortalEnd,
            Chest,
            ChestGold,
            Plant,
            Tree,
            Ore,
            Bugspot,
            Loot,
            NPC,
            Objective,
            EnemyGround,
            EnemyFlying,
            Boss
        }

        private readonly List<RoomInfo> _rooms = new List<RoomInfo>();
        private readonly HashSet<int> _visitedRoomIds = new HashSet<int>();
        private readonly List<MarkerInfo> _markers = new List<MarkerInfo>();
        private readonly List<Rect> _terrainRects = new List<Rect>(); // world space xMin, yMin, width, height

        private Texture2D _terrainTex;
        private Color32[] _texBuffer;
        private bool _terrainDirty = true;
        private float _terrainRescanTimer;
        private int _terrainRescanPasses;
        private float _minX, _maxX, _minY, _maxY;
        private float _mapScanTimer;
        private float _markerTimer;
        private int _lastBiome = -999;
        private int _lastChunkCount = -1;
        private Vector2 _playerPos;
        private bool _hasPlayer;
        private int _currentRoomId = -1;

        // ==================== Lifecycle ====================
        private void Awake()
        {
            _keyMenu = Config.Bind("Hotkeys", "OpenSettingsMenu", KeyCode.F6, "打开/关闭 Mod 综合设置菜单");
            _keyToggleHP = Config.Bind("Hotkeys", "ToggleEnemyHP", KeyCode.F8, "开关怪物头顶血条");
            _keyToggleMap = Config.Bind("Hotkeys", "ToggleMinimap", KeyCode.M, "开关右上角迷宫小地图");
            _keyToggleFog = Config.Bind("Hotkeys", "ToggleMinimapFog", KeyCode.N, "切换小地图全图/迷雾模式");
            _keySort = Config.Bind("Hotkeys", "SortInventoryOrStorage", KeyCode.R, "一键整理背包或仓库(行李箱)");

            _hpEnabled = Config.Bind("EnemyHP", "Enabled", true, "是否启用怪物头顶血条");
            _hpOnlyDamaged = Config.Bind("EnemyHP", "OnlyWhenDamaged", false, "仅在怪物受伤后显示血条");
            _hpShowNumbers = Config.Bind("EnemyHP", "ShowNumericText", true, "显示具体血量数字 (当前/最大)");
            _hpScale = Config.Bind("EnemyHP", "BarScale", 1.0f, "血条缩放比例");
            _hpYOffset = Config.Bind("EnemyHP", "YOffset", 0.55f, "血条距离怪物头顶的垂直偏移");

            _mapEnabled = Config.Bind("Minimap", "Enabled", true, "是否显示右上角迷宫小地图");
            _mapFogOfWar = Config.Bind("Minimap", "FogOfWar", false, "战争迷雾 (false=全图布局, true=仅已探索)");
            _mapShowEnemies = Config.Bind("Minimap", "ShowEnemies", true, "显示地面敌人(红)/飞行怪(蓝)/Boss(紫)");
            _mapShowResources = Config.Bind("Minimap", "ShowResources", true, "显示植物(绿)/矿石(青)/虫穴(黄)");
            _mapShowChestsLoot = Config.Bind("Minimap", "ShowChestsAndLoot", true, "显示宝箱/遗物/任务目标/掉落物/NPC");
            _mapDynamicFX = Config.Bind("Minimap", "DynamicRadarFX", true, "启用动态脉冲光环与雷达扫描特效");
            _mapWidth = Config.Bind("Minimap", "Width", 300f, "小地图宽度");
            _mapHeight = Config.Bind("Minimap", "Height", 184f, "小地图高度");
            _mapMarginR = Config.Bind("Minimap", "MarginRight", 16f, "右侧边距");
            _mapMarginT = Config.Bind("Minimap", "MarginTop", 16f, "顶部边距");

            _sortEnabled = Config.Bind("Sorter", "Enabled", true, "是否启用背包/仓库一键整理");
            _sortProtectHotbar = Config.Bind("Sorter", "ProtectHotbar", true, "整理背包时保护1-6号快捷栏不被打乱");
            _sortAllStoragePages = Config.Bind("Sorter", "SortAllStoragePages", false, "整理仓库时跨页整理全部已解锁页");
            _sortMode = Config.Bind("Sorter", "SortMode", 0, "排序模式: 0=分类(装备优先), 1=分类(材料优先), 2=按ID, 3=按数量降序");
            _emblemAutoBtnEnabled = Config.Bind("EmblemForge", "ShowAutoForgeButton", true, "在徽章熔炉右侧显示一键全兑换像素按钮");
            _emblemIncludeHotbar = Config.Bind("EmblemForge", "IncludeHotbarSlots", true, "一键熔铸徽章时包含 1-6 号快捷栏中的可兑换战利品");
            _tierBadgeEnabled = Config.Bind("Tooltips", "GearTierBadges", true, "为不同品级装备添加中文抬头(普通/精良/史诗/传说)与品级发光条");
            _recipeTooltipEnabled = Config.Bind("Tooltips", "RecipeHoverTooltip", true, "在合成列表中鼠标指向物品时显示中文属性预览提示框");
            _bossPopupBlockEnabled = Config.Bind("QoL", "NonBlockingBossAlert", true, "野外刷出Boss时屏蔽阻塞战斗的巨型弹窗，改为顶部不挡操作的警告横幅");
            _quickStorageBarEnabled = Config.Bind("QoL", "QuickStorageAndStack", true, "合成/熔炉界面快捷联动仓库，仓库界面提供「一键存同类入库」按钮");
            _charCreateGuideEnabled = Config.Bind("QoL", "CharCreationStatGuide", true, "创建角色界面显示六维属性与武器倾向中文指南");
            _levelUpSummaryEnabled = Config.Bind("QoL", "CompactLevelUpSummary", true, "合并升级属性提示为紧凑像素卡片（隐藏右侧散落的 6 个原生弹窗）");
            _salvageMaxTier = Config.Bind("Salvage", "MaxTier", 0, "一键分解最高品级: 0=仅普通白装, 1=普通+精良, 2=普通+精良+史诗(永不分解传说)");
            _salvageTypeFilter = Config.Bind("Salvage", "TypeFilter", 0, "一键分解类型: 0=全部装备(不含无人机), 1=仅武器, 2=仅防具(头/甲/盾), 3=仅戒指, 4=仅无人机, 5=装备+无人机");

            _whiteTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            _whiteTex.SetPixel(0, 0, Color.white);
            _whiteTex.Apply();
            UnityEngine.Object.DontDestroyOnLoad(_whiteTex);

            BuildPixelUITheme();
            BuildEmblemButtonTextures();

            _terrainTex = new Texture2D(TexW, TexH, TextureFormat.RGBA32, false);
            _terrainTex.filterMode = FilterMode.Point;
            _terrainTex.wrapMode = TextureWrapMode.Clamp;
            UnityEngine.Object.DontDestroyOnLoad(_terrainTex);
            _texBuffer = new Color32[TexW * TexH];

            InitHPResources();
            Logger.LogInfo("Roguelands Plus QoL Suite v1.5.3 (Pixel UI) loaded! Menu=[" + _keyMenu.Value + "], Sort=[" + _keySort.Value + "], Map=[" + _keyToggleMap.Value + "]");
        }

        private void Update()
        {
            if (_toastTimer > 0f) _toastTimer -= Time.deltaTime;
            if (_bossBannerTimer > 0f) _bossBannerTimer -= Time.deltaTime;
            if (_levelUpCardTimer > 0f) _levelUpCardTimer -= Time.deltaTime;

            _gsFindTimer -= Time.deltaTime;
            if (_gsFindTimer <= 0f || _cachedGS == null)
            {
                _gsFindTimer = 1.0f;
                if (_cachedGS == null)
                {
                    _cachedGS = FindObjectOfType<GameScript>();
                    _autoRepairedOnce = false;
                }
                else if (!_autoRepairedOnce)
                {
                    _autoRepairedOnce = true;
                    RepairInvalidEmblems(_cachedGS, true);
                }
            }

            if (_charCreateGuideEnabled.Value)
            {
                _menuuFindTimer -= Time.deltaTime;
                if (_menuuFindTimer <= 0f)
                {
                    _menuuFindTimer = 0.8f;
                    if (_cachedMenuu == null) _cachedMenuu = FindObjectOfType<Menuu>();
                }
            }

            if (_bossPopupBlockEnabled.Value && _cachedGS != null)
            {
                CheckAndConvertBossPopup();
            }

            UpdateLevelUpSummary();

            if (_rebindingKey != null)
            {
                HandleKeyRebind();
                return;
            }

            if (Input.GetKeyDown(_keyMenu.Value)) _menuOpen = !_menuOpen;
            if (Input.GetKeyDown(_keyToggleHP.Value))
            {
                _hpEnabled.Value = !_hpEnabled.Value;
                if (!_hpEnabled.Value) HideAllBars();
                ShowToast("怪物血条: " + (_hpEnabled.Value ? "已开启" : "已关闭"));
            }
            if (Input.GetKeyDown(_keyToggleMap.Value))
            {
                _mapEnabled.Value = !_mapEnabled.Value;
                ShowToast("迷宫雷达: " + (_mapEnabled.Value ? "已开启" : "已关闭"));
            }
            if (Input.GetKeyDown(_keyToggleFog.Value))
            {
                _mapFogOfWar.Value = !_mapFogOfWar.Value;
                _terrainDirty = true;
                ShowToast("小地图模式: " + (_mapFogOfWar.Value ? "战争迷雾" : "全图地形"));
            }
            if (_sortEnabled.Value && Input.GetKeyDown(_keySort.Value))
            {
                TriggerSmartSort();
            }

            if (_hpEnabled.Value)
            {
                _hpScanTimer -= Time.deltaTime;
                if (_hpScanTimer <= 0f) { _hpScanTimer = 0.25f; ScanEnemies(); }
            }

            if (_mapEnabled.Value)
            {
                GameObject playerObj = MenuScript.player;
                if (playerObj != null)
                {
                    Vector3 p = playerObj.transform.position;
                    _playerPos = new Vector2(p.x, p.y);
                    _hasPlayer = true;
                    UpdateVisitedRoom();
                }
                else
                {
                    _hasPlayer = false;
                }

                _mapScanTimer -= Time.deltaTime;
                if (_mapScanTimer <= 0f) { _mapScanTimer = 0.8f; RefreshMapLayout(); }

                if (_terrainRescanPasses > 0)
                {
                    _terrainRescanTimer -= Time.deltaTime;
                    if (_terrainRescanTimer <= 0f)
                    {
                        _terrainRescanPasses--;
                        _terrainRescanTimer = 1.2f;
                        CollectRealDungeonTerrain();
                        _terrainDirty = true;
                    }
                }

                _markerTimer -= Time.deltaTime;
                if (_markerTimer <= 0f) { _markerTimer = 0.25f; RefreshMapMarkers(); }

                if (_terrainDirty && _rooms.Count > 0)
                {
                    RasterizeTerrainTexture();
                    _terrainDirty = false;
                }
            }
        }

        private void LateUpdate()
        {
            if (_hpEnabled.Value) UpdateAllBars();
            if (_tierBadgeEnabled.Value) UpdateHoveredGearTierBadge();
        }

        private void ShowToast(string msg) { _toastText = msg; _toastTimer = 2.4f; }

        private static int ReadInt(object obj, Type t, Dictionary<Type, FieldInfo> cache, string name)
        {
            FieldInfo fi;
            if (!cache.TryGetValue(t, out fi)) { fi = t.GetField(name, BF); cache[t] = fi; }
            return fi != null ? (int)fi.GetValue(obj) : 0;
        }

        private static bool ReadBool(object obj, Type t, Dictionary<Type, FieldInfo> cache, string name)
        {
            FieldInfo fi;
            if (!cache.TryGetValue(t, out fi)) { fi = t.GetField(name, BF); cache[t] = fi; }
            return fi != null && (bool)fi.GetValue(obj);
        }

        // =========================================================================
        // MODULE 1: INVENTORY & STORAGE SORTER
        // =========================================================================
        private void TriggerSmartSort()
        {
            GameScript gs = FindObjectOfType<GameScript>();
            if (gs == null) return;

            Item holding = FiGsHoldingItem != null ? (Item)FiGsHoldingItem.GetValue(gs) : null;
            if (holding != null && holding.id > 0 && holding.q > 0)
            {
                ShowToast("请先放下鼠标上拿取的物品再整理");
                return;
            }

            bool storageOpen = gs.menuStorage != null && gs.menuStorage.activeInHierarchy;
            if (storageOpen) SortStorage(gs);
            else SortInventory(gs);
        }

        private void SortInventory(GameScript gs)
        {
            if (gs == null || FiGsInventory == null) return;
            Item[] inv = (Item[])FiGsInventory.GetValue(gs);
            if (inv == null || inv.Length < 36) return;

            int startSlot = _sortProtectHotbar.Value ? 6 : 0;
            int merged;
            SortItemRange(inv, startSlot, 36, out merged);

            if (MiGsRefreshInventory != null)
            {
                IEnumerator co = MiGsRefreshInventory.Invoke(gs, null) as IEnumerator;
                if (co != null) gs.StartCoroutine(co);
            }
            PlayClickSound(gs);
            ShowToast(merged > 0 ? string.Format("已整理背包 (合并了 {0} 组同类堆叠)", merged) : "已整理背包");
        }

        private void SortStorage(GameScript gs)
        {
            if (gs == null || FiGsStorage == null) return;
            Item[] storage = (Item[])FiGsStorage.GetValue(gs);
            if (storage == null || storage.Length < 30) return;

            int curPage = FiGsCurStoragePage != null ? (int)FiGsCurStoragePage.GetValue(gs) : 0;
            int storageLv = FiGsStorageLevel != null ? (int)FiGsStorageLevel.GetValue(gs) : 1;
            int maxPages = Mathf.Clamp(Mathf.Max(storageLv, curPage + 1), 1, storage.Length / 30);

            int startSlot = _sortAllStoragePages.Value ? 0 : curPage * 30;
            int endSlot = _sortAllStoragePages.Value ? maxPages * 30 : Mathf.Min(startSlot + 30, storage.Length);
            string label = _sortAllStoragePages.Value ? string.Format("全部 {0} 页仓库", maxPages) : string.Format("仓库第 {0} 页", curPage + 1);

            int merged;
            SortItemRange(storage, startSlot, endSlot, out merged);

            if (MiGsRefreshStoragePage != null)
            {
                IEnumerator co = MiGsRefreshStoragePage.Invoke(gs, new object[] { curPage }) as IEnumerator;
                if (co != null) gs.StartCoroutine(co);
            }
            if (MiGsSaveStorage != null) { try { MiGsSaveStorage.Invoke(gs, null); } catch { } }
            PlayClickSound(gs);
            ShowToast(merged > 0 ? string.Format("已整理{0} (合并了 {1} 组堆叠)", label, merged) : "已整理" + label);
        }

        private static bool IsStackable(Item it)
        {
            if (it == null || it.id <= 0) return false;
            if (it.id >= 300 && it.id < 2000) return false;
            if (it.tier > 0 || it.exp > 0 || it.corrupted > 0) return false;
            return true;
        }

        private int GetCategoryOrder(Item it)
        {
            int id = it.id;
            int cat = (id >= 500 && id < 1000) ? 0
                    : (id >= 1000 && id < 2000) ? 1
                    : (id >= 300 && id < 500) ? 2
                    : (id >= 2000) ? 3 : 4;
            if (_sortMode.Value == 1)
            {
                if (cat == 4) return 0;
                if (cat == 3) return 1;
                return cat + 2;
            }
            return cat;
        }

        private void SortItemRange(Item[] arr, int start, int end, out int mergedCount)
        {
            mergedCount = 0;
            const int MaxStack = 9999;
            var list = new List<Item>();
            for (int i = start; i < end; i++)
            {
                Item it = arr[i];
                if (it == null || it.id <= 0 || it.q <= 0) continue;
                if (IsStackable(it))
                {
                    int rem = it.q;
                    for (int j = 0; j < list.Count && rem > 0; j++)
                    {
                        Item ex = list[j];
                        if (IsStackable(ex) && ex.id == it.id && ex.q < MaxStack)
                        {
                            int add = Mathf.Min(MaxStack - ex.q, rem);
                            ex.q += add; rem -= add; mergedCount++;
                        }
                    }
                    if (rem > 0) { it.q = rem; list.Add(it); }
                }
                else list.Add(it);
            }

            int mode = _sortMode.Value;
            list.Sort((a, b) =>
            {
                if (mode == 2)
                {
                    int c = a.id.CompareTo(b.id);
                    if (c != 0) return c;
                    c = b.tier.CompareTo(a.tier);
                    return c != 0 ? c : b.q.CompareTo(a.q);
                }
                if (mode == 3)
                {
                    int c = b.q.CompareTo(a.q);
                    return c != 0 ? c : a.id.CompareTo(b.id);
                }
                int ca = GetCategoryOrder(a), cb = GetCategoryOrder(b);
                if (ca != cb) return ca.CompareTo(cb);
                int ct = b.tier.CompareTo(a.tier);
                if (ct != 0) return ct;
                int ci = a.id.CompareTo(b.id);
                if (ci != 0) return ci;
                int ce = b.exp.CompareTo(a.exp);
                return ce != 0 ? ce : b.q.CompareTo(a.q);
            });

            int idx = 0;
            for (int i = start; i < end; i++)
                arr[i] = idx < list.Count ? list[idx++] : new Item(0, 0, 0, 0, 0, new int[3], new int[3]);
        }

        private static void PlayClickSound(GameScript gs)
        {
            try
            {
                AudioSource src = gs.GetComponent<AudioSource>();
                AudioClip clip = Resources.Load("Au/CLICK1") as AudioClip;
                if (src != null && clip != null) src.PlayOneShot(clip, 0.5f);
            }
            catch { }
        }

        // =========================================================================
        // MODULE 1B: EMBLEM FORGE ONE-CLICK AUTO-CONVERT + FLOATING PIXEL LOGO
        // =========================================================================
        private static void BuildEmblemButtonTextures()
        {
            // 18x18 crisp pixel-art Emblem Auto-Forge icon (normal & hover glow)
            // Legend: . = transparent, K = dark outline, D = dark slate bg, B = steel bevel,
            //         C = deep cyan, L = bright cyan, W = white core, G = gold spark
            string[] art = new string[]
            {
                "..KKKKKKKKKKKKKK..",
                ".KBBBBBBBBBBBBBBK.",
                "KBDDDDDDDDDDDDDDBK",
                "KBDDGDDCCCCDDGDDBK",
                "KBDDDDCCLLCCDDDDBK",
                "KBDDDCCLLLLCCDDDBK",
                "KBDDCCLLWWLLCCDDBK",
                "KBDCCLLWWWWLLCCDBK",
                "KBDCCLLWWWWLLCCDBK",
                "KBDCCLLWWWWLLCCDBK",
                "KBDDCCLLWWLLCCDDBK",
                "KBDDDCCLLLLCCDDDBK",
                "KBDDDDCCLLCCDDDDBK",
                "KBDDGGDCCCCDGGDDBK",
                "KBDDDGGDDDDGGDDDBK",
                "KBDDDDDDDDDDDDDDBK",
                ".KBBBBBBBBBBBBBBK.",
                "..KKKKKKKKKKKKKK.."
            };

            _emblemBtnTex = RenderPixelArt(art, false);
            _emblemBtnHoverTex = RenderPixelArt(art, true);
        }

        private static Texture2D RenderPixelArt(string[] rows, bool hover)
        {
            int h = rows.Length;
            int w = rows[0].Length;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color cTrans = new Color(0f, 0f, 0f, 0f);
            Color cOutline = new Color(0.04f, 0.05f, 0.08f, 1f);
            Color cBg = hover ? new Color(0.14f, 0.20f, 0.28f, 0.98f) : new Color(0.09f, 0.12f, 0.17f, 0.96f);
            Color cBevel = hover ? new Color(0.42f, 0.92f, 1.0f, 1f) : new Color(0.32f, 0.44f, 0.56f, 1f);
            Color cCyan = hover ? new Color(0.12f, 0.72f, 0.98f, 1f) : new Color(0.08f, 0.56f, 0.84f, 1f);
            Color cLight = hover ? new Color(0.48f, 0.98f, 1.0f, 1f) : new Color(0.26f, 0.88f, 0.98f, 1f);
            Color cWhite = new Color(0.94f, 1.0f, 1.0f, 1f);
            Color cGold = hover ? new Color(1.0f, 0.94f, 0.35f, 1f) : new Color(0.96f, 0.78f, 0.22f, 1f);

            for (int y = 0; y < h; y++)
            {
                string row = rows[h - 1 - y];
                for (int x = 0; x < w; x++)
                {
                    char ch = row[x];
                    Color col = cTrans;
                    if (ch == 'K') col = cOutline;
                    else if (ch == 'D') col = cBg;
                    else if (ch == 'B') col = cBevel;
                    else if (ch == 'C') col = cCyan;
                    else if (ch == 'L') col = cLight;
                    else if (ch == 'W') col = cWhite;
                    else if (ch == 'G') col = cGold;
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply(false);
            UnityEngine.Object.DontDestroyOnLoad(tex);
            return tex;
        }

        private Camera FindCameraForUI(GameObject obj)
        {
            // 1. In Roguelands, HUD menus are children of their own UI Camera!
            Camera parentCam = obj.GetComponentInParent<Camera>();
            if (parentCam != null && parentCam.enabled) return parentCam;

            // 2. Otherwise pick the highest-depth camera that sees this layer & projects obj on-screen
            int mask = 1 << obj.layer;
            Camera best = null;
            float bestDepth = float.MinValue;
            Camera[] cams = Camera.allCameras;
            for (int i = 0; i < cams.Length; i++)
            {
                Camera c = cams[i];
                if (c == null || !c.enabled || (c.cullingMask & mask) == 0) continue;
                Vector3 sp = c.WorldToScreenPoint(obj.transform.position);
                if (sp.z > 0f && sp.x >= 0f && sp.x <= Screen.width && sp.y >= 0f && sp.y <= Screen.height)
                {
                    if (c.depth > bestDepth) { bestDepth = c.depth; best = c; }
                }
            }
            return best ?? Camera.main;
        }

        private void DrawEmblemAutoForgeButton()
        {
            if (_cachedGS == null || _cachedGS.menuEmblemForge == null || !_cachedGS.menuEmblemForge.activeInHierarchy)
                return;
            if (_emblemBtnTex == null) return;

            GameObject forgeObj = _cachedGS.menuEmblemForge;
            Camera cam = FindCameraForUI(forgeObj);
            if (cam == null) return;

            // Compute screen-space bounding box of the Emblem Forge window
            Renderer[] rends = forgeObj.GetComponentsInChildren<Renderer>(false);
            if (rends == null || rends.Length == 0) return;

            float maxScreenX = float.MinValue;
            float minScreenY = float.MaxValue; // GUI Y (0 = top)
            bool found = false;

            for (int i = 0; i < rends.Length; i++)
            {
                Renderer r = rends[i];
                if (r == null || !r.enabled || r.GetComponent<TextMesh>() != null) continue;
                Bounds b = r.bounds;
                Vector3 topRight = cam.WorldToScreenPoint(new Vector3(b.max.x, b.max.y, b.center.z));
                Vector3 botRight = cam.WorldToScreenPoint(new Vector3(b.max.x, b.min.y, b.center.z));
                if (topRight.z > 0f && topRight.x >= 0f && topRight.x <= Screen.width)
                {
                    float guiTopY = Screen.height - Mathf.Max(topRight.y, botRight.y);
                    float guiRightX = Mathf.Max(topRight.x, botRight.x);
                    if (guiRightX > maxScreenX) maxScreenX = guiRightX;
                    if (guiTopY < minScreenY) minScreenY = guiTopY;
                    found = true;
                }
            }
            if (!found) return;

            // Floating pixel-art logo button right beside the top-right edge of Emblem Forge
            float btnSize = Mathf.Clamp(Screen.height * 0.052f, 44f, 64f);
            float bob = Mathf.Sin(Time.unscaledTime * 3.8f) * 2.5f;
            float bx = Mathf.Min(maxScreenX + 10f, Screen.width - btnSize - 10f);
            float by = Mathf.Clamp(minScreenY + 6f + bob, 10f, Screen.height - btnSize - 30f);
            Rect btnRect = new Rect(bx, by, btnSize, btnSize);

            bool hover = btnRect.Contains(Event.current.mousePosition);

            // Subtle cyan outer glow on hover
            if (hover)
            {
                DrawRect(new Rect(bx - 3, by - 3, btnSize + 6, btnSize + 6), new Color(0.28f, 0.90f, 1.0f, 0.35f));
            }

            GUI.DrawTexture(btnRect, hover ? _emblemBtnHoverTex : _emblemBtnTex, ScaleMode.StretchToFill, true);

            // Compact pixel label right underneath the logo
            GUI.Label(new Rect(bx - 16f, by + btnSize + 1f, btnSize + 32f, 18f), "一键熔铸", _legendStyle);

            // Hover tooltip
            if (hover)
            {
                Rect tipRect = new Rect(bx - 42f, by - 26f, btnSize + 84f, 22f);
                DrawRect(tipRect, new Color(0.04f, 0.07f, 0.12f, 0.94f));
                DrawRect(new Rect(tipRect.x, tipRect.y + tipRect.height - 1.5f, tipRect.width, 1.5f), new Color(0.35f, 0.90f, 1.0f, 0.9f));
                GUI.Label(tipRect, "一键兑换全部徽章", _legendStyle);
            }

            // Invisible button overlay for click handling
            if (GUI.Button(btnRect, GUIContent.none, GUIStyle.none))
            {
                AutoForgeAllEmblems(_cachedGS);
            }
        }

        private void AutoForgeAllEmblems(GameScript gs)
        {
            if (gs == null || FiGsInventory == null || MiGsGetEmblemID == null) return;
            Item[] inv = (Item[])FiGsInventory.GetValue(gs);
            if (inv == null || inv.Length < 36) return;

            Item holding = FiGsHoldingItem != null ? (Item)FiGsHoldingItem.GetValue(gs) : null;
            if (holding != null && holding.id > 0 && holding.q > 0)
            {
                ShowToast("请先放下鼠标上的物品再一键熔铸");
                return;
            }

            int startSlot = _emblemIncludeHotbar.Value ? 0 : 6;
            int totalLootUsed = 0;
            int totalEmblemsMade = 0;
            int stacksConverted = 0;
            bool bagFullSkipped = false;

            for (int i = startSlot; i < 36; i++)
            {
                Item it = inv[i];
                // Exact native GameScript rule: ONLY loot items with 1 <= id < 37 can forge into Emblems (id + 100)!
                if (it == null || it.id <= 0 || it.id >= 37 || it.q < 10) continue;

                int emblemId = (int)MiGsGetEmblemID.Invoke(gs, new object[] { it.id });
                if (emblemId <= 100 || Resources.Load("i/i" + emblemId) == null) continue;

                int makeCount = it.q / 10;
                if (makeCount <= 0) continue;

                // Try placing the forged emblems into backpack (stack on existing emblem first, then empty slot, or reuse this slot if fully consumed)
                bool clearsSelf = (it.q % 10 == 0);
                int placed = TryAddEmblemToInventory(inv, emblemId, makeCount, clearsSelf ? i : -1);
                if (placed > 0)
                {
                    it.q -= placed * 10;
                    if (it.q <= 0 && inv[i] == it)
                    {
                        inv[i] = new Item(0, 0, 0, 0, 0, new int[3], new int[3]);
                    }
                    totalLootUsed += placed * 10;
                    totalEmblemsMade += placed;
                    stacksConverted++;
                    if (placed < makeCount) bagFullSkipped = true;
                }
                else
                {
                    bagFullSkipped = true;
                }
            }

            if (totalEmblemsMade > 0)
            {
                if (MiGsRefreshInventory != null)
                {
                    IEnumerator co = MiGsRefreshInventory.Invoke(gs, null) as IEnumerator;
                    if (co != null) gs.StartCoroutine(co);
                }
                try
                {
                    AudioSource src = gs.GetComponent<AudioSource>();
                    AudioClip clip = Resources.Load("Au/emblem") as AudioClip;
                    if (src != null && clip != null) src.PlayOneShot(clip, 0.7f);
                }
                catch { }

                string suffix = bagFullSkipped ? " (背包已满，部分跳过)" : "";
                ShowToast(string.Format("一键熔铸完成：{0} 战利品 → {1} 徽章{2}", totalLootUsed, totalEmblemsMade, suffix));
            }
            else
            {
                ShowToast(bagFullSkipped ? "背包已满，无法容纳新徽章" : "背包中没有可兑换的战利品（需 ≥10 个）");
            }
        }

        private void RepairInvalidEmblems(GameScript gs, bool silentIfNone)
        {
            if (gs == null || FiGsInventory == null) return;
            Item[] inv = (Item[])FiGsInventory.GetValue(gs);
            Item[] stor = FiGsStorage != null ? (Item[])FiGsStorage.GetValue(gs) : null;

            int restored = 0;
            int cleared = 0;

            if (inv != null)
            {
                for (int i = 0; i < Mathf.Min(36, inv.Length); i++)
                {
                    Item it = inv[i];
                    if (it == null || it.id <= 0 || it.q <= 0) continue;
                    if (Resources.Load("i/i" + it.id) == null)
                    {
                        int origId = it.id - 100;
                        if (origId > 0 && Resources.Load("i/i" + origId) != null)
                        {
                            it.id = origId;
                            it.q = Mathf.Min(9999, it.q * 10);
                            restored++;
                        }
                        else
                        {
                            inv[i] = new Item(0, 0, 0, 0, 0, new int[3], new int[3]);
                            cleared++;
                        }
                    }
                }
            }

            if (stor != null)
            {
                for (int i = 0; i < stor.Length; i++)
                {
                    Item it = stor[i];
                    if (it == null || it.id <= 0 || it.q <= 0) continue;
                    if (Resources.Load("i/i" + it.id) == null)
                    {
                        int origId = it.id - 100;
                        if (origId > 0 && Resources.Load("i/i" + origId) != null)
                        {
                            it.id = origId;
                            it.q = Mathf.Min(9999, it.q * 10);
                            restored++;
                        }
                        else
                        {
                            stor[i] = new Item(0, 0, 0, 0, 0, new int[3], new int[3]);
                            cleared++;
                        }
                    }
                }
            }

            if (restored > 0 || cleared > 0)
            {
                if (MiGsRefreshInventory != null)
                {
                    IEnumerator co = MiGsRefreshInventory.Invoke(gs, null) as IEnumerator;
                    if (co != null) gs.StartCoroutine(co);
                }
                if (MiGsSaveStorage != null) { try { MiGsSaveStorage.Invoke(gs, null); } catch { } }
                ShowToast(string.Format("已自动修复 {0} 格雷霆大紫块（还原 {1} 格 / 清理 {2} 格）！", restored + cleared, restored, cleared));
            }
            else if (!silentIfNone)
            {
                ShowToast("背包与仓库中均未检测到粉色/紫色异常贴图物品");
            }
        }

        private static int TryAddEmblemToInventory(Item[] inv, int emblemId, int amount, int selfSlotIfCleared)
        {
            const int MaxStack = 9999;
            int rem = amount;

            // 1. Stack onto existing emblem stacks in slots 0..35
            for (int i = 0; i < 36 && rem > 0; i++)
            {
                Item ex = inv[i];
                if (ex != null && ex.id == emblemId && ex.q > 0 && ex.q < MaxStack)
                {
                    int add = Mathf.Min(MaxStack - ex.q, rem);
                    ex.q += add;
                    rem -= add;
                }
            }

            // 2. Place into empty slots in backpack (prefer 6..35 first, then 0..5)
            for (int pass = 0; pass < 2 && rem > 0; pass++)
            {
                int a = (pass == 0) ? 6 : 0;
                int b = (pass == 0) ? 36 : 6;
                for (int i = a; i < b && rem > 0; i++)
                {
                    if (inv[i] == null || inv[i].id <= 0 || inv[i].q <= 0)
                    {
                        int add = Mathf.Min(MaxStack, rem);
                        inv[i] = new Item(emblemId, add, 0, 0, 0, new int[3], new int[3]);
                        rem -= add;
                    }
                }
            }

            // 3. If source slot itself will become completely empty, reuse it!
            if (rem > 0 && selfSlotIfCleared >= 0 && selfSlotIfCleared < 36)
            {
                int add = Mathf.Min(MaxStack, rem);
                inv[selfSlotIfCleared] = new Item(emblemId, add, 0, 0, 0, new int[3], new int[3]);
                rem -= add;
            }

            return amount - rem;
        }

        // =========================================================================
        // MODULE 2: ENEMY HEALTH BARS
        // =========================================================================
        private static void InitHPResources()
        {
            if (_quadMesh == null)
            {
                _quadMesh = new Mesh();
                _quadMesh.vertices = new Vector3[] {
                    new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                    new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f)
                };
                _quadMesh.uv = new Vector2[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
                _quadMesh.triangles = new int[] { 0, 2, 1, 2, 3, 1 };
                _quadMesh.RecalculateNormals();
            }

            Shader sh = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color") ?? Shader.Find("GUI/Text Shader");
            _matBorder = MakeMat(sh, new Color(0.06f, 0.06f, 0.08f, 0.96f));
            _matBg = MakeMat(sh, new Color(0.16f, 0.09f, 0.11f, 0.92f));
            _matFillNormal = MakeMat(sh, new Color(0.86f, 0.18f, 0.20f, 1.0f));
            _matFillBoss = MakeMat(sh, new Color(0.92f, 0.20f, 0.45f, 1.0f));
            _matHighlight = MakeMat(sh, new Color(1.0f, 0.55f, 0.55f, 0.45f));

            try
            {
                _hpFont = Font.CreateDynamicFontFromOSFont(new string[] { "Consolas", "Microsoft YaHei", "Arial" }, 32);
                if (_hpFont != null) UnityEngine.Object.DontDestroyOnLoad(_hpFont);
            }
            catch { }
        }

        private static Material MakeMat(Shader sh, Color c)
        {
            Material m = new Material(sh); m.color = c;
            UnityEngine.Object.DontDestroyOnLoad(m);
            return m;
        }

        private void HideAllBars()
        {
            foreach (KeyValuePair<int, BarInstance> kv in _bars)
                if (kv.Value.Root != null) kv.Value.Root.SetActive(false);
        }

        private void ScanEnemies()
        {
            EnemyScript[] enemies = FindObjectsOfType<EnemyScript>();
            for (int i = 0; i < enemies.Length; i++)
            {
                EnemyScript e = enemies[i];
                if (e == null || e.dead || e.dying || e.hp <= 0 || e.isEgg) continue;
                int id = e.GetInstanceID();
                if (!_bars.ContainsKey(id))
                {
                    EnemyScript cap = e;
                    int maxHpVal = FiEnemyMaxHp != null ? (int)FiEnemyMaxHp.GetValue(cap) : 0;
                    int maxHp = maxHpVal > 0 ? maxHpVal : cap.hp;
                    float hVal = FiEnemyHeight != null ? (float)FiEnemyHeight.GetValue(cap) : 0f;
                    _bars[id] = CreateBar(cap, () => cap.hp, () => cap.dead || cap.dying, cap.isBoss, maxHp, hVal > 0.1f ? hVal : 0.9f);
                }
            }
            RegisterWorm<Destroyer>(w => w.isMainHead, true, false);
            RegisterWorm<DestroyerTrue>(w => w.isMainHead, true, false);
            RegisterWorm<Millipede>(w => w.isMainHead, true, false);
            RegisterWorm<ScarabScript>(w => w.isMainHead, true, false);
            RegisterWorm<SliverScript>(w => w.isMainHead, false, false);
            RegisterWorm<WormScript>(w => w.isMainHead, false, false);
            RegisterWorm<Hivemind>(w => true, true, true);
        }

        private void RegisterWorm<T>(Func<T, bool> isMainPred, bool isBoss, bool hasDeadField) where T : MonoBehaviour
        {
            Type t = typeof(T);
            T[] arr = FindObjectsOfType<T>();
            for (int i = 0; i < arr.Length; i++)
            {
                T w = arr[i];
                if (w == null || !isMainPred(w)) continue;
                int curHp = ReadInt(w, t, FiHpCache, "hp");
                if (ReadBool(w, t, FiDyingCache, "dying") || (hasDeadField && ReadBool(w, t, FiDeadCache, "dead")) || curHp <= 0) continue;
                int id = w.GetInstanceID();
                if (!_bars.ContainsKey(id))
                {
                    T cap = w;
                    _bars[id] = CreateBar(cap, () => ReadInt(cap, t, FiHpCache, "hp"),
                        () => ReadBool(cap, t, FiDyingCache, "dying") || (hasDeadField && ReadBool(cap, t, FiDeadCache, "dead")),
                        isBoss, curHp, 1.2f);
                }
            }
        }

        private void UpdateAllBars()
        {
            float scale = Mathf.Clamp(_hpScale.Value, 0.5f, 2.5f);
            float yOff = _hpYOffset.Value;
            bool onlyDmg = _hpOnlyDamaged.Value;
            bool showTxt = _hpShowNumbers.Value;

            _barsToRemove.Clear();
            foreach (KeyValuePair<int, BarInstance> kv in _bars)
            {
                BarInstance bar = kv.Value;
                if (bar.Target == null || bar.Root == null || !bar.Target.gameObject.activeInHierarchy || bar.IsDead())
                {
                    if (bar.Root != null) Destroy(bar.Root);
                    _barsToRemove.Add(kv.Key);
                    continue;
                }
                int hp = bar.GetHp();
                if (hp <= 0) { bar.Root.SetActive(false); continue; }
                if (hp > bar.MaxHp) bar.MaxHp = hp;
                if (onlyDmg && hp >= bar.MaxHp) { if (bar.Root.activeSelf) bar.Root.SetActive(false); continue; }

                if (!bar.Root.activeSelf) bar.Root.SetActive(true);
                if (Mathf.Abs(bar.LastAppliedScale - scale) > 0.001f)
                {
                    bar.Root.transform.localScale = new Vector3(scale, scale, 1f);
                    bar.LastAppliedScale = scale;
                }

                Vector3 pos = bar.Target.transform.position;
                float topY = (bar.Col != null && bar.Col.enabled) ? bar.Col.bounds.max.y : (pos.y + bar.FallbackHalfHeight);
                bar.Root.transform.position = new Vector3(pos.x, topY + yOff, pos.z - 0.5f);
                bar.Root.transform.rotation = Quaternion.identity;

                float ratio = bar.MaxHp > 0 ? Mathf.Clamp01((float)hp / (float)bar.MaxHp) : 0f;
                float innerW = bar.IsBoss ? 2.4f : 1.45f;
                float innerH = bar.IsBoss ? 0.20f : 0.14f;
                float fillW = innerW * ratio;

                bar.FillTransform.localScale = new Vector3(fillW, innerH, 1f);
                bar.FillTransform.localPosition = new Vector3(-innerW * 0.5f + fillW * 0.5f, 0f, -0.02f);
                bar.HighlightTransform.localScale = new Vector3(fillW, innerH * 0.32f, 1f);
                bar.HighlightTransform.localPosition = new Vector3(-innerW * 0.5f + fillW * 0.5f, innerH * 0.34f, -0.03f);

                if (bar.TxtMain != null)
                {
                    if (bar.TxtMain.gameObject.activeSelf != showTxt)
                    {
                        bar.TxtMain.gameObject.SetActive(showTxt);
                        bar.TxtShadow.gameObject.SetActive(showTxt);
                    }
                    if (showTxt && (hp != bar.LastShownHp || bar.MaxHp != bar.LastShownMax))
                    {
                        string s = hp.ToString() + "/" + bar.MaxHp.ToString();
                        bar.TxtMain.text = s; bar.TxtShadow.text = s;
                        bar.LastShownHp = hp; bar.LastShownMax = bar.MaxHp;
                    }
                }
            }
            for (int i = 0; i < _barsToRemove.Count; i++) _bars.Remove(_barsToRemove[i]);
        }

        private BarInstance CreateBar(MonoBehaviour target, Func<int> getHp, Func<bool> isDead, bool isBoss, int maxHp, float fallbackHalfH)
        {
            GameObject root = new GameObject("RL_EnemyHPBar");
            float s = Mathf.Clamp(_hpScale.Value, 0.5f, 2.5f);
            root.transform.localScale = new Vector3(s, s, 1f);

            float innerW = isBoss ? 2.4f : 1.45f;
            float innerH = isBoss ? 0.20f : 0.14f;
            float border = 0.06f;

            MakeQuad("Border", root.transform, Vector3.zero, new Vector3(innerW + border * 2f, innerH + border * 2f, 1f), _matBorder);
            MakeQuad("Bg", root.transform, new Vector3(0f, 0f, -0.01f), new Vector3(innerW, innerH, 1f), _matBg);
            Transform fill = MakeQuad("Fill", root.transform, new Vector3(0f, 0f, -0.02f), new Vector3(innerW, innerH, 1f), isBoss ? _matFillBoss : _matFillNormal);
            Transform hi = MakeQuad("Highlight", root.transform, new Vector3(0f, innerH * 0.34f, -0.03f), new Vector3(innerW, innerH * 0.32f, 1f), _matHighlight);

            TextMesh txtMain = null, txtShadow = null;
            if (_hpFont != null)
            {
                txtMain = MakeText("HpText", root.transform, new Vector3(0f, innerH * 0.5f + 0.14f, -0.04f), Color.white, isBoss ? 0.095f : 0.082f);
                txtShadow = MakeText("HpTextShadow", root.transform, new Vector3(0.03f, innerH * 0.5f + 0.11f, -0.035f), new Color(0f, 0f, 0f, 0.95f), isBoss ? 0.095f : 0.082f);
            }
            return new BarInstance
            {
                Target = target, GetHp = getHp, IsDead = isDead, IsBoss = isBoss,
                MaxHp = Mathf.Max(1, maxHp), FallbackHalfHeight = fallbackHalfH,
                Col = target.GetComponent<Collider>(), Root = root,
                FillTransform = fill, HighlightTransform = hi,
                TxtMain = txtMain, TxtShadow = txtShadow, LastAppliedScale = s
            };
        }

        private static Transform MakeQuad(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go.transform;
        }

        private static TextMesh MakeText(string name, Transform parent, Vector3 localPos, Color color, float charSize)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            TextMesh tm = go.AddComponent<TextMesh>();
            tm.font = _hpFont; tm.fontSize = 0; tm.characterSize = charSize;
            tm.anchor = TextAnchor.LowerCenter; tm.alignment = TextAlignment.Center;
            tm.color = color; tm.fontStyle = FontStyle.Bold;
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null && _hpFont.material != null) mr.sharedMaterial = _hpFont.material;
            return tm;
        }

        // =========================================================================
        // MODULE 3: PIXEL-ART TERRAIN RADAR MINIMAP v2
        // =========================================================================
        private static BiomePalette GetBiomePalette(int biome)
        {
            switch (biome)
            {
                case 0: // Desolate Canyon (warm desert rock)
                    return new BiomePalette {
                        BgVoid = new Color(0.07f, 0.05f, 0.05f, 0.90f),
                        RoomFill = new Color(0.18f, 0.13f, 0.10f, 0.92f),
                        RoomUnvisited = new Color(0.11f, 0.08f, 0.07f, 0.85f),
                        TerrainBody = new Color(0.45f, 0.30f, 0.19f, 1f),
                        TerrainTop = new Color(0.76f, 0.56f, 0.32f, 1f),
                        WallEdge = new Color(0.78f, 0.58f, 0.38f, 0.95f),
                        FrameAccent = new Color(0.86f, 0.62f, 0.32f, 0.95f)
                    };
                case 1: // Deep Jungle (emerald moss)
                    return new BiomePalette {
                        BgVoid = new Color(0.04f, 0.07f, 0.05f, 0.90f),
                        RoomFill = new Color(0.10f, 0.19f, 0.12f, 0.92f),
                        RoomUnvisited = new Color(0.06f, 0.11f, 0.08f, 0.85f),
                        TerrainBody = new Color(0.28f, 0.22f, 0.14f, 1f),
                        TerrainTop = new Color(0.38f, 0.72f, 0.26f, 1f),
                        WallEdge = new Color(0.42f, 0.76f, 0.38f, 0.95f),
                        FrameAccent = new Color(0.45f, 0.82f, 0.36f, 0.95f)
                    };
                case 2: // Hollow Caverns (slate blue)
                    return new BiomePalette {
                        BgVoid = new Color(0.04f, 0.06f, 0.09f, 0.90f),
                        RoomFill = new Color(0.11f, 0.15f, 0.22f, 0.92f),
                        RoomUnvisited = new Color(0.07f, 0.09f, 0.14f, 0.85f),
                        TerrainBody = new Color(0.27f, 0.33f, 0.44f, 1f),
                        TerrainTop = new Color(0.52f, 0.66f, 0.84f, 1f),
                        WallEdge = new Color(0.54f, 0.70f, 0.90f, 0.95f),
                        FrameAccent = new Color(0.46f, 0.74f, 0.96f, 0.95f)
                    };
                case 3: // Shroomtown (indigo + glow cyan)
                    return new BiomePalette {
                        BgVoid = new Color(0.06f, 0.05f, 0.10f, 0.90f),
                        RoomFill = new Color(0.15f, 0.12f, 0.26f, 0.92f),
                        RoomUnvisited = new Color(0.09f, 0.07f, 0.16f, 0.85f),
                        TerrainBody = new Color(0.32f, 0.26f, 0.50f, 1f),
                        TerrainTop = new Color(0.38f, 0.85f, 0.86f, 1f),
                        WallEdge = new Color(0.55f, 0.78f, 0.95f, 0.95f),
                        FrameAccent = new Color(0.42f, 0.88f, 0.92f, 0.95f)
                    };
                case 4: // Ancient Ruins (stone + gold)
                    return new BiomePalette {
                        BgVoid = new Color(0.06f, 0.07f, 0.07f, 0.90f),
                        RoomFill = new Color(0.15f, 0.17f, 0.16f, 0.92f),
                        RoomUnvisited = new Color(0.09f, 0.11f, 0.10f, 0.85f),
                        TerrainBody = new Color(0.36f, 0.40f, 0.37f, 1f),
                        TerrainTop = new Color(0.76f, 0.70f, 0.44f, 1f),
                        WallEdge = new Color(0.80f, 0.74f, 0.48f, 0.95f),
                        FrameAccent = new Color(0.88f, 0.78f, 0.42f, 0.95f)
                    };
                case 5: // Plaguelands (toxic violet/green)
                    return new BiomePalette {
                        BgVoid = new Color(0.06f, 0.04f, 0.07f, 0.90f),
                        RoomFill = new Color(0.15f, 0.11f, 0.18f, 0.92f),
                        RoomUnvisited = new Color(0.09f, 0.07f, 0.11f, 0.85f),
                        TerrainBody = new Color(0.30f, 0.24f, 0.36f, 1f),
                        TerrainTop = new Color(0.62f, 0.84f, 0.28f, 1f),
                        WallEdge = new Color(0.64f, 0.86f, 0.34f, 0.95f),
                        FrameAccent = new Color(0.68f, 0.90f, 0.32f, 0.95f)
                    };
                case 6: // Byfrost (ice + snow)
                    return new BiomePalette {
                        BgVoid = new Color(0.04f, 0.07f, 0.10f, 0.90f),
                        RoomFill = new Color(0.10f, 0.18f, 0.25f, 0.92f),
                        RoomUnvisited = new Color(0.06f, 0.11f, 0.16f, 0.85f),
                        TerrainBody = new Color(0.30f, 0.48f, 0.64f, 1f),
                        TerrainTop = new Color(0.82f, 0.94f, 1.0f, 1f),
                        WallEdge = new Color(0.72f, 0.92f, 1.0f, 0.95f),
                        FrameAccent = new Color(0.58f, 0.90f, 1.0f, 0.95f)
                    };
                case 7: // Molten Crag (obsidian + lava orange)
                    return new BiomePalette {
                        BgVoid = new Color(0.08f, 0.03f, 0.03f, 0.90f),
                        RoomFill = new Color(0.20f, 0.09f, 0.07f, 0.92f),
                        RoomUnvisited = new Color(0.12f, 0.05f, 0.05f, 0.85f),
                        TerrainBody = new Color(0.34f, 0.16f, 0.14f, 1f),
                        TerrainTop = new Color(0.95f, 0.44f, 0.16f, 1f),
                        WallEdge = new Color(0.96f, 0.50f, 0.22f, 0.95f),
                        FrameAccent = new Color(1.0f, 0.46f, 0.18f, 0.95f)
                    };
                default: // Sci-fi default
                    return new BiomePalette {
                        BgVoid = new Color(0.04f, 0.06f, 0.09f, 0.90f),
                        RoomFill = new Color(0.11f, 0.16f, 0.23f, 0.92f),
                        RoomUnvisited = new Color(0.07f, 0.10f, 0.15f, 0.85f),
                        TerrainBody = new Color(0.28f, 0.36f, 0.48f, 1f),
                        TerrainTop = new Color(0.52f, 0.72f, 0.90f, 1f),
                        WallEdge = new Color(0.50f, 0.74f, 0.92f, 0.95f),
                        FrameAccent = new Color(0.38f, 0.78f, 0.96f, 0.95f)
                    };
            }
        }

        private void UpdateVisitedRoom()
        {
            int prevRoom = _currentRoomId;
            int prevCount = _visitedRoomIds.Count;
            _currentRoomId = -1;
            for (int i = 0; i < _rooms.Count; i++)
            {
                RoomInfo r = _rooms[i];
                if (Mathf.Abs(_playerPos.x - r.Center.x) <= r.Width * 0.55f &&
                    Mathf.Abs(_playerPos.y - r.Center.y) <= r.Height * 0.55f)
                {
                    r.Visited = true;
                    _visitedRoomIds.Add(r.InstanceId);
                    _currentRoomId = r.InstanceId;
                    break;
                }
            }
            if (_currentRoomId != prevRoom || _visitedRoomIds.Count != prevCount)
                _terrainDirty = true;
        }

        private void RefreshMapLayout()
        {
            if (!GameScript.inInstance)
            {
                if (_rooms.Count > 0)
                {
                    _rooms.Clear(); _visitedRoomIds.Clear(); _markers.Clear(); _terrainRects.Clear();
                    _lastChunkCount = 0;
                }
                return;
            }

            Chunk[] chunks = FindObjectsOfType<Chunk>();
            if (chunks.Length == 0) { _rooms.Clear(); return; }

            bool biomeChanged = SpawnerScript.curBiome != _lastBiome;
            if (biomeChanged)
            {
                _visitedRoomIds.Clear();
                _lastBiome = SpawnerScript.curBiome;
            }

            // Rebuild rooms & terrain geometry if chunk count or biome changed (or first scan)
            if (chunks.Length != _lastChunkCount || biomeChanged || _terrainRects.Count == 0)
            {
                _rooms.Clear();
                _minX = float.MaxValue; _maxX = float.MinValue;
                _minY = float.MaxValue; _maxY = float.MinValue;

                for (int i = 0; i < chunks.Length; i++)
                {
                    Chunk c = chunks[i];
                    if (c == null || !c.gameObject.activeInHierarchy) continue;
                    Vector3 pos = c.transform.position;
                    int id = c.GetInstanceID();
                    bool openU = false, openR = false, openD = false, openL = false;

                    int[] sidesOpen = FiChunkSidesOpen != null ? (int[])FiChunkSidesOpen.GetValue(c) : null;
                    if (sidesOpen != null && sidesOpen.Length >= 4)
                    {
                        openU = sidesOpen[0] == 1;
                        openR = sidesOpen[1] == 1;
                        openD = sidesOpen[2] == 1;
                        openL = sidesOpen[3] == 1;
                    }
                    if (pos.x < 301f && Mathf.Abs(pos.y) < 1f) openL = true;

                    RoomInfo r = new RoomInfo
                    {
                        InstanceId = id, Center = new Vector2(pos.x, pos.y),
                        Width = ChunkW, Height = ChunkH,
                        OpenUp = openU, OpenRight = openR, OpenDown = openD, OpenLeft = openL,
                        Visited = _visitedRoomIds.Contains(id), IsStart = false
                    };
                    _rooms.Add(r);
                    ExpandBounds(r.Center.x - r.Width * 0.5f, r.Center.x + r.Width * 0.5f, r.Center.y - r.Height * 0.5f, r.Center.y + r.Height * 0.5f);
                }

                // Start room neatly abuts left edge of chunk (x=300 - 64 = 236) without overlapping!
                if (_rooms.Count > 0)
                {
                    RoomInfo sr = new RoomInfo
                    {
                        InstanceId = -1001, Center = new Vector2(212f, 0f),
                        Width = 48f, Height = ChunkH, OpenRight = true, Visited = true, IsStart = true
                    };
                    _rooms.Add(sr);
                    ExpandBounds(sr.Center.x - sr.Width * 0.5f, sr.Center.x + sr.Width * 0.5f, sr.Center.y - sr.Height * 0.5f, sr.Center.y + sr.Height * 0.5f);
                }

                // Only include portals that are actually INSIDE or adjacent to dungeon chunks (ignore distant ship portal at x=0!)
                float chunkMinX = _minX, chunkMaxX = _maxX;
                PortalScript[] portals = FindObjectsOfType<PortalScript>();
                for (int i = 0; i < portals.Length; i++)
                {
                    if (portals[i] == null || !portals[i].gameObject.activeInHierarchy) continue;
                    Vector3 pp = portals[i].transform.position;
                    if (pp.x >= chunkMinX - 45f && pp.x <= chunkMaxX + 45f)
                    {
                        ExpandBounds(pp.x - 12f, pp.x + 12f, pp.y - 12f, pp.y + 12f);
                    }
                }

                // Collect REAL terrain platforms & smallChunks (and schedule 2 delayed passes for coroutine-generated platforms!)
                CollectRealDungeonTerrain();
                _terrainRescanPasses = 2;
                _terrainRescanTimer = 1.2f;

                _lastChunkCount = chunks.Length;
                _terrainDirty = true;
            }
            UpdateVisitedRoom();
        }

        private void CollectRealDungeonTerrain()
        {
            _terrainRects.Clear();
            BoxCollider[] cols = FindObjectsOfType<BoxCollider>();
            for (int i = 0; i < cols.Length; i++)
            {
                BoxCollider bc = cols[i];
                if (bc == null || !bc.enabled || bc.isTrigger || !bc.gameObject.activeInHierarchy) continue;

                Bounds b = bc.bounds;
                // Must be inside dungeon bounds and reasonable terrain block/platform size
                if (b.center.x < _minX - 10f || b.center.x > _maxX + 10f) continue;
                if (b.center.y < _minY - 10f || b.center.y > _maxY + 10f) continue;
                if (b.size.x < 1.0f || b.size.y < 0.4f) continue;
                if (b.size.x > 118f && b.size.y > 56f) continue; // skip whole-room trigger/background volumes

                // Skip dynamic entities (enemies, players, items, gatherables, chests, portals, NPCs, projectiles)
                GameObject go = bc.gameObject;
                if (go.GetComponent<EnemyScript>() != null || go.GetComponent<PlayerScript>() != null ||
                    go.GetComponent<ItemScript>() != null || go.GetComponent<ObjectScript>() != null ||
                    go.GetComponent<PortalScript>() != null || go.GetComponent<ChestScript>() != null ||
                    go.GetComponent<NPCScript>() != null || go.GetComponent<Projectile>() != null)
                    continue;
                if (go.transform.parent != null && (go.transform.parent.GetComponent<EnemyScript>() != null ||
                    go.transform.parent.GetComponent<PlayerScript>() != null))
                    continue;

                _terrainRects.Add(new Rect(b.min.x, b.min.y, b.size.x, b.size.y));
            }
        }

        private void ExpandBounds(float x0, float x1, float y0, float y1)
        {
            _minX = Mathf.Min(_minX, x0);
            _maxX = Mathf.Max(_maxX, x1);
            _minY = Mathf.Min(_minY, y0);
            _maxY = Mathf.Max(_maxY, y1);
        }

        private void RasterizeTerrainTexture()
        {
            BiomePalette pal = GetBiomePalette(SpawnerScript.curBiome);
            Color32 cVoid = pal.BgVoid;
            Color32 cRoom = pal.RoomFill;
            Color32 cUnvis = pal.RoomUnvisited;
            Color32 cCurRoom = Color.Lerp(pal.RoomFill, pal.FrameAccent, 0.22f);
            Color32 cTerrain = pal.TerrainBody;
            Color32 cTop = pal.TerrainTop;
            Color32 cWall = pal.WallEdge;
            Color32 cCurWall = Color.Lerp(pal.WallEdge, Color.white, 0.45f);

            for (int i = 0; i < _texBuffer.Length; i++) _texBuffer[i] = cVoid;

            float worldW = Mathf.Max(1f, _maxX - _minX);
            float worldH = Mathf.Max(1f, _maxY - _minY);
            float padPx = 6f;
            float scale = Mathf.Min((TexW - padPx * 2f) / worldW, (TexH - padPx * 2f) / worldH);
            float offX = (TexW - worldW * scale) * 0.5f;
            float offY = (TexH - worldH * scale) * 0.5f;

            // 1. Fill room backgrounds
            for (int i = 0; i < _rooms.Count; i++)
            {
                RoomInfo r = _rooms[i];
                if (_mapFogOfWar.Value && !r.Visited) continue;
                int x0 = Mathf.RoundToInt(offX + (r.Center.x - r.Width * 0.5f - _minX) * scale);
                int x1 = Mathf.RoundToInt(offX + (r.Center.x + r.Width * 0.5f - _minX) * scale);
                int y0 = Mathf.RoundToInt(offY + (r.Center.y - r.Height * 0.5f - _minY) * scale);
                int y1 = Mathf.RoundToInt(offY + (r.Center.y + r.Height * 0.5f - _minY) * scale);
                Color32 fill = (r.InstanceId == _currentRoomId) ? cCurRoom : (r.Visited ? cRoom : cUnvis);
                FillTexRect(x0 + 1, y0 + 1, x1 - 1, y1 - 1, fill);
            }

            // 2. Rasterize REAL terrain platforms & ground blocks with pixel-art dithering & surface crust!
            Color32 cTerrainDark = Color.Lerp(pal.TerrainBody, pal.BgVoid, 0.35f);
            Color32 cTerrainSub = Color.Lerp(pal.TerrainBody, Color.black, 0.38f);
            for (int i = 0; i < _terrainRects.Count; i++)
            {
                Rect tr = _terrainRects[i];
                if (_mapFogOfWar.Value && !IsPosInVisitedRoom(tr.center)) continue;
                int x0 = Mathf.RoundToInt(offX + (tr.xMin - _minX) * scale);
                int x1 = Mathf.RoundToInt(offX + (tr.xMax - _minX) * scale);
                int y0 = Mathf.RoundToInt(offY + (tr.yMin - _minY) * scale);
                int y1 = Mathf.RoundToInt(offY + (tr.yMax - _minY) * scale);
                if (x1 <= x0) x1 = x0 + 1;
                if (y1 <= y0) y1 = y0 + 1;
                FillTexTerrainDithered(x0, y0, x1, y1, cTerrain, cTerrainDark, cTerrainSub, cTop);
            }

            // 3. Draw crisp room walls & open doorways on top
            for (int i = 0; i < _rooms.Count; i++)
            {
                RoomInfo r = _rooms[i];
                if (_mapFogOfWar.Value && !r.Visited) continue;
                int x0 = Mathf.RoundToInt(offX + (r.Center.x - r.Width * 0.5f - _minX) * scale);
                int x1 = Mathf.RoundToInt(offX + (r.Center.x + r.Width * 0.5f - _minX) * scale);
                int y0 = Mathf.RoundToInt(offY + (r.Center.y - r.Height * 0.5f - _minY) * scale);
                int y1 = Mathf.RoundToInt(offY + (r.Center.y + r.Height * 0.5f - _minY) * scale);
                Color32 wc = (r.InstanceId == _currentRoomId) ? cCurWall : cWall;

                DrawTexWall(x0, y1, x1, y1, true, r.OpenUp, wc);
                DrawTexWall(x0, y0, x1, y0, true, r.OpenDown, wc);
                DrawTexWall(x0, y0, x0, y1, false, r.OpenLeft, wc);
                DrawTexWall(x1, y0, x1, y1, false, r.OpenRight, wc);
            }

            _terrainTex.SetPixels32(_texBuffer);
            _terrainTex.Apply(false);
        }

        private void FillTexTerrainDithered(int x0, int y0, int x1, int y1, Color32 body, Color32 dark, Color32 sub, Color32 top)
        {
            int cx0 = Mathf.Clamp(x0, 0, TexW - 1), cx1 = Mathf.Clamp(x1, 0, TexW - 1);
            int cy0 = Mathf.Clamp(y0, 0, TexH - 1), cy1 = Mathf.Clamp(y1, 0, TexH - 1);
            for (int y = cy0; y <= cy1; y++)
            {
                int row = y * TexW;
                bool isTop = (y == cy1);
                bool isSub = (y == cy1 - 1 && cy1 - cy0 >= 2);
                for (int x = cx0; x <= cx1; x++)
                {
                    if (isTop) _texBuffer[row + x] = top;
                    else if (isSub) _texBuffer[row + x] = sub;
                    else _texBuffer[row + x] = (((x * 3 + y * 5) & 3) == 0) ? dark : body;
                }
            }
        }

        private void FillTexRect(int x0, int y0, int x1, int y1, Color32 col)
        {
            x0 = Mathf.Clamp(x0, 0, TexW - 1); x1 = Mathf.Clamp(x1, 0, TexW - 1);
            y0 = Mathf.Clamp(y0, 0, TexH - 1); y1 = Mathf.Clamp(y1, 0, TexH - 1);
            for (int y = y0; y <= y1; y++)
            {
                int row = y * TexW;
                for (int x = x0; x <= x1; x++) _texBuffer[row + x] = col;
            }
        }

        private void DrawTexWall(int x0, int y0, int x1, int y1, bool horiz, bool open, Color32 col)
        {
            if (!open) { FillTexRect(x0, y0, x1, y1, col); return; }
            if (horiz)
            {
                int stub = Mathf.Max(2, (x1 - x0) / 4);
                FillTexRect(x0, y0, x0 + stub, y1, col);
                FillTexRect(x1 - stub, y0, x1, y1, col);
            }
            else
            {
                int stub = Mathf.Max(2, (y1 - y0) / 4);
                FillTexRect(x0, y0, x1, y0 + stub, col);
                FillTexRect(x0, y1 - stub, x1, y1, col);
            }
        }

        private void RefreshMapMarkers()
        {
            _markers.Clear();
            if (!GameScript.inInstance || _rooms.Count == 0) return;

            // Portals (only inside dungeon bounds, skip distant ship portal!)
            PortalScript[] portals = FindObjectsOfType<PortalScript>();
            for (int i = 0; i < portals.Length; i++)
            {
                PortalScript p = portals[i];
                if (p == null || !p.gameObject.activeInHierarchy) continue;
                Vector3 pos = p.transform.position;
                if (pos.x < _minX - 20f || pos.x > _maxX + 20f) continue;
                bool isShip = FiPortalShip != null && (bool)FiPortalShip.GetValue(p);
                _markers.Add(new MarkerInfo { Pos = new Vector2(pos.x, pos.y), Type = (p.portalOut || isShip) ? MarkerType.PortalStart : MarkerType.PortalEnd });
            }

            // Resources / Collectibles: Plants, Trees, Ores, Bugspots
            if (_mapShowResources.Value)
            {
                ObjectScript[] objs = FindObjectsOfType<ObjectScript>();
                for (int i = 0; i < objs.Length; i++)
                {
                    ObjectScript o = objs[i];
                    if (o == null || !o.gameObject.activeInHierarchy) continue;
                    bool dying = FiObjDying != null && (bool)FiObjDying.GetValue(o);
                    int hp = FiObjHp != null ? (int)FiObjHp.GetValue(o) : 1;
                    if (dying || hp <= 0) continue;

                    string nm = (o.gameObject.name + " " + o.gameObject.tag).ToLowerInvariant();
                    MarkerType mt;
                    if (nm.Contains("ore")) mt = MarkerType.Ore;
                    else if (nm.Contains("plant") || nm.Contains("herb")) mt = MarkerType.Plant;
                    else if (nm.Contains("tree")) mt = MarkerType.Tree;
                    else if (nm.Contains("bug")) mt = MarkerType.Bugspot;
                    else mt = MarkerType.Plant;

                    Vector3 pos = o.transform.position;
                    _markers.Add(new MarkerInfo { Pos = new Vector2(pos.x, pos.y), Type = mt });
                }
            }

            // Chests, Objectives, NPCs, Ground Loot
            if (_mapShowChestsLoot.Value)
            {
                ChestScript[] chests = FindObjectsOfType<ChestScript>();
                for (int i = 0; i < chests.Length; i++)
                {
                    ChestScript c = chests[i];
                    if (c == null || !c.gameObject.activeInHierarchy) continue;
                    if (FiChestOpened != null && (bool)FiChestOpened.GetValue(c)) continue;
                    bool isGold = FiChestGold != null && (bool)FiChestGold.GetValue(c);
                    Vector3 pos = c.transform.position;
                    _markers.Add(new MarkerInfo { Pos = new Vector2(pos.x, pos.y), Type = isGold ? MarkerType.ChestGold : MarkerType.Chest });
                }

                ObjectiveScript[] objectives = FindObjectsOfType<ObjectiveScript>();
                for (int i = 0; i < objectives.Length; i++)
                {
                    ObjectiveScript ob = objectives[i];
                    if (ob == null || !ob.gameObject.activeInHierarchy) continue;
                    if (FiObjectiveCompleted != null && (bool)FiObjectiveCompleted.GetValue(ob)) continue;
                    Vector3 pos = ob.transform.position;
                    _markers.Add(new MarkerInfo { Pos = new Vector2(pos.x, pos.y), Type = MarkerType.Objective });
                }

                NPCScript[] npcs = FindObjectsOfType<NPCScript>();
                for (int i = 0; i < npcs.Length; i++)
                {
                    NPCScript n = npcs[i];
                    if (n == null || !n.gameObject.activeInHierarchy) continue;
                    Vector3 pos = n.transform.position;
                    _markers.Add(new MarkerInfo { Pos = new Vector2(pos.x, pos.y), Type = MarkerType.NPC });
                }

                ItemScript[] drops = FindObjectsOfType<ItemScript>();
                for (int i = 0; i < drops.Length; i++)
                {
                    ItemScript d = drops[i];
                    if (d == null || !d.gameObject.activeInHierarchy) continue;
                    if (FiItemPickedUp != null && (bool)FiItemPickedUp.GetValue(d)) continue;
                    if (FiItemDead != null && (bool)FiItemDead.GetValue(d)) continue;
                    Vector3 pos = d.transform.position;
                    _markers.Add(new MarkerInfo { Pos = new Vector2(pos.x, pos.y), Type = MarkerType.Loot });
                }
            }

            // Enemies (Ground = Red, Flying/Worm = Blue, Boss = Magenta Pulse)
            if (_mapShowEnemies.Value)
            {
                EnemyScript[] enemies = FindObjectsOfType<EnemyScript>();
                for (int i = 0; i < enemies.Length; i++)
                {
                    EnemyScript e = enemies[i];
                    if (e == null || e.dead || e.dying || e.hp <= 0 || e.isEgg || !e.gameObject.activeInHierarchy) continue;
                    Vector3 pos = e.transform.position;
                    MarkerType mt = e.isBoss ? MarkerType.Boss : (e.isFlying ? MarkerType.EnemyFlying : MarkerType.EnemyGround);
                    _markers.Add(new MarkerInfo { Pos = new Vector2(pos.x, pos.y), Type = mt });
                }
                AddBossMarkers<Destroyer>(w => w.isMainHead, false, MarkerType.Boss);
                AddBossMarkers<DestroyerTrue>(w => w.isMainHead, false, MarkerType.Boss);
                AddBossMarkers<Millipede>(w => w.isMainHead, false, MarkerType.Boss);
                AddBossMarkers<ScarabScript>(w => w.isMainHead, false, MarkerType.Boss);
                AddBossMarkers<SliverScript>(w => w.isMainHead, false, MarkerType.EnemyFlying);
                AddBossMarkers<WormScript>(w => w.isMainHead, false, MarkerType.EnemyFlying);
                AddBossMarkers<Hivemind>(w => true, true, MarkerType.Boss);
            }
        }

        private void AddBossMarkers<T>(Func<T, bool> pred, bool hasDeadField, MarkerType mt) where T : MonoBehaviour
        {
            Type t = typeof(T);
            T[] arr = FindObjectsOfType<T>();
            for (int i = 0; i < arr.Length; i++)
            {
                T w = arr[i];
                if (w == null || !w.gameObject.activeInHierarchy || !pred(w)) continue;
                int hp = ReadInt(w, t, FiHpCache, "hp");
                if (ReadBool(w, t, FiDyingCache, "dying") || (hasDeadField && ReadBool(w, t, FiDeadCache, "dead")) || hp <= 0) continue;
                Vector3 pos = w.transform.position;
                _markers.Add(new MarkerInfo { Pos = new Vector2(pos.x, pos.y), Type = mt });
            }
        }

        private bool IsPosInVisitedRoom(Vector2 pos)
        {
            for (int i = 0; i < _rooms.Count; i++)
            {
                RoomInfo r = _rooms[i];
                if (!r.Visited) continue;
                if (Mathf.Abs(pos.x - r.Center.x) <= r.Width * 0.55f &&
                    Mathf.Abs(pos.y - r.Center.y) <= r.Height * 0.55f)
                    return true;
            }
            return false;
        }

        // =========================================================================
        // ONGUI: PIXEL RADAR MINIMAP + SETTINGS MENU + TOAST
        // =========================================================================
        // =========================================================================
        // PIXEL-ART 9-SLICE UI THEME ENGINE (Matches Roguelands Native Aesthetic)
        // =========================================================================
        private static Texture2D Make9SlicePixelBox(int size, Color outline, Color hiBevel, Color loBevel, Color fill, bool cornerCheckers)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color trans = new Color(0f, 0f, 0f, 0f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isCornerCut = (x == 0 || x == size - 1) && (y == 0 || y == size - 1);
                    if (isCornerCut) { tex.SetPixel(x, y, trans); continue; }

                    bool isOuter = (x == 0 || x == size - 1 || y == 0 || y == size - 1) ||
                                   ((x == 1 || x == size - 2) && (y == 1 || y == size - 2));
                    if (isOuter) { tex.SetPixel(x, y, outline); continue; }

                    // Top/Left bright bevel, Bottom/Right dark bevel (Unity tex Y=0 is bottom)
                    if (y == size - 2 || x == 1) { tex.SetPixel(x, y, hiBevel); continue; }
                    if (y == 1 || x == size - 2) { tex.SetPixel(x, y, loBevel); continue; }

                    // Signature Roguelands subtle corner checkerboard pixels
                    if (cornerCheckers && x >= 2 && x <= 4 && y >= size - 5 && y <= size - 3 && ((x + y) % 2 == 0))
                    {
                        tex.SetPixel(x, y, Color.Lerp(fill, hiBevel, 0.55f));
                        continue;
                    }
                    tex.SetPixel(x, y, fill);
                }
            }
            tex.Apply(false);
            UnityEngine.Object.DontDestroyOnLoad(tex);
            return tex;
        }

        private static Texture2D MakePixelIcon(string[] rows, Color cPrimary, Color cBright, Color cOutline)
        {
            int h = rows.Length, w = rows[0].Length;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color trans = new Color(0f, 0f, 0f, 0f);
            for (int y = 0; y < h; y++)
            {
                string row = rows[h - 1 - y];
                for (int x = 0; x < w; x++)
                {
                    char ch = row[x];
                    Color col = (ch == 'K') ? cOutline : (ch == 'W') ? cBright : (ch == 'P') ? cPrimary : trans;
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply(false);
            UnityEngine.Object.DontDestroyOnLoad(tex);
            return tex;
        }

        private static void BuildPixelUITheme()
        {
            Color kBlack = new Color(0.03f, 0.04f, 0.06f, 0.98f);
            // Main Roguelands dark charcoal panel (matches native Inventory & Emblem Forge boxes!)
            _pxPanelTex = Make9SlicePixelBox(16, kBlack, new Color(0.32f, 0.36f, 0.44f, 0.98f), new Color(0.08f, 0.09f, 0.13f, 0.98f), new Color(0.13f, 0.15f, 0.19f, 0.96f), true);
            _pxPanelHeaderTex = Make9SlicePixelBox(12, kBlack, new Color(0.38f, 0.46f, 0.58f, 1f), new Color(0.09f, 0.11f, 0.16f, 1f), new Color(0.17f, 0.20f, 0.27f, 0.98f), false);
            _pxPanelAlertTex = Make9SlicePixelBox(12, kBlack, new Color(0.96f, 0.34f, 0.28f, 1f), new Color(0.35f, 0.06f, 0.08f, 1f), new Color(0.14f, 0.04f, 0.06f, 0.95f), false);

            // Tactile 9-slice pixel buttons
            _pxBtnNormalTex = Make9SlicePixelBox(12, kBlack, new Color(0.38f, 0.43f, 0.52f, 1f), new Color(0.10f, 0.12f, 0.16f, 1f), new Color(0.19f, 0.22f, 0.28f, 1f), false);
            _pxBtnHoverTex = Make9SlicePixelBox(12, kBlack, new Color(0.45f, 0.88f, 1.0f, 1f), new Color(0.12f, 0.32f, 0.45f, 1f), new Color(0.22f, 0.32f, 0.42f, 1f), false);
            _pxBtnActiveTex = Make9SlicePixelBox(12, kBlack, new Color(0.40f, 0.96f, 0.65f, 1f), new Color(0.08f, 0.34f, 0.22f, 1f), new Color(0.12f, 0.26f, 0.20f, 1f), false);
            _pxBtnActiveHoverTex = Make9SlicePixelBox(12, kBlack, new Color(0.60f, 1.0f, 0.78f, 1f), new Color(0.12f, 0.44f, 0.28f, 1f), new Color(0.16f, 0.36f, 0.26f, 1f), false);

            // Pixel slider track & thumb
            _pxSliderTrackTex = Make9SlicePixelBox(10, kBlack, new Color(0.08f, 0.09f, 0.12f, 1f), new Color(0.28f, 0.32f, 0.40f, 1f), new Color(0.09f, 0.11f, 0.15f, 1f), false);
            _pxSliderThumbTex = Make9SlicePixelBox(10, kBlack, new Color(0.55f, 0.95f, 1.0f, 1f), new Color(0.12f, 0.42f, 0.58f, 1f), new Color(0.24f, 0.72f, 0.92f, 1f), false);

            // Hand-crafted pixel-art radar icons (9x9)
            _pxIconSkull = MakePixelIcon(new string[] {
                "..KKKKK..",
                ".KPPWPPK.",
                "KPPPPPPPK",
                "KPKPPPKPK",
                "KPPPPPPPK",
                ".KPKPKPK.",
                "..KKKKK.."
            }, new Color(1.0f, 0.22f, 0.80f, 1f), new Color(1.0f, 0.82f, 0.96f, 1f), kBlack);

            _pxIconChest = MakePixelIcon(new string[] {
                ".KKKKKKK.",
                "KPPPPPPPK",
                "KKKWWKKKK",
                "KPPWWPPPK",
                "KPPPPPPPK",
                ".KKKKKKK."
            }, new Color(0.98f, 0.76f, 0.14f, 1f), new Color(1.0f, 0.98f, 0.65f, 1f), kBlack);

            _pxIconPortal = MakePixelIcon(new string[] {
                "...KKK...",
                "..KPPPK..",
                ".KPWWWPK.",
                "KPWPPPWPK",
                ".KPWWWPK.",
                "..KPPPK..",
                "...KKK..."
            }, new Color(0.22f, 0.96f, 0.48f, 1f), new Color(0.85f, 1.0f, 0.92f, 1f), kBlack);

            _pxIconPlayer = MakePixelIcon(new string[] {
                "...KKK...",
                "..KWWWK..",
                ".KWWPWWK.",
                "KWWPPPWWK",
                ".KWWPWWK.",
                "..KWWWK..",
                "...KKK..."
            }, new Color(0.32f, 0.92f, 1.0f, 1f), Color.white, kBlack);

            _pxIconGear = MakePixelIcon(new string[] {
                "...KKK...",
                ".KKPPPKK.",
                ".KPPWPPK.",
                "KPPWKWWPK",
                ".KPPWPPK.",
                ".KKPPPKK.",
                "...KKK..."
            }, new Color(0.45f, 0.86f, 1.0f, 1f), new Color(0.94f, 0.98f, 1.0f, 1f), kBlack);

            // Pixel slime/ground enemy (7x6)
            _pxIconEnemy = MakePixelIcon(new string[] {
                "..KKK..",
                ".KPPPK.",
                "KPWKWPK",
                "KPPPPPK",
                "KPPPPPK",
                ".KKKKK."
            }, new Color(0.96f, 0.20f, 0.24f, 1f), new Color(1.0f, 0.86f, 0.86f, 1f), kBlack);

            // Pixel flying/bat enemy (7x5)
            _pxIconFlying = MakePixelIcon(new string[] {
                "KK...KK",
                "KPK.KPK",
                ".KWWWK.",
                "..KPK..",
                "...K..."
            }, new Color(0.28f, 0.66f, 1.0f, 1f), new Color(0.84f, 0.96f, 1.0f, 1f), kBlack);

            // Pixel plant/leaf (7x6)
            _pxIconPlant = MakePixelIcon(new string[] {
                "..KKK..",
                ".KPWPK.",
                "KPPPPPK",
                ".KPPPK.",
                "..KPK..",
                "...K..."
            }, new Color(0.26f, 0.88f, 0.34f, 1f), new Color(0.75f, 1.0f, 0.72f, 1f), kBlack);

            // Pixel ore crystal (7x6)
            _pxIconOre = MakePixelIcon(new string[] {
                "...K...",
                "..KWK..",
                ".KPWPK.",
                "KPPPPPK",
                ".KPPPK.",
                "..KKK.."
            }, new Color(0.22f, 0.82f, 0.98f, 1f), new Color(0.86f, 1.0f, 1.0f, 1f), kBlack);

            // Pixel bugspot/beetle (7x6)
            _pxIconBug = MakePixelIcon(new string[] {
                ".K...K.",
                "..KKK..",
                ".KPWPK.",
                "KPPPPPK",
                ".KPPPK.",
                "..KKK.."
            }, new Color(0.98f, 0.78f, 0.16f, 1f), new Color(1.0f, 0.96f, 0.68f, 1f), kBlack);
        }

        private static void DrawPixelPanel(Rect r, Texture2D tex)
        {
            if (tex == null) { DrawRect(r, new Color(0.12f, 0.14f, 0.18f, 0.95f)); return; }
            GUIStyle s = new GUIStyle();
            s.normal.background = tex;
            s.border = new RectOffset(4, 4, 4, 4);
            GUI.Box(r, GUIContent.none, s);
        }

        private void DrawShadowLabel(Rect r, string text, GUIStyle style)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (_shadowStyle == null) _shadowStyle = new GUIStyle(style);
            _shadowStyle.fontSize = style.fontSize;
            _shadowStyle.fontStyle = style.fontStyle;
            _shadowStyle.alignment = style.alignment;
            _shadowStyle.wordWrap = style.wordWrap;
            _shadowStyle.normal.textColor = new Color(0f, 0f, 0f, 0.92f);
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), text, _shadowStyle);
            GUI.Label(r, text, style);
        }

        private void EnsureStyles()
        {
            if (_titleStyle != null) return;

            _titleStyle = new GUIStyle(GUI.skin.label);
            _titleStyle.fontSize = 11;
            _titleStyle.fontStyle = FontStyle.Bold;
            _titleStyle.normal.textColor = new Color(0.90f, 0.94f, 0.98f, 0.98f);
            _titleStyle.alignment = TextAnchor.MiddleLeft;

            _legendStyle = new GUIStyle(GUI.skin.label);
            _legendStyle.fontSize = 10;
            _legendStyle.fontStyle = FontStyle.Bold;
            _legendStyle.normal.textColor = new Color(0.88f, 0.92f, 0.96f, 0.95f);
            _legendStyle.alignment = TextAnchor.MiddleCenter;

            _headerStyle = new GUIStyle(GUI.skin.label);
            _headerStyle.fontSize = 14;
            _headerStyle.fontStyle = FontStyle.Bold;
            _headerStyle.normal.textColor = new Color(0.98f, 0.84f, 0.34f, 1.0f); // Roguelands signature gold
            _headerStyle.alignment = TextAnchor.MiddleLeft;

            _labelStyle = new GUIStyle(GUI.skin.label);
            _labelStyle.fontSize = 12;
            _labelStyle.fontStyle = FontStyle.Bold;
            _labelStyle.wordWrap = true;
            _labelStyle.normal.textColor = new Color(0.92f, 0.95f, 0.98f, 1.0f);
            _labelStyle.alignment = TextAnchor.MiddleLeft;

            _btnStyle = new GUIStyle(GUI.skin.button);
            _btnStyle.fontSize = 12;
            _btnStyle.fontStyle = FontStyle.Bold;
            _btnStyle.normal.background = _pxBtnNormalTex;
            _btnStyle.hover.background = _pxBtnHoverTex;
            _btnStyle.active.background = _pxBtnHoverTex;
            _btnStyle.normal.textColor = new Color(0.90f, 0.94f, 0.98f, 1f);
            _btnStyle.hover.textColor = Color.white;
            _btnStyle.active.textColor = Color.white;
            _btnStyle.border = new RectOffset(4, 4, 4, 4);
            _btnStyle.padding = new RectOffset(6, 6, 3, 3);

            _btnActiveStyle = new GUIStyle(_btnStyle);
            _btnActiveStyle.normal.background = _pxBtnActiveTex;
            _btnActiveStyle.hover.background = _pxBtnActiveHoverTex;
            _btnActiveStyle.active.background = _pxBtnActiveHoverTex;
            _btnActiveStyle.normal.textColor = new Color(0.55f, 1.0f, 0.75f, 1f);
            _btnActiveStyle.hover.textColor = Color.white;

            _sliderTrackStyle = new GUIStyle(GUI.skin.horizontalSlider);
            _sliderTrackStyle.normal.background = _pxSliderTrackTex;
            _sliderTrackStyle.border = new RectOffset(3, 3, 3, 3);
            _sliderTrackStyle.fixedHeight = 12f;

            _sliderThumbStyle = new GUIStyle(GUI.skin.horizontalSliderThumb);
            _sliderThumbStyle.normal.background = _pxSliderThumbTex;
            _sliderThumbStyle.hover.background = _pxSliderThumbTex;
            _sliderThumbStyle.active.background = _pxSliderThumbTex;
            _sliderThumbStyle.border = new RectOffset(2, 2, 2, 2);
            _sliderThumbStyle.fixedWidth = 12f;
            _sliderThumbStyle.fixedHeight = 16f;

            _toastStyle = new GUIStyle(GUI.skin.label);
            _toastStyle.fontSize = 13;
            _toastStyle.fontStyle = FontStyle.Bold;
            _toastStyle.alignment = TextAnchor.MiddleCenter;
            _toastStyle.normal.textColor = new Color(1.0f, 0.92f, 0.45f, 1.0f);
        }

        private void OnGUI()
        {
            if (_whiteTex == null) return;
            EnsureStyles();

            if (_mapEnabled.Value && GameScript.inInstance && _rooms.Count > 0) DrawMinimap();
            if (_emblemAutoBtnEnabled.Value) DrawEmblemAutoForgeButton();
            if (_quickStorageBarEnabled.Value) DrawQuickStorageBar();
            if (_tierBadgeEnabled.Value) DrawHoveredTierAccentBar();
            if (_recipeTooltipEnabled.Value) DrawRecipeHoverTooltip();
            if (_charCreateGuideEnabled.Value) DrawCharCreationStatGuide();
            if (_bossBannerTimer > 0f && !string.IsNullOrEmpty(_bossBannerText)) DrawBossAlertBanner();
            if (_levelUpSummaryEnabled.Value && _levelUpCardTimer > 0f) DrawLevelUpSummaryCard();
            if (_menuOpen) DrawSettingsMenu();

            if (_toastTimer > 0f && !string.IsNullOrEmpty(_toastText))
            {
                float tw = Mathf.Clamp(_toastStyle.CalcSize(new GUIContent(_toastText)).x + 36f, 260f, Screen.width - 40f);
                float th = Mathf.Max(32f, _toastStyle.CalcHeight(new GUIContent(_toastText), tw - 16f) + 12f);
                float tx = (Screen.width - tw) * 0.5f, ty = 20f;
                Color prev = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(_toastTimer * 1.5f));
                DrawPixelPanel(new Rect(tx, ty, tw, th), _pxPanelHeaderTex);
                DrawShadowLabel(new Rect(tx + 8, ty, tw - 16, th), _toastText, _toastStyle);
                GUI.color = prev;
            }
        }

        private void DrawMinimap()
        {
            BiomePalette pal = GetBiomePalette(SpawnerScript.curBiome);
            float w = _mapWidth.Value;
            float h = _mapHeight.Value;
            float headerH = 20f;
            float footerH = 18f;
            float totalH = headerH + h + footerH;
            float x = Screen.width - w - _mapMarginR.Value;
            float y = _mapMarginT.Value;

            // Roguelands-native 9-slice stepped pixel frame!
            DrawPixelPanel(new Rect(x - 4, y - 4, w + 8, totalH + 8), _pxPanelTex);
            DrawPixelPanel(new Rect(x, y, w, headerH), _pxPanelHeaderTex);
            DrawRect(new Rect(x + 2, y + headerH - 1, w - 4, 1.5f), new Color(pal.FrameAccent.r, pal.FrameAccent.g, pal.FrameAccent.b, 0.75f));

            int visitedCount = 0;
            for (int i = 0; i < _rooms.Count; i++) if (_rooms[i].Visited) visitedCount++;
            DrawShadowLabel(new Rect(x + 6, y, w - 12, headerH),
                string.Format("像素地形图 [{0}] {1}/{2}  ({3}隐藏 {4}设置)", _mapFogOfWar.Value ? "迷雾" : "全图", visitedCount, _rooms.Count, _keyToggleMap.Value, _keyMenu.Value),
                _titleStyle);

            // Draw pixel-art rasterized terrain texture
            Rect mapArea = new Rect(x, y + headerH, w, h);
            if (_terrainTex != null)
            {
                GUI.DrawTexture(mapArea, _terrainTex, ScaleMode.StretchToFill, true);
            }

            // Dynamic subtle radar sweep bar
            float now = Time.unscaledTime;
            if (_mapDynamicFX.Value)
            {
                float sweepT = (now * 0.28f) % 1.0f;
                float sweepX = x + sweepT * w;
                DrawRect(new Rect(sweepX - 10f, y + headerH, 10f, h), new Color(pal.FrameAccent.r, pal.FrameAccent.g, pal.FrameAccent.b, 0.07f));
                DrawRect(new Rect(sweepX, y + headerH, 1.5f, h), new Color(pal.FrameAccent.r, pal.FrameAccent.g, pal.FrameAccent.b, 0.24f));
            }

            // Match EXACT world->texture->screen transform
            float worldW = Mathf.Max(1f, _maxX - _minX);
            float worldH = Mathf.Max(1f, _maxY - _minY);
            float padPx = 6f;
            float texScale = Mathf.Min((TexW - padPx * 2f) / worldW, (TexH - padPx * 2f) / worldH);
            float texOffX = (TexW - worldW * texScale) * 0.5f;
            float texOffY = (TexH - worldH * texScale) * 0.5f;
            float sxRatio = w / (float)TexW;
            float syRatio = h / (float)TexH;

            float pulse = _mapDynamicFX.Value ? (0.5f + 0.5f * Mathf.Sin(now * 5.5f)) : 0.5f;
            float wave = _mapDynamicFX.Value ? ((now * 1.4f) % 1.0f) : 0f;

            // Draw entity & collectible markers
            for (int i = 0; i < _markers.Count; i++)
            {
                MarkerInfo m = _markers[i];
                if (_mapFogOfWar.Value && !IsPosInVisitedRoom(m.Pos)) continue;

                float tx = texOffX + (m.Pos.x - _minX) * texScale;
                float ty = texOffY + (m.Pos.y - _minY) * texScale;
                float mx = x + tx * sxRatio;
                float my = y + headerH + (TexH - ty) * syRatio;
                if (mx < x + 2 || mx > x + w - 2 || my < y + headerH + 2 || my > y + headerH + h - 2) continue;

                switch (m.Type)
                {
                    case MarkerType.Tree:
                        if (_pxIconPlant != null) GUI.DrawTexture(new Rect(mx - 3.5f, my - 3f, 7f, 6f), _pxIconPlant, ScaleMode.StretchToFill, true);
                        else DrawOutlinedDot(mx, my, 3.0f, new Color(0.18f, 0.68f, 0.25f, 0.95f));
                        break;
                    case MarkerType.Plant:
                        if (_pxIconPlant != null) GUI.DrawTexture(new Rect(mx - 4f, my - 3.5f, 8f, 7f), _pxIconPlant, ScaleMode.StretchToFill, true);
                        else DrawOutlinedDot(mx, my, 3.5f, new Color(0.32f, 0.96f, 0.36f, 1f));
                        break;
                    case MarkerType.Ore:
                        if (_pxIconOre != null) GUI.DrawTexture(new Rect(mx - 4f, my - 3.5f, 8f, 7f), _pxIconOre, ScaleMode.StretchToFill, true);
                        else DrawOutlinedDot(mx, my, 3.5f, new Color(0.28f, 0.86f, 0.96f, 1f));
                        break;
                    case MarkerType.Bugspot:
                        if (_pxIconBug != null) GUI.DrawTexture(new Rect(mx - 4f, my - 3.5f, 8f, 7f), _pxIconBug, ScaleMode.StretchToFill, true);
                        else DrawOutlinedDot(mx, my, 3.5f, new Color(0.98f, 0.82f, 0.22f, 1f));
                        break;
                    case MarkerType.Loot:
                        DrawDot(mx, my, 2.5f + pulse * 0.8f, new Color(0.85f, 0.98f, 1.0f, 0.85f));
                        break;
                    case MarkerType.Chest:
                        if (_pxIconChest != null) GUI.DrawTexture(new Rect(mx - 4.5f, my - 3.5f, 9f, 7f), _pxIconChest, ScaleMode.StretchToFill, true);
                        else DrawOutlinedDot(mx, my, 4.5f, new Color(1.0f, 0.80f, 0.16f, 1f));
                        break;
                    case MarkerType.ChestGold:
                        if (_mapDynamicFX.Value) DrawRing(mx, my, 8f + pulse * 3f, new Color(1.0f, 0.90f, 0.25f, 0.65f));
                        if (_pxIconChest != null) GUI.DrawTexture(new Rect(mx - 5.5f, my - 4.5f, 11f, 9f), _pxIconChest, ScaleMode.StretchToFill, true);
                        else DrawOutlinedDot(mx, my, 5.5f, new Color(1.0f, 0.94f, 0.30f, 1f));
                        break;
                    case MarkerType.NPC:
                        DrawOutlinedDot(mx, my, 5.0f, new Color(0.38f, 1.0f, 0.82f, 1f));
                        break;
                    case MarkerType.Objective:
                        if (_mapDynamicFX.Value) DrawRing(mx, my, 7f + wave * 8f, new Color(1.0f, 0.92f, 0.28f, (1f - wave) * 0.85f));
                        DrawOutlinedDot(mx, my, 5.5f, new Color(1.0f, 0.95f, 0.35f, 1f));
                        break;
                    case MarkerType.EnemyGround:
                        if (_pxIconEnemy != null) GUI.DrawTexture(new Rect(mx - 4f, my - 3.5f, 8f, 7f), _pxIconEnemy, ScaleMode.StretchToFill, true);
                        else DrawOutlinedDot(mx, my, 3.8f, new Color(0.98f, 0.22f, 0.22f, 1f));
                        break;
                    case MarkerType.EnemyFlying:
                        if (_pxIconFlying != null) GUI.DrawTexture(new Rect(mx - 4.5f, my - 3.5f, 9f, 7f), _pxIconFlying, ScaleMode.StretchToFill, true);
                        else DrawOutlinedDot(mx, my, 4.0f, new Color(0.28f, 0.62f, 1.0f, 1f));
                        break;
                    case MarkerType.Boss:
                        if (_mapDynamicFX.Value) DrawRing(mx, my, 10f + wave * 12f, new Color(1.0f, 0.18f, 0.78f, (1f - wave) * 0.90f));
                        if (_pxIconSkull != null) GUI.DrawTexture(new Rect(mx - 6f, my - 5f, 12f, 10f), _pxIconSkull, ScaleMode.StretchToFill, true);
                        else DrawOutlinedDot(mx, my, 6.5f + pulse * 1.2f, new Color(1.0f, 0.22f, 0.82f, 1f));
                        break;
                    case MarkerType.PortalStart:
                        if (_mapDynamicFX.Value) DrawRing(mx, my, 7f + pulse * 3f, new Color(0.25f, 0.85f, 1.0f, 0.65f));
                        DrawOutlinedDot(mx, my, 5.5f, new Color(0.30f, 0.90f, 1.0f, 1f));
                        break;
                    case MarkerType.PortalEnd:
                        if (_mapDynamicFX.Value) DrawRing(mx, my, 9f + wave * 10f, new Color(0.25f, 1.0f, 0.45f, (1f - wave) * 0.9f));
                        if (_pxIconPortal != null) GUI.DrawTexture(new Rect(mx - 5.5f, my - 5.5f, 11f, 11f), _pxIconPortal, ScaleMode.StretchToFill, true);
                        else DrawOutlinedDot(mx, my, 6.5f, new Color(0.25f, 1.0f, 0.45f, 1f));
                        break;
                }
            }

            // Draw Player pixel beacon on top
            if (_hasPlayer)
            {
                float tx = texOffX + (_playerPos.x - _minX) * texScale;
                float ty = texOffY + (_playerPos.y - _minY) * texScale;
                float px = x + tx * sxRatio;
                float py = y + headerH + (TexH - ty) * syRatio;
                if (px >= x + 2 && px <= x + w - 2 && py >= y + headerH + 2 && py <= y + headerH + h - 2)
                {
                    if (_mapDynamicFX.Value)
                        DrawRing(px, py, 8f + wave * 9f, new Color(0.55f, 0.96f, 1.0f, (1f - wave) * 0.85f));
                    if (_pxIconPlayer != null) GUI.DrawTexture(new Rect(px - 5f, py - 5f, 10f, 10f), _pxIconPlayer, ScaleMode.StretchToFill, true);
                    else DrawOutlinedDot(px, py, 5.5f, Color.white);
                }
            }

            // Compact color-coded legend bar at bottom
            float ly = y + headerH + h;
            DrawRect(new Rect(x, ly, w, footerH), new Color(0.05f, 0.08f, 0.12f, 0.96f));
            DrawRect(new Rect(x, ly, w, 1), new Color(pal.FrameAccent.r, pal.FrameAccent.g, pal.FrameAccent.b, 0.40f));
            DrawLegendItem(x + 6, ly, new Color(0.98f, 0.22f, 0.22f), "敌");
            DrawLegendItem(x + 38, ly, new Color(0.28f, 0.62f, 1.0f), "飞");
            DrawLegendItem(x + 70, ly, new Color(1.0f, 0.22f, 0.82f), "王");
            DrawLegendItem(x + 102, ly, new Color(0.32f, 0.96f, 0.36f), "植");
            DrawLegendItem(x + 134, ly, new Color(0.28f, 0.86f, 0.96f), "矿");
            DrawLegendItem(x + 166, ly, new Color(0.98f, 0.82f, 0.22f), "虫");
            DrawLegendItem(x + 198, ly, new Color(1.0f, 0.84f, 0.18f), "箱");
            DrawLegendItem(x + 230, ly, new Color(0.25f, 1.0f, 0.45f), "门");
        }

        private void DrawLegendItem(float x, float y, Color c, string txt)
        {
            DrawRect(new Rect(x, y + 5, 6, 6), c);
            GUI.Label(new Rect(x + 8, y, 22, 17), txt, _legendStyle);
        }

        // =========================================================================
        // IN-GAME SETTINGS WINDOW
        // =========================================================================
        private void DrawSettingsMenu()
        {
            _menuRect = GUI.Window(94821, _menuRect, DrawSettingsWindowInner, GUIContent.none, GUIStyle.none);
        }

        private void DrawSettingsWindowInner(int winId)
        {
            float w = _menuRect.width, h = _menuRect.height;

            // Roguelands-native stepped-corner 9-slice pixel panel!
            DrawPixelPanel(new Rect(0, 0, w, h), _pxPanelTex);
            DrawPixelPanel(new Rect(4, 4, w - 8, 32), _pxPanelHeaderTex);

            if (_pxIconGear != null)
                GUI.DrawTexture(new Rect(12, 11, 18, 18), _pxIconGear, ScaleMode.StretchToFill, true);
            DrawShadowLabel(new Rect(36, 6, w - 100, 26), "ROGUELANDS PLUS 像素设置面板 v1.5", _headerStyle);
            if (GUI.Button(new Rect(w - 60, 8, 48, 24), "关闭", _btnStyle)) { _menuOpen = false; _rebindingKey = null; }

            string[] tabs = new string[] { "快捷键", "怪物血条", "地形雷达图", "背包/仓库整理" };
            float tabW = (w - 24f) / tabs.Length;
            for (int i = 0; i < tabs.Length; i++)
            {
                if (GUI.Button(new Rect(12f + i * tabW, 44f, tabW - 4f, 28f), tabs[i], _menuTab == i ? _btnActiveStyle : _btnStyle))
                { _menuTab = i; _rebindingKey = null; }
            }

            float y = 86f, lx = 18f, cw = w - 36f;

            if (_menuTab == 0)
            {
                GUI.Label(new Rect(lx, y, cw, 22), "点击右侧按钮后按下任意键盘键即可重绑（ESC 取消）：", _titleStyle);
                y += 30f;
                y = DrawKeybindRow(lx, y, cw, "打开/关闭本设置菜单", "OpenSettingsMenu", _keyMenu);
                y = DrawKeybindRow(lx, y, cw, "一键整理背包 / 仓库", "SortInventoryOrStorage", _keySort);
                y = DrawKeybindRow(lx, y, cw, "开关怪物头顶血条", "ToggleEnemyHP", _keyToggleHP);
                y = DrawKeybindRow(lx, y, cw, "开关右上角地形雷达图", "ToggleMinimap", _keyToggleMap);
                y = DrawKeybindRow(lx, y, cw, "切换雷达图全图/迷雾", "ToggleMinimapFog", _keyToggleFog);
                y += 14f;
                if (GUI.Button(new Rect(lx, y, 160, 28), "恢复默认快捷键", _btnStyle))
                {
                    _keyMenu.Value = KeyCode.F6; _keyToggleHP.Value = KeyCode.F8;
                    _keyToggleMap.Value = KeyCode.M; _keyToggleFog.Value = KeyCode.N; _keySort.Value = KeyCode.R;
                    ShowToast("已恢复默认快捷键");
                }
            }
            else if (_menuTab == 1)
            {
                y = DrawToggleRow(lx, y, cw, "启用怪物头顶血条", _hpEnabled, v => { if (!v) HideAllBars(); });
                y = DrawToggleRow(lx, y, cw, "仅在怪物受伤后显示血条", _hpOnlyDamaged, null);
                y = DrawToggleRow(lx, y, cw, "显示具体血量数字 (当前/最大)", _hpShowNumbers, null);
                y += 6f;
                y = DrawSliderRow(lx, y, cw, "血条缩放比例", _hpScale, 0.5f, 2.0f, "F2");
                y = DrawSliderRow(lx, y, cw, "头顶垂直高度偏移", _hpYOffset, 0.0f, 1.5f, "F2");
            }
            else if (_menuTab == 2)
            {
                y = DrawToggleRow(lx, y, cw, "启用右上角像素地形雷达图", _mapEnabled, null);
                y = DrawToggleRow(lx, y, cw, "战争迷雾模式 (关闭=全图地形)", _mapFogOfWar, v => { _terrainDirty = true; });
                y = DrawToggleRow(lx, y, cw, "显示敌人(红) / 飞行怪(蓝) / Boss(紫)", _mapShowEnemies, null);
                y = DrawToggleRow(lx, y, cw, "显示采集物：植物(绿) / 矿石(青) / 虫穴(黄)", _mapShowResources, null);
                y = DrawToggleRow(lx, y, cw, "显示宝箱 / 任务目标 / NPC / 掉落物", _mapShowChestsLoot, null);
                y = DrawToggleRow(lx, y, cw, "启用动态脉冲光环与雷达扫描特效", _mapDynamicFX, null);
                y += 4f;
                y = DrawSliderRow(lx, y, cw, "雷达图宽度 (px)", _mapWidth, 240f, 460f, "F0");
                y = DrawSliderRow(lx, y, cw, "雷达图高度 (px)", _mapHeight, 120f, 320f, "F0");
                y = DrawSliderRow(lx, y, cw, "右侧边距 / 顶部边距", _mapMarginR, 4f, 80f, "F0");
            }
            else if (_menuTab == 3)
            {
                y = DrawToggleRow(lx, y, cw, "启用背包/仓库一键整理", _sortEnabled, null);
                y = DrawToggleRow(lx, y, cw, "整理背包时保护 1-6 号快捷栏", _sortProtectHotbar, null);
                y = DrawToggleRow(lx, y, cw, "整理仓库时跨页合并全部已解锁页", _sortAllStoragePages, null);
                y = DrawToggleRow(lx, y, cw, "徽章熔炉右侧显示「一键全兑换」按钮", _emblemAutoBtnEnabled, null);
                y = DrawToggleRow(lx, y, cw, "一键熔铸包含 1-6 号快捷栏战利品", _emblemIncludeHotbar, null);
                y = DrawToggleRow(lx, y, cw, "装备品级中文抬头与发光标识 (普通/精良/史诗/传说)", _tierBadgeEnabled, null);
                y = DrawToggleRow(lx, y, cw, "合成列表悬停显示中文属性预览框", _recipeTooltipEnabled, null);
                y = DrawToggleRow(lx, y, cw, "野外Boss刷出改为顶部无阻塞警告横幅", _bossPopupBlockEnabled, null);
                y = DrawToggleRow(lx, y, cw, "升级属性提示合并为紧凑像素卡片", _levelUpSummaryEnabled, v => { SetVanillaStatUpVisible(_cachedGS, !v); });
                y = DrawToggleRow(lx, y, cw, "合成台联动仓库 & 仓库「一键存同类入库」", _quickStorageBarEnabled, null);
                y = DrawToggleRow(lx, y, cw, "创建角色界面显示六维属性中文说明", _charCreateGuideEnabled, null);
                y += 4f;

                GUI.Label(new Rect(lx, y, 130, 26), "物品归类排序方式：", _labelStyle);
                string[] modeNames = new string[] { "分类(装备优先)", "分类(材料优先)", "按物品ID", "按数量降序" };
                int curMode = Mathf.Clamp(_sortMode.Value, 0, modeNames.Length - 1);
                if (GUI.Button(new Rect(lx + 135, y, cw - 135, 26), modeNames[curMode] + "  [点击切换]", _btnStyle))
                    _sortMode.Value = (curMode + 1) % modeNames.Length;
                y += 42f;

                GUI.Label(new Rect(lx, y, cw, 22), "提示：打开仓库时按整理键整理仓库，其他时候按整理键整理背包。", _titleStyle);
                y += 28f;
                if (GUI.Button(new Rect(lx, y, (cw - 10f) * 0.5f, 30), "立即整理背包", _btnActiveStyle))
                    SortInventory(FindObjectOfType<GameScript>());
                if (GUI.Button(new Rect(lx + (cw + 10f) * 0.5f, y, (cw - 10f) * 0.5f, 30), "立即整理仓库", _btnActiveStyle))
                    SortStorage(FindObjectOfType<GameScript>());
                y += 36f;
                if (GUI.Button(new Rect(lx, y, cw, 26), "修复粉色/紫色异常物品 (还原之前误熔铸的格子)", _btnStyle))
                    RepairInvalidEmblems(FindObjectOfType<GameScript>(), false);
            }

            GUI.Label(new Rect(14, h - 22, w - 28, 18), "所有修改自动保存到 BepInEx/config/com.antigravity.roguelands.qol.cfg", _titleStyle);
            GUI.DragWindow(new Rect(0, 0, w - 65, 34));
        }

        private float DrawToggleRow(float x, float y, float w, string label, ConfigEntry<bool> entry, Action<bool> onChanged)
        {
            GUI.Label(new Rect(x, y, w - 95, 24), label, _labelStyle);
            bool cur = entry.Value;
            if (GUI.Button(new Rect(x + w - 88, y, 88, 22), cur ? "已开启" : "已关闭", cur ? _btnActiveStyle : _btnStyle))
            {
                entry.Value = !cur;
                if (onChanged != null) onChanged(entry.Value);
            }
            return y + 28f;
        }

        private float DrawSliderRow(float x, float y, float w, string label, ConfigEntry<float> entry, float min, float max, string fmt)
        {
            DrawShadowLabel(new Rect(x, y, 165, 22), label + ": " + entry.Value.ToString(fmt), _labelStyle);
            float nv = GUI.HorizontalSlider(new Rect(x + 170, y + 5, w - 170, 16), entry.Value, min, max, _sliderTrackStyle, _sliderThumbStyle);
            if (Mathf.Abs(nv - entry.Value) > 0.001f) entry.Value = nv;
            return y + 26f;
        }

        private float DrawKeybindRow(float x, float y, float w, string label, string id, ConfigEntry<KeyCode> entry)
        {
            GUI.Label(new Rect(x, y, w - 155, 26), label, _labelStyle);
            bool waiting = (_rebindingKey == id);
            if (GUI.Button(new Rect(x + w - 150, y, 150, 26), waiting ? "请按键... (ESC取消)" : entry.Value.ToString(), waiting ? _btnActiveStyle : _btnStyle))
                _rebindingKey = waiting ? null : id;
            return y + 34f;
        }

        private void HandleKeyRebind()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { _rebindingKey = null; return; }
            foreach (KeyCode kc in Enum.GetValues(typeof(KeyCode)))
            {
                if (kc == KeyCode.None || kc == KeyCode.Mouse0 || kc == KeyCode.Mouse1) continue;
                if (Input.GetKeyDown(kc))
                {
                    if (_rebindingKey == "OpenSettingsMenu") _keyMenu.Value = kc;
                    else if (_rebindingKey == "ToggleEnemyHP") _keyToggleHP.Value = kc;
                    else if (_rebindingKey == "ToggleMinimap") _keyToggleMap.Value = kc;
                    else if (_rebindingKey == "ToggleMinimapFog") _keyToggleFog.Value = kc;
                    else if (_rebindingKey == "SortInventoryOrStorage") _keySort.Value = kc;
                    _rebindingKey = null;
                    ShowToast("快捷键已更新为: " + kc.ToString());
                    break;
                }
            }
        }

        // =========================================================================
        // MODULE 4: GEAR TIER BADGES (普通/精良/史诗/传说) & RECIPE HOVER TOOLTIP
        // =========================================================================
        private static string TranslateViaZH(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            if (!_zhLookupTried)
            {
                _zhLookupTried = true;
                try
                {
                    foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
                    {
                        Type t = asm.GetType("RoguelandsZH.RoguelandsZHPlugin");
                        if (t != null)
                        {
                            _miZhTranslate = t.GetMethod("Translate", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                            break;
                        }
                    }
                }
                catch { }
            }
            if (_miZhTranslate != null)
            {
                try
                {
                    string res = _miZhTranslate.Invoke(null, new object[] { text }) as string;
                    if (!string.IsNullOrEmpty(res)) return res;
                }
                catch { }
            }
            return text;
        }

        private static Color GetTierColor(int tier, float time)
        {
            switch (tier)
            {
                case 1: return new Color(0.26f, 0.85f, 1.0f, 1f); // 精良 霓虹青蓝
                case 2: return new Color(0.88f, 0.42f, 1.0f, 1f); // 史诗 亮紫
                case 3:
                    // 传说 动态鎏金呼吸流光
                    float s = 0.5f + 0.5f * Mathf.Sin(time * 5.0f);
                    return Color.Lerp(new Color(1.0f, 0.72f, 0.14f, 1f), new Color(1.0f, 0.96f, 0.45f, 1f), s);
                default: return new Color(0.92f, 0.95f, 0.98f, 1f); // 普通 纯白
            }
        }

        private static string GetTierBadge(int tier)
        {
            switch (tier)
            {
                case 1: return "【精良】";
                case 2: return "【史诗】";
                case 3: return "★【传说】";
                default: return "【普通】";
            }
        }

        private void UpdateHoveredGearTierBadge()
        {
            if (_cachedGS == null || _cachedGS.hoverItem == null || !_cachedGS.hoverItem.activeInHierarchy || _cachedGS.itemName == null)
            {
                _hoveredTier = -1;
                _lastDecoratedItemText = "";
                return;
            }

            // Detect if hovered item is gear (gear tooltips display "Lv." in itemLevel!)
            bool isGear = _cachedGS.itemLevel != null &&
                          _cachedGS.itemLevel.gameObject.activeInHierarchy &&
                          !string.IsNullOrEmpty(_cachedGS.itemLevel.text) &&
                          _cachedGS.itemLevel.text.IndexOf("Lv", StringComparison.OrdinalIgnoreCase) >= 0;

            if (!isGear)
            {
                _hoveredTier = -1;
                return;
            }

            string curName = _cachedGS.itemName.text ?? "";
            if (curName != _lastDecoratedItemText)
            {
                // Determine tier from GameScript's native itemName color (white=0, cyan=1, magenta=2, yellow=3)
                Color c = _cachedGS.itemName.color;
                int tier = 0;
                if (c.r > 0.85f && c.g > 0.80f && c.b < 0.35f) tier = 3;      // Yellow -> Legendary
                else if (c.r > 0.75f && c.g < 0.45f && c.b > 0.75f) tier = 2; // Magenta -> Epic
                else if (c.r < 0.35f && c.g > 0.75f && c.b > 0.75f) tier = 1; // Cyan -> Rare
                else tier = 0;                                                // White -> Common

                _hoveredTier = tier;

                if (!curName.StartsWith("【") && !curName.StartsWith("★【"))
                {
                    string decorated = GetTierBadge(tier) + curName;
                    _cachedGS.itemName.text = decorated;
                    _lastDecoratedItemText = _cachedGS.itemName.text;
                }
                else
                {
                    _lastDecoratedItemText = curName;
                }
            }

            // Apply vibrant tier color (with live shimmer for Legendary!)
            if (_hoveredTier >= 0)
            {
                _cachedGS.itemName.color = GetTierColor(_hoveredTier, Time.unscaledTime);
            }
        }

        private void DrawHoveredTierAccentBar()
        {
            if (_hoveredTier < 0 || _cachedGS == null || _cachedGS.hoverItem == null || !_cachedGS.hoverItem.activeInHierarchy)
                return;

            Camera cam = FindCameraForUI(_cachedGS.hoverItem);
            if (cam == null) return;

            Renderer bgRend = _cachedGS.hoverItem.GetComponent<Renderer>();
            if (bgRend == null) return;

            Bounds b = bgRend.bounds;
            Vector3 tl = cam.WorldToScreenPoint(new Vector3(b.min.x, b.max.y, b.center.z));
            Vector3 br = cam.WorldToScreenPoint(new Vector3(b.max.x, b.min.y, b.center.z));
            if (tl.z <= 0f) return;

            float sx = Mathf.Min(tl.x, br.x);
            float sw = Mathf.Abs(br.x - tl.x);
            float sy = Screen.height - Mathf.Max(tl.y, br.y);
            float sh = Mathf.Abs(tl.y - br.y);
            if (sw < 20f || sw > Screen.width * 0.8f) return;

            float now = Time.unscaledTime;
            Color col = GetTierColor(_hoveredTier, now);
            float barH = (_hoveredTier == 3) ? 4f : (_hoveredTier == 2 ? 3.5f : 2.5f);

            // Top rarity accent bar on the tooltip box
            DrawRect(new Rect(sx, sy - barH, sw, barH), col);

            // For Epic (2) & Legendary (3), also draw subtle glowing side borders & shimmer sweep!
            if (_hoveredTier >= 2)
            {
                Color sideCol = new Color(col.r, col.g, col.b, _hoveredTier == 3 ? 0.75f : 0.45f);
                DrawRect(new Rect(sx - 2f, sy - barH, 2f, sh + barH), sideCol);
                DrawRect(new Rect(sx + sw, sy - barH, 2f, sh + barH), sideCol);
                DrawRect(new Rect(sx - 2f, sy + sh, sw + 4f, 2f), sideCol);

                // Shimmer highlight traveling across top bar
                float sweep = (now * 0.9f) % 1.0f;
                float glowW = sw * 0.28f;
                float glowX = sx + sweep * (sw - glowW);
                DrawRect(new Rect(glowX, sy - barH, glowW, barH), new Color(1f, 1f, 1f, 0.72f));
            }
        }

        private void DrawRecipeHoverTooltip()
        {
            if (_cachedGS == null || _cachedGS.menuRecipe == null || !_cachedGS.menuRecipe.activeInHierarchy)
                return;
            if (_cachedGS.recipeLock == null || MiGsGetRecipeItem == null) return;

            Camera cam = FindCameraForUI(_cachedGS.menuRecipe);
            if (cam == null) return;

            Vector2 mouseGui = Event.current.mousePosition;
            int hoveredSlot = -1;
            int count = Mathf.Min(12, _cachedGS.recipeLock.Length);

            for (int i = 0; i < count; i++)
            {
                GameObject slotObj = _cachedGS.recipeLock[i];
                if (slotObj == null) continue;
                Vector3 sp = cam.WorldToScreenPoint(slotObj.transform.position);
                if (sp.z <= 0f) continue;
                float gx = sp.x;
                float gy = Screen.height - sp.y;
                // Recipe icon hit radius (~26px)
                if (Mathf.Abs(mouseGui.x - gx) <= 26f && Mathf.Abs(mouseGui.y - gy) <= 26f)
                {
                    hoveredSlot = i;
                    break;
                }
            }

            if (hoveredSlot < 0) return;

            int curPage = FiGsCurRecipePage != null ? (int)FiGsCurRecipePage.GetValue(_cachedGS) : 0;
            Item item = null;
            try { item = MiGsGetRecipeItem.Invoke(_cachedGS, new object[] { curPage, hoveredSlot }) as Item; }
            catch { return; }

            if (item == null || item.id <= 0) return;

            string rawName = MiGsGetItemName != null ? (MiGsGetItemName.Invoke(_cachedGS, new object[] { item.id }) as string ?? "") : "";
            string rawDesc = MiGsGetItemDesc != null ? (MiGsGetItemDesc.Invoke(_cachedGS, new object[] { item.id }) as string ?? "") : "";
            string zhName = TranslateViaZH(rawName);
            string zhDesc = TranslateViaZH(rawDesc);

            bool isGear = (item.id >= 300 && item.id < 2000);
            int[] baseStats = null;
            if (isGear && MiGsGetGearBaseStats != null)
            {
                try { baseStats = MiGsGetGearBaseStats.Invoke(_cachedGS, new object[] { item.id }) as int[]; }
                catch { }
            }

            bool isLocked = _cachedGS.recipeLock[hoveredSlot].activeInHierarchy;

            // Build stat lines
            string[] statNames = new string[] { "体力", "力量", "敏捷", "科技", "魔力", "信仰" };
            var statParts = new List<string>();
            if (baseStats != null && baseStats.Length >= 6)
            {
                for (int s = 0; s < 6; s++)
                {
                    if (baseStats[s] > 0) statParts.Add(statNames[s] + " +" + baseStats[s]);
                }
            }

            // Auto-adaptive tooltip dimensions using exact GUIStyle metrics (zero clipping!)
            GUIStyle wrapStyle = new GUIStyle(_labelStyle);
            wrapStyle.wordWrap = true;
            wrapStyle.alignment = TextAnchor.UpperLeft;

            string prefix = isGear ? "【合成预览】" : "【配方产物】";
            string titleText = prefix + zhName;
            string tierText = "品级加成：普通+0 / 精良+3 / 史诗+6 / 传说+9";
            string statText = statParts.Count > 0 ? ("基础属性：" + string.Join("  ", statParts.ToArray())) : "";
            string lockTxt = isLocked ? "状态：未解锁配方" : "状态：已解锁配方";

            float titleW = _headerStyle.CalcSize(new GUIContent(titleText)).x + 24f;
            float tierW = isGear ? (_titleStyle.CalcSize(new GUIContent(tierText)).x + 24f) : 0f;
            float statW = statParts.Count > 0 ? (wrapStyle.CalcSize(new GUIContent(statText)).x + 36f) : 0f;
            float tipW = Mathf.Clamp(Mathf.Max(268f, Mathf.Max(titleW, Mathf.Max(tierW, statW))), 268f, 360f);

            float innerW = tipW - 22f;
            float titleH = Mathf.Max(22f, _headerStyle.CalcHeight(new GUIContent(titleText), innerW));
            float tierH = isGear ? Mathf.Max(18f, _titleStyle.CalcHeight(new GUIContent(tierText), innerW)) : 0f;
            float statTextH = statParts.Count > 0 ? Mathf.Max(18f, wrapStyle.CalcHeight(new GUIContent(statText), tipW - 30f)) : 0f;
            float statBoxH = statParts.Count > 0 ? (statTextH + 12f) : 0f;
            float descH = !string.IsNullOrEmpty(zhDesc) ? Mathf.Max(18f, wrapStyle.CalcHeight(new GUIContent(zhDesc), innerW)) : 0f;
            float footH = 20f;

            float tipH = 12f + titleH + 6f
                + (isGear ? (tierH + 6f) : 0f)
                + (statParts.Count > 0 ? (statBoxH + 8f) : 0f)
                + (!string.IsNullOrEmpty(zhDesc) ? (descH + 8f) : 0f)
                + footH + 10f;

            float tx = mouseGui.x + 20f;
            float ty = mouseGui.y - 10f;
            if (tx + tipW > Screen.width - 8f) tx = mouseGui.x - tipW - 14f;
            if (tx < 8f) tx = 8f;
            if (ty + tipH > Screen.height - 8f) ty = Screen.height - tipH - 8f;
            if (ty < 8f) ty = 8f;

            Color accent = isGear ? new Color(0.35f, 0.85f, 1.0f, 1f) : new Color(0.55f, 0.90f, 0.45f, 1f);
            DrawPixelPanel(new Rect(tx, ty, tipW, tipH), _pxPanelTex);
            DrawRect(new Rect(tx + 4, ty + 3, tipW - 8, 3f), accent);

            float cy = ty + 12f;
            DrawShadowLabel(new Rect(tx + 11, cy, innerW, titleH), titleText, _headerStyle);
            cy += titleH + 6f;

            if (isGear)
            {
                DrawShadowLabel(new Rect(tx + 11, cy, innerW, tierH), tierText, _titleStyle);
                cy += tierH + 6f;
            }

            if (statParts.Count > 0)
            {
                DrawPixelPanel(new Rect(tx + 8, cy, tipW - 16, statBoxH), _pxPanelHeaderTex);
                DrawShadowLabel(new Rect(tx + 15, cy + 6f, tipW - 30, statTextH + 2f), statText, wrapStyle);
                cy += statBoxH + 8f;
            }

            if (!string.IsNullOrEmpty(zhDesc))
            {
                DrawShadowLabel(new Rect(tx + 11, cy, innerW, descH + 2f), zhDesc, wrapStyle);
                cy += descH + 8f;
            }

            // Footer status
            GUIStyle footStyle = new GUIStyle(_titleStyle);
            footStyle.normal.textColor = isLocked ? new Color(1.0f, 0.45f, 0.40f, 1f) : new Color(0.40f, 1.0f, 0.55f, 1f);
            DrawShadowLabel(new Rect(tx + 11, ty + tipH - footH - 8f, innerW, footH), lockTxt, footStyle);
        }

        // =========================================================================
        // MODULE 5: NON-BLOCKING BOSS ALERT, QUICK STORAGE/STACK, CHAR STAT GUIDE
        // =========================================================================
        private void CheckAndConvertBossPopup()
        {
            // Only intercept auto-triggered Boss / Lenny combat alerts inside a dungeon.
            // Normal NPC conversations (e.g. Ringabolt, Quest NPCs) use curA in 0..24 and set GameScript.talking = true,
            // whereas Boss/EPICTEXT alerts use EnterTalking2() (talking == false) and curA >= 99 (99..103).
            if (!GameScript.inInstance) return;
            if (_cachedGS.menuTalking == null || !_cachedGS.menuTalking.activeInHierarchy) return;
            if (GameScript.talking) return;

            int curA = FiGsCurA != null ? (int)FiGsCurA.GetValue(_cachedGS) : 0;
            if (curA < 99) return;

            // Extract message text from the boss alert popup before dismissing it
            string extracted = "";
            TextMesh[] tms = _cachedGS.menuTalking.GetComponentsInChildren<TextMesh>(false);
            for (int i = 0; i < tms.Length; i++)
            {
                if (tms[i] == null || string.IsNullOrEmpty(tms[i].text)) continue;
                string t = tms[i].text.Trim();
                if (t.Length > extracted.Length) extracted = t;
            }
            if (string.IsNullOrEmpty(extracted) || extracted == "Lenny" || extracted == "莱尼")
                extracted = "Boss 警报：强敌 / Boss 已在附近出现！";
            else
                extracted = "Boss 警报：" + TranslateViaZH(extracted).Replace("\n", " ");

            // Dismiss EnterTalking2 popup cleanly without touching player camera/talking state
            _cachedGS.menuTalking.SetActive(false);

            _bossBannerText = extracted;
            _bossBannerTimer = 5.0f;
        }

        private void SetVanillaStatUpVisible(GameScript gs, bool visible)
        {
            if (gs == null || gs.statUp == null) return;
            for (int i = 0; i < gs.statUp.Length; i++)
            {
                GameObject go = gs.statUp[i];
                if (go == null) continue;
                Renderer[] rends = go.GetComponentsInChildren<Renderer>(true);
                for (int r = 0; r < rends.Length; r++)
                {
                    if (rends[r] != null) rends[r].enabled = visible;
                }
            }
            _vanillaStatUpHidden = !visible;
        }

        private void UpdateLevelUpSummary()
        {
            if (_cachedGS == null)
            {
                _lastPlayerLevel = -1;
                _vanillaStatUpHidden = false;
                return;
            }

            if (_levelUpSummaryEnabled.Value && !_vanillaStatUpHidden)
                SetVanillaStatUpVisible(_cachedGS, false);
            else if (!_levelUpSummaryEnabled.Value && _vanillaStatUpHidden)
                SetVanillaStatUpVisible(_cachedGS, true);

            if (!_levelUpSummaryEnabled.Value) return;

            int curLv = GameScript.playerLevel;
            int[] baseStats = GameScript.playerBaseStat;
            if (curLv <= 0 || baseStats == null || baseStats.Length < 6) return;

            if (_lastPlayerLevel < 0 || curLv < _lastPlayerLevel)
            {
                _lastPlayerLevel = curLv;
                for (int i = 0; i < 6; i++) _lastBaseStats[i] = baseStats[i];
                return;
            }

            if (curLv > _lastPlayerLevel)
            {
                if (_levelUpCardTimer <= 0f)
                {
                    for (int i = 0; i < 6; i++) _levelUpGains[i] = 0;
                }
                _levelUpNewLevel = curLv;
                _levelUpCardTimer = 4.6f;
                _lastPlayerLevel = curLv;
            }

            bool anyGain = false;
            for (int i = 0; i < 6; i++)
            {
                int delta = baseStats[i] - _lastBaseStats[i];
                if (delta > 0 && _levelUpCardTimer > 0f)
                {
                    _levelUpGains[i] += delta;
                    anyGain = true;
                }
                _lastBaseStats[i] = baseStats[i];
            }
            if (anyGain) _levelUpCardTimer = Mathf.Max(_levelUpCardTimer, 4.2f);
        }

        private void DrawLevelUpSummaryCard()
        {
            string[] statNames = new string[] { "体力", "力量", "敏捷", "科技", "魔力", "信仰" };
            Color[] statColors = new Color[]
            {
                new Color(1.00f, 0.44f, 0.48f, 1f), // 体力 VIT
                new Color(0.38f, 0.92f, 0.44f, 1f), // 力量 STR
                new Color(0.32f, 0.84f, 1.00f, 1f), // 敏捷 DEX
                new Color(1.00f, 0.68f, 0.30f, 1f), // 科技 TEC
                new Color(1.00f, 0.90f, 0.38f, 1f), // 魔力 MAG
                new Color(0.82f, 0.50f, 1.00f, 1f)  // 信仰 FTH
            };

            var gainedIndices = new List<int>(6);
            for (int i = 0; i < 6; i++)
            {
                if (_levelUpGains[i] > 0) gainedIndices.Add(i);
            }

            int rows = gainedIndices.Count > 0 ? ((gainedIndices.Count + 1) / 2) : 1;
            float cw = 216f;
            float headerH = 26f;
            float rowH = 22f;
            float ch = headerH + rows * rowH + 12f;

            // Place neatly right below the minimap when minimap is visible, otherwise top-right
            bool mapVisible = _mapEnabled.Value && GameScript.inInstance && _rooms.Count > 0;
            float cx = Screen.width - cw - _mapMarginR.Value;
            float cy = mapVisible ? (_mapMarginT.Value + 20f + _mapHeight.Value + 18f + 12f) : 64f;

            float alpha = Mathf.Clamp01(_levelUpCardTimer * 1.4f);
            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);

            DrawPixelPanel(new Rect(cx, cy, cw, ch), _pxPanelTex);
            DrawPixelPanel(new Rect(cx + 3, cy + 3, cw - 6, headerH), _pxPanelHeaderTex);
            DrawRect(new Rect(cx + 4, cy + 3, cw - 8, 2.5f), new Color(1.0f, 0.86f, 0.24f, alpha));

            GUIStyle lvTitleStyle = new GUIStyle(_headerStyle);
            lvTitleStyle.alignment = TextAnchor.MiddleCenter;
            lvTitleStyle.normal.textColor = new Color(1.0f, 0.92f, 0.36f, 1f);
            DrawShadowLabel(new Rect(cx + 6, cy + 3, cw - 12, headerH),
                string.Format("★ 升级！Lv.{0} ★", _levelUpNewLevel), lvTitleStyle);

            float bodyY = cy + headerH + 6f;
            if (gainedIndices.Count == 0)
            {
                GUIStyle subStyle = new GUIStyle(_labelStyle);
                subStyle.alignment = TextAnchor.MiddleCenter;
                DrawShadowLabel(new Rect(cx + 8, bodyY, cw - 16, rowH), "生命 / 能量 / 魔力已回复", subStyle);
            }
            else
            {
                float colW = (cw - 20f) * 0.5f;
                for (int k = 0; k < gainedIndices.Count; k++)
                {
                    int idx = gainedIndices[k];
                    int col = k % 2;
                    int row = k / 2;
                    float sx = cx + 10f + col * colW;
                    float sy = bodyY + row * rowH;

                    GUIStyle stStyle = new GUIStyle(_headerStyle);
                    stStyle.fontSize = 12;
                    stStyle.alignment = TextAnchor.MiddleCenter;
                    stStyle.normal.textColor = statColors[idx];
                    DrawShadowLabel(new Rect(sx, sy, colW, rowH),
                        string.Format("{0} +{1}", statNames[idx], _levelUpGains[idx]), stStyle);
                }
            }

            GUI.color = prev;
        }

        private void DrawBossAlertBanner()
        {
            float alpha = Mathf.Clamp01(_bossBannerTimer * 1.2f);
            float bw = Mathf.Min(Screen.width - 40f, 640f);
            float bh = 42f;
            float bx = (Screen.width - bw) * 0.5f;
            float by = 58f;

            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            DrawPixelPanel(new Rect(bx, by, bw, bh), _pxPanelAlertTex);
            if (_pxIconSkull != null)
            {
                GUI.DrawTexture(new Rect(bx + 12, by + 11, 20, 18), _pxIconSkull, ScaleMode.StretchToFill, true);
                GUI.DrawTexture(new Rect(bx + bw - 32, by + 11, 20, 18), _pxIconSkull, ScaleMode.StretchToFill, true);
            }
            DrawShadowLabel(new Rect(bx + 36, by, bw - 72, bh), _bossBannerText, _toastStyle);
            GUI.color = prev;
        }

        private void DrawQuickStorageBar()
        {
            if (_cachedGS == null || GameScript.inInstance) return;

            bool storageOpen = _cachedGS.menuStorage != null && _cachedGS.menuStorage.activeInHierarchy;
            bool craftOpen = (_cachedGS.menuCraft != null && _cachedGS.menuCraft.activeInHierarchy) ||
                             (_cachedGS.menuEmblemForge != null && _cachedGS.menuEmblemForge.activeInHierarchy);

            if (!storageOpen && !craftOpen) return;

            if (storageOpen)
            {
                float bw = 186f, bh = 26f;
                float panelH = 236f;
                float x = Screen.width - bw - 18f;
                float topY = Screen.height - panelH - 28f;

                DrawPixelPanel(new Rect(x - 8, topY - 8, bw + 16, panelH + 16), _pxPanelTex);

                float cy = topY;
                if (GUI.Button(new Rect(x, cy, bw, bh), "一键存同类入库", _btnActiveStyle))
                    QuickStackToStorage(_cachedGS);
                cy += bh + 5f;

                if (GUI.Button(new Rect(x, cy, bw, bh), "整理当前仓库页", _btnStyle))
                    SortStorage(_cachedGS);
                cy += bh + 8f;

                // Divider + Auto-Salvage section
                DrawRect(new Rect(x, cy, bw, 1.5f), new Color(0.35f, 0.72f, 0.92f, 0.50f));
                cy += 5f;
                DrawShadowLabel(new Rect(x, cy, bw, 20f), "⚙ 一键装备分解 (换废金属)", _headerStyle);
                cy += 22f;

                string[] tierLabels = new string[] { "品级: 仅普通白装", "品级: 白装 + 精良", "品级: 白/蓝/史诗" };
                int tMode = Mathf.Clamp(_salvageMaxTier.Value, 0, tierLabels.Length - 1);
                if (GUI.Button(new Rect(x, cy, bw, bh), tierLabels[tMode], _btnStyle))
                    _salvageMaxTier.Value = (tMode + 1) % tierLabels.Length;
                cy += bh + 4f;

                string[] typeLabels = new string[] { "类型: 全部装备", "类型: 仅武器", "类型: 仅防具(头/甲/盾)", "类型: 仅戒指", "类型: 仅无人机", "类型: 装备 + 无人机" };
                int tyMode = Mathf.Clamp(_salvageTypeFilter.Value, 0, typeLabels.Length - 1);
                if (GUI.Button(new Rect(x, cy, bw, bh), typeLabels[tyMode], _btnStyle))
                    _salvageTypeFilter.Value = (tyMode + 1) % typeLabels.Length;
                cy += bh + 6f;

                int invCount = CountSalvageableInventory(_cachedGS);
                int stCount = CountSalvageableCurrentStoragePage(_cachedGS);

                if (GUI.Button(new Rect(x, cy, bw, bh), string.Format("一键分解背包 ({0}件)", invCount), invCount > 0 ? _btnActiveStyle : _btnStyle))
                    SalvageInventory(_cachedGS);
                cy += bh + 4f;

                if (GUI.Button(new Rect(x, cy, bw, bh), string.Format("分解当前仓库页 ({0}件)", stCount), stCount > 0 ? _btnActiveStyle : _btnStyle))
                    SalvageCurrentStoragePage(_cachedGS);
            }
            else if (craftOpen)
            {
                float bw = 150f, bh = 28f;
                float x = Screen.width - bw - 18f;
                float y = Screen.height - bh - 56f;
                DrawPixelPanel(new Rect(x - 6, y - 6, bw + 12, bh + 12), _pxPanelTex);
                if (GUI.Button(new Rect(x, y, bw, bh), "联动打开飞船仓库", _btnActiveStyle))
                {
                    if (MiGsStorage != null) { try { MiGsStorage.Invoke(_cachedGS, null); } catch { } }
                }
            }
        }

        private bool MatchesSalvageFilter(Item it)
        {
            if (it == null || it.id < 300 || it.id >= 2000 || it.q <= 0) return false;
            int maxTier = Mathf.Clamp(_salvageMaxTier.Value, 0, 2); // Always protect Legendary (tier >= 3)
            if (it.tier > maxTier) return false;

            int id = it.id;
            int filter = Mathf.Clamp(_salvageTypeFilter.Value, 0, 5);
            switch (filter)
            {
                case 0: return id >= 300 && id < 1000;          // 全部装备（不含无人机）
                case 1: return id >= 300 && id < 600;           // 仅武器
                case 2: return id >= 600 && id < 900;           // 仅防具（盾/头/甲）
                case 3: return id >= 900 && id < 1000;          // 仅戒指
                case 4: return id >= 1000 && id < 2000;         // 仅无人机
                case 5: return id >= 300 && id < 2000;          // 装备 + 无人机
                default: return false;
            }
        }

        private int CountSalvageableInventory(GameScript gs)
        {
            if (gs == null || FiGsInventory == null) return 0;
            Item[] inv = (Item[])FiGsInventory.GetValue(gs);
            if (inv == null || inv.Length < 36) return 0;
            int count = 0;
            // Always protect hotbar 0..5 and equipped slots 36..44
            for (int i = 6; i < 36; i++)
                if (MatchesSalvageFilter(inv[i])) count++;
            return count;
        }

        private int CountSalvageableCurrentStoragePage(GameScript gs)
        {
            if (gs == null || FiGsStorage == null) return 0;
            Item[] storage = (Item[])FiGsStorage.GetValue(gs);
            if (storage == null || storage.Length < 30) return 0;
            int curPage = FiGsCurStoragePage != null ? (int)FiGsCurStoragePage.GetValue(gs) : 0;
            int start = curPage * 30;
            int end = Mathf.Min(start + 30, storage.Length);
            int count = 0;
            for (int i = start; i < end; i++)
                if (MatchesSalvageFilter(storage[i])) count++;
            return count;
        }

        private int SalvageItemRange(GameScript gs, Item[] arr, int start, int end, out int totalScrap)
        {
            totalScrap = 0;
            int salvaged = 0;
            int firstFreedSlot = -1;
            const int ScrapMetalId = 52;
            const int MaxStack = 9999;

            for (int i = start; i < end; i++)
            {
                Item it = arr[i];
                if (!MatchesSalvageFilter(it)) continue;
                int worth = 20;
                if (MiGsGetItemWorth != null)
                {
                    try { worth = (int)MiGsGetItemWorth.Invoke(gs, new object[] { it.id }); }
                    catch { worth = 20; }
                }
                if (worth <= 0) worth = 20;
                totalScrap += worth * Mathf.Max(1, it.q);
                arr[i] = new Item(0, 0, 0, 0, 0, new int[3], new int[3]);
                if (firstFreedSlot < 0) firstFreedSlot = i;
                salvaged++;
            }

            if (salvaged == 0 || totalScrap <= 0) return salvaged;

            // Merge Scrap Metal (ID 52) into existing stacks first, then empty slots
            int rem = totalScrap;
            for (int i = start; i < end && rem > 0; i++)
            {
                Item st = arr[i];
                if (st != null && st.id == ScrapMetalId && st.q > 0 && st.q < MaxStack)
                {
                    int add = Mathf.Min(MaxStack - st.q, rem);
                    st.q += add;
                    rem -= add;
                }
            }
            for (int i = start; i < end && rem > 0; i++)
            {
                if (arr[i] == null || arr[i].id <= 0 || arr[i].q <= 0)
                {
                    int add = Mathf.Min(MaxStack, rem);
                    arr[i] = new Item(ScrapMetalId, add, 0, 0, 0, new int[3], new int[3]);
                    rem -= add;
                }
            }
            if (rem > 0 && firstFreedSlot >= 0)
                arr[firstFreedSlot] = new Item(ScrapMetalId, Mathf.Min(MaxStack, rem), 0, 0, 0, new int[3], new int[3]);

            return salvaged;
        }

        private void SalvageInventory(GameScript gs)
        {
            if (gs == null || FiGsInventory == null) return;
            Item[] inv = (Item[])FiGsInventory.GetValue(gs);
            if (inv == null || inv.Length < 36) return;

            int scrap;
            int count = SalvageItemRange(gs, inv, 6, 36, out scrap);
            if (count > 0)
            {
                if (MiGsRefreshInventory != null)
                {
                    IEnumerator co = MiGsRefreshInventory.Invoke(gs, null) as IEnumerator;
                    if (co != null) gs.StartCoroutine(co);
                }
                PlayClickSound(gs);
                ShowToast(string.Format("已分解背包 {0} 件装备 → 获得 {1} 个废金属！", count, scrap));
            }
            else
            {
                ShowToast("背包里没有符合当前筛选条件的装备（快捷栏与已穿戴装备受保护）");
            }
        }

        private void SalvageCurrentStoragePage(GameScript gs)
        {
            if (gs == null || FiGsStorage == null) return;
            Item[] storage = (Item[])FiGsStorage.GetValue(gs);
            if (storage == null || storage.Length < 30) return;

            int curPage = FiGsCurStoragePage != null ? (int)FiGsCurStoragePage.GetValue(gs) : 0;
            int start = curPage * 30;
            int end = Mathf.Min(start + 30, storage.Length);

            int scrap;
            int count = SalvageItemRange(gs, storage, start, end, out scrap);
            if (count > 0)
            {
                if (MiGsRefreshStoragePage != null)
                {
                    IEnumerator co = MiGsRefreshStoragePage.Invoke(gs, new object[] { curPage }) as IEnumerator;
                    if (co != null) gs.StartCoroutine(co);
                }
                if (MiGsSaveStorage != null) { try { MiGsSaveStorage.Invoke(gs, null); } catch { } }
                PlayClickSound(gs);
                ShowToast(string.Format("已分解仓库第 {0} 页 {1} 件装备 → 获得 {2} 个废金属！", curPage + 1, count, scrap));
            }
            else
            {
                ShowToast(string.Format("仓库第 {0} 页没有符合当前筛选条件的装备", curPage + 1));
            }
        }

        private void QuickStackToStorage(GameScript gs)
        {
            if (gs == null || FiGsInventory == null || FiGsStorage == null) return;
            Item[] inv = (Item[])FiGsInventory.GetValue(gs);
            Item[] storage = (Item[])FiGsStorage.GetValue(gs);
            if (inv == null || storage == null || inv.Length < 36) return;

            int curPage = FiGsCurStoragePage != null ? (int)FiGsCurStoragePage.GetValue(gs) : 0;
            int storageLv = FiGsStorageLevel != null ? (int)FiGsStorageLevel.GetValue(gs) : 1;
            int maxPages = Mathf.Clamp(Mathf.Max(storageLv, curPage + 1), 1, storage.Length / 30);
            int maxStorageSlots = maxPages * 30;

            // Collect set of stackable item IDs currently present in unlocked storage pages
            var existingIds = new HashSet<int>();
            for (int s = 0; s < maxStorageSlots; s++)
            {
                Item st = storage[s];
                if (st != null && st.id > 0 && st.q > 0 && IsStackable(st))
                    existingIds.Add(st.id);
            }

            const int MaxStack = 9999;
            int startSlot = _sortProtectHotbar.Value ? 6 : 0;
            int movedStacks = 0;
            int movedItems = 0;

            for (int i = startSlot; i < 36; i++)
            {
                Item it = inv[i];
                if (it == null || it.id <= 0 || it.q <= 0 || !IsStackable(it)) continue;
                if (!existingIds.Contains(it.id)) continue;

                int rem = it.q;
                // 1. Top up existing stacks of same ID in storage
                for (int s = 0; s < maxStorageSlots && rem > 0; s++)
                {
                    Item st = storage[s];
                    if (st != null && st.id == it.id && st.q > 0 && st.q < MaxStack && IsStackable(st))
                    {
                        int add = Mathf.Min(MaxStack - st.q, rem);
                        st.q += add; rem -= add;
                    }
                }
                // 2. Overflow into empty storage slot if still remaining
                for (int s = 0; s < maxStorageSlots && rem > 0; s++)
                {
                    if (storage[s] == null || storage[s].id <= 0 || storage[s].q <= 0)
                    {
                        int add = Mathf.Min(MaxStack, rem);
                        storage[s] = new Item(it.id, add, 0, 0, 0, new int[3], new int[3]);
                        rem -= add;
                    }
                }

                int moved = it.q - rem;
                if (moved > 0)
                {
                    movedStacks++;
                    movedItems += moved;
                    if (rem <= 0) inv[i] = new Item(0, 0, 0, 0, 0, new int[3], new int[3]);
                    else it.q = rem;
                }
            }

            if (movedItems > 0)
            {
                if (MiGsRefreshInventory != null)
                {
                    IEnumerator co = MiGsRefreshInventory.Invoke(gs, null) as IEnumerator;
                    if (co != null) gs.StartCoroutine(co);
                }
                if (MiGsRefreshStoragePage != null)
                {
                    IEnumerator co2 = MiGsRefreshStoragePage.Invoke(gs, new object[] { curPage }) as IEnumerator;
                    if (co2 != null) gs.StartCoroutine(co2);
                }
                if (MiGsSaveStorage != null) { try { MiGsSaveStorage.Invoke(gs, null); } catch { } }
                PlayClickSound(gs);
                ShowToast(string.Format("一键入库完成：存入 {0} 组（共 {1} 个物品）", movedStacks, movedItems));
            }
            else
            {
                ShowToast("背包里没有与仓库匹配的同类可堆叠物品");
            }
        }

        private void DrawCharCreationStatGuide()
        {
            if (_cachedMenuu == null || _cachedMenuu.menuCreateCharacter == null || !_cachedMenuu.menuCreateCharacter.activeInHierarchy)
                return;

            float pw = 300f, ph = 212f;
            float px = Screen.width - pw - 16f;
            float py = Screen.height - ph - 16f;

            DrawPixelPanel(new Rect(px, py, pw, ph), _pxPanelTex);
            DrawPixelPanel(new Rect(px + 4, py + 4, pw - 8, 26), _pxPanelHeaderTex);
            DrawShadowLabel(new Rect(px + 12, py + 5, pw - 24, 24), "六维属性与武器倾向指南", _headerStyle);

            float y = py + 36f;
            string[] lines = new string[]
            {
                "体力 (VIT)：提升最大生命值与生存力",
                "力量 (STR)：提升近战伤害（以太剑/战斧）",
                "敏捷 (DEX)：提升远程与暴击（长枪/步枪）",
                "科技 (TEC)：提升科技武器/炮台/无人机伤害",
                "魔力 (MAG)：提升法杖/护手伤害与魔力上限",
                "信仰 (FTH)：提升治疗/护盾强度与辅助时长",
                "提示：按 F6 可随时打开 Plus 像素设置菜单"
            };
            for (int i = 0; i < lines.Length; i++)
            {
                DrawShadowLabel(new Rect(px + 12, y, pw - 24, 22), lines[i], i == lines.Length - 1 ? _titleStyle : _labelStyle);
                y += 24f;
            }
        }

        // ==================== Draw Primitives ====================
        private static void DrawOutlinedDot(float cx, float cy, float size, Color col)
        {
            DrawRect(new Rect(cx - size * 0.5f - 1f, cy - size * 0.5f - 1f, size + 2f, size + 2f), new Color(0f, 0f, 0f, 0.92f));
            DrawRect(new Rect(cx - size * 0.5f, cy - size * 0.5f, size, size), col);
        }

        private static void DrawRing(float cx, float cy, float size, Color col)
        {
            float half = size * 0.5f;
            float t = 1.5f;
            DrawRect(new Rect(cx - half, cy - half, size, t), col);
            DrawRect(new Rect(cx - half, cy + half - t, size, t), col);
            DrawRect(new Rect(cx - half, cy - half, t, size), col);
            DrawRect(new Rect(cx + half - t, cy - half, t, size), col);
        }

        private static void DrawDot(float cx, float cy, float size, Color col)
        {
            DrawRect(new Rect(cx - size * 0.5f, cy - size * 0.5f, size, size), col);
        }

        private static void DrawRect(Rect r, Color col)
        {
            Color prev = GUI.color;
            GUI.color = col;
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = prev;
        }
    }
}
