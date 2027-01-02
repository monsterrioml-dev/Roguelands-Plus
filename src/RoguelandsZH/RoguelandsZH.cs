using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RoguelandsZH
{
    [BepInPlugin("com.antigravity.roguelandszh", "Roguelands Full Chinese Localization", "1.2.0")]
    public class RoguelandsZHPlugin : BaseUnityPlugin
    {
        internal static RoguelandsZHPlugin Instance;
        internal static ManualLogSource Log;

        internal static ConfigEntry<string> FontNamesConfig;
        internal static ConfigEntry<int> DynamicFontSizeConfig;
        internal static ConfigEntry<float> FontScaleConfig;
        internal static ConfigEntry<bool> LogUntranslatedConfig;
        internal static ConfigEntry<bool> EnablePluginConfig;

        internal static Font ZhFont;
        internal static Dictionary<string, string> ExactMap = new Dictionary<string, string>(StringComparer.Ordinal);
        internal static Dictionary<string, string> LowerMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private static Dictionary<int, OrigFontInfo> _origFonts = new Dictionary<int, OrigFontInfo>();
        private static HashSet<string> _loggedUntranslated = new HashSet<string>(StringComparer.Ordinal);
        private static string _pluginDir;
        private static string _untranslatedPath;
        private static bool _inHook;
        private float _activeScanTimer;

        private struct OrigFontInfo
        {
            public float OrigCharSize;
            public int OrigEffectiveFontSize;
            public string OrigFontName;
        }

        // Precompiled regex rules for dynamic strings
        private static readonly Regex RxColorTag = new Regex(@"^(<color=[^>]+>)(.*)(</color>)$", RegexOptions.Singleline);
        private static readonly Regex RxChallengeLv = new Regex(@"^Challenge Lv\.?\s*(\d+)$", RegexOptions.IgnoreCase);
        private static readonly Regex RxAgeMinutes = new Regex(@"^Age:\s*(\d+)\s*Minutes?$", RegexOptions.IgnoreCase);
        private static readonly Regex RxDeliver = new Regex(@"^Deliver\s+(\d+)\s+(.+)$", RegexOptions.IgnoreCase);
        private static readonly Regex RxSlay = new Regex(@"^(?:Slay|Defeat|Kill)\s+(\d+)\s+(.+)$", RegexOptions.IgnoreCase);
        private static readonly Regex RxCollect = new Regex(@"^(?:Collect|Gather|Harvest|Mine)\s+(\d+)\s+(.+)$", RegexOptions.IgnoreCase);
        private static readonly Regex RxStatusPct = new Regex(@"^(BURNING|BURN|FROSTBITE|FROST|POISONED|POISON|CONFUSED|BLEEDING|STUNNED|SLOWED|SILENCED|CURSED|BLESSED)\s+(\d+%?)$", RegexOptions.IgnoreCase);
        private static readonly Regex RxStatDelta = new Regex(@"^([+-]?\d+%?)\s+(WEAPON EXP|ARMOR EXP|HELM EXP|SHIELD EXP|RING EXP|DROID EXP|Portal Uses?|HP|MP|Mana|Stamina|VIT|STR|DEX|TEC|MAG|FTH|ATK|DEF|EXP|Credits?|Gold|DMG|Damage|Crit|Speed)$", RegexOptions.IgnoreCase);
        private static readonly Regex RxStatSuffix = new Regex(@"^(VIT|STR|DEX|TEC|MAG|FTH|ATK|DEF|HP|MP|EXP|CRIT|WEAPON EXP|ARMOR EXP|HELM EXP)\s*([+-]\d+%?)$", RegexOptions.IgnoreCase);
        private static readonly Regex RxBracketStat = new Regex(@"^\[(VIT|STR|DEX|TEC|MAG|FTH|ATK|DEF|HP|MP)\s*([+-]\d+%?)\]$", RegexOptions.IgnoreCase);
        private static readonly Regex RxColonPair = new Regex(@"^([^:\n]+?)(:\s*)(.+)$");
        private static readonly Regex RxItemQtyX = new Regex(@"^(.+?)\s*x(\d+)$");
        private static readonly Regex RxItemQtyParen = new Regex(@"^(.+?)\s*\((\d+)\)$");
        private static readonly Regex RxCreditsNum = new Regex(@"^(\d+)\s+Credits?$", RegexOptions.IgnoreCase);
        private static readonly Regex RxLvPrefix = new Regex(@"^(.+?)\s+Lv\.?\s*(\d+)$", RegexOptions.IgnoreCase);
        private static readonly Regex RxTierFloor = new Regex(@"^(Tier|Floor|Stage|Wave|Level|Player|Slot|Page)\s*(\d+)$", RegexOptions.IgnoreCase);
        private static readonly Regex RxUnlockedPct = new Regex(@"^(.+?Unlocked):\s*(\d+%?)$", RegexOptions.IgnoreCase);
        private static readonly Regex RxPossessiveChips = new Regex(@"^(.+?)'s\s+Combat Chips$", RegexOptions.IgnoreCase);

        private static readonly Dictionary<string, string> StatWords = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "HP", "生命" }, { "MP", "魔力" }, { "Mana", "魔力" }, { "Stamina", "耐力" },
            { "VIT", "体力" }, { "STR", "力量" }, { "DEX", "敏捷" }, { "TEC", "科技" },
            { "MAG", "魔力" }, { "FTH", "信仰" }, { "ATK", "力量" }, { "DEF", "防御" },
            { "EXP", "经验" }, { "WEAPON EXP", "武器经验" }, { "ARMOR EXP", "护甲经验" },
            { "HELM EXP", "头盔经验" }, { "SHIELD EXP", "护盾经验" },
            { "RING EXP", "戒指经验" }, { "DROID EXP", "无人机经验" },
            { "Credit", "星币" }, { "Credits", "星币" },
            { "Portal Use", "传送门次数" }, { "Portal Uses", "传送门次数" },
            { "Gold", "金币" }, { "DMG", "伤害" }, { "Damage", "伤害" },
            { "Crit", "暴击" }, { "Speed", "速度" },
            { "BURNING", "灼烧" }, { "BURN", "灼烧" }, { "FROSTBITE", "冻伤" }, { "FROST", "冰冻" }, { "POISONED", "中毒" }, { "POISON", "中毒" },
            { "CONFUSED", "混乱" }, { "BLEEDING", "流血" }, { "STUNNED", "眩晕" },
            { "SLOWED", "减速" }, { "SILENCED", "沉默" }, { "CURSED", "诅咒" }, { "BLESSED", "祝福" }
        };

        private void Awake()
        {
            Instance = this;
            Log = Logger;

            EnablePluginConfig = Config.Bind("General", "Enabled", true, "是否启用全中文汉化");
            FontNamesConfig = Config.Bind("Font", "OSFontNames", "Microsoft YaHei,SimHei,SimSun", "Windows 系统字体优先级列表（逗号分隔）");
            DynamicFontSizeConfig = Config.Bind("Font", "DynamicFontSize", 64, "动态中文字体生成字号（推荐 48-72）");
            FontScaleConfig = Config.Bind("Font", "FontScale", 0.82f, "中文字体视觉缩放微调系数（默认 0.82 贴合原版像素框与侧边属性卡）");
            LogUntranslatedConfig = Config.Bind("Debug", "LogUntranslated", false, "是否将未翻译的英文字符串记录到 untranslated.txt");

            _pluginDir = Path.GetDirectoryName(Info.Location);
            _untranslatedPath = Path.Combine(_pluginDir, "untranslated.txt");

            if (!EnablePluginConfig.Value)
            {
                Log.LogInfo("RoguelandsZH disabled by config.");
                return;
            }

            LoadTranslations();
            InitChineseFont();

            var harmony = new Harmony("com.antigravity.roguelandszh");
            harmony.PatchAll(typeof(TextMeshPatches));
            harmony.PatchAll(typeof(TxtScriptPatches));
            harmony.PatchAll(typeof(PortalScriptPatches));

            SceneManager.sceneLoaded += OnSceneLoaded;
            Log.LogInfo("RoguelandsZH v1.2.0 loaded! Translations: " + ExactMap.Count + ", Font: " + (ZhFont != null ? ZhFont.name : "NULL"));
        }

        private void Start()
        {
            if (EnablePluginConfig.Value)
            {
                TranslateAllSceneTextMeshes();
            }
        }

        private void Update()
        {
            // F10 hot-reload translations.txt
            if (Input.GetKeyDown(KeyCode.F10))
            {
                LoadTranslations();
                TranslateAllSceneTextMeshes();
                Log.LogInfo("Reloaded translations.txt! Count: " + ExactMap.Count);
            }

            // Lightweight periodic sweep for dynamically instantiated prefabs with baked English TextMeshes
            _activeScanTimer -= Time.deltaTime;
            if (_activeScanTimer <= 0f)
            {
                _activeScanTimer = 0.8f;
                TranslateActiveTextMeshes();
            }
        }

        internal static void TranslateActiveTextMeshes()
        {
            try
            {
                TextMesh[] active = FindObjectsOfType<TextMesh>();
                for (int i = 0; i < active.Length; i++)
                {
                    TranslateTextMeshInstance(active[i]);
                }
            }
            catch { }
        }

        internal static void TranslateTextMeshInstance(TextMesh tm)
        {
            if (tm == null) return;
            string cur = tm.text;
            if (string.IsNullOrEmpty(cur)) return;
            if (!ContainsAsciiLetter(cur))
            {
                if (ContainsCJK(cur) && tm.font != ZhFont) ApplyChineseFont(tm, cur);
                return;
            }
            string translated = Translate(cur);
            if (translated != cur)
            {
                _inHook = true;
                try
                {
                    ApplyChineseFont(tm, translated);
                    tm.text = translated;
                }
                finally { _inHook = false; }
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!EnablePluginConfig.Value) return;
            TranslateAllSceneTextMeshes();
            // Delayed pass for objects initialized in Start()
            StartCoroutine(DelayedScan());
        }

        private System.Collections.IEnumerator DelayedScan()
        {
            yield return null;
            TranslateAllSceneTextMeshes();
            yield return new WaitForSeconds(0.5f);
            TranslateAllSceneTextMeshes();
        }

        internal static void InitChineseFont()
        {
            try
            {
                string[] names = FontNamesConfig.Value.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < names.Length; i++) names[i] = names[i].Trim();
                int size = Mathf.Clamp(DynamicFontSizeConfig.Value, 24, 128);
                ZhFont = Font.CreateDynamicFontFromOSFont(names, size);
                if (ZhFont != null)
                {
                    UnityEngine.Object.DontDestroyOnLoad(ZhFont);
                    Log.LogInfo("Created dynamic OS Chinese font: " + string.Join(", ", names) + " @ " + size + "px");
                }
                else
                {
                    Log.LogError("Failed to create dynamic OS font!");
                }
            }
            catch (Exception ex)
            {
                Log.LogError("InitChineseFont error: " + ex);
            }
        }

        internal static void LoadTranslations()
        {
            ExactMap.Clear();
            LowerMap.Clear();
            string path = Path.Combine(_pluginDir, "translations.txt");
            if (!File.Exists(path))
            {
                Log.LogWarning("translations.txt not found at: " + path);
                return;
            }

            try
            {
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                foreach (string raw in lines)
                {
                    if (string.IsNullOrEmpty(raw) || raw.StartsWith("#")) continue;
                    int tab = raw.IndexOf('\t');
                    if (tab <= 0) continue;
                    string k = Unescape(raw.Substring(0, tab));
                    string v = Unescape(raw.Substring(tab + 1));
                    if (string.IsNullOrEmpty(k) || string.IsNullOrEmpty(v)) continue;
                    ExactMap[k] = v;
                    if (!LowerMap.ContainsKey(k)) LowerMap[k] = v;
                    string kt = k.Trim();
                    if (kt.Length > 0 && !LowerMap.ContainsKey(kt)) LowerMap[kt] = v.Trim();
                }
            }
            catch (Exception ex)
            {
                Log.LogError("Error loading translations.txt: " + ex);
            }
        }

        private static string Unescape(string s)
        {
            if (s.IndexOf('\\') < 0) return s;
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '\\' && i + 1 < s.Length)
                {
                    char n = s[i + 1];
                    if (n == 'n') { sb.Append('\n'); i++; continue; }
                    if (n == 'r') { sb.Append('\r'); i++; continue; }
                    if (n == 't') { sb.Append('\t'); i++; continue; }
                    if (n == '\\') { sb.Append('\\'); i++; continue; }
                }
                sb.Append(s[i]);
            }
            return sb.ToString();
        }

        private static string Escape(string s)
        {
            return s.Replace("\\", "\\\\").Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t");
        }

        internal static void TranslateAllSceneTextMeshes()
        {
            try
            {
                TextMesh[] all = Resources.FindObjectsOfTypeAll<TextMesh>();
                foreach (TextMesh tm in all)
                {
                    if (tm == null) continue;
                    string cur = tm.text;
                    if (string.IsNullOrEmpty(cur)) continue;
                    string translated = Translate(cur);
                    if (translated != cur)
                    {
                        _inHook = true;
                        try
                        {
                            ApplyChineseFont(tm, translated);
                            tm.text = translated;
                        }
                        finally { _inHook = false; }
                    }
                    else if (ContainsCJK(cur))
                    {
                        ApplyChineseFont(tm, cur);
                    }
                }
            }
            catch (Exception ex)
            {
                Log.LogError("TranslateAllSceneTextMeshes error: " + ex);
            }
        }

        internal static bool ContainsCJK(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if ((c >= 0x4E00 && c <= 0x9FFF) || (c >= 0x3000 && c <= 0x303F) || (c >= 0xFF00 && c <= 0xFFEF))
                    return true;
            }
            return false;
        }

        internal static bool ContainsAsciiLetter(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z'))
                    return true;
            }
            return false;
        }

        internal static void ApplyChineseFont(TextMesh tm, string text)
        {
            if (ZhFont == null || tm == null) return;
            int id = tm.GetInstanceID();
            OrigFontInfo info;
            if (!_origFonts.TryGetValue(id, out info))
            {
                int origFs = 120;
                string origName = "";
                if (tm.font != null)
                {
                    origName = tm.font.name ?? "";
                    if (tm.font.dynamic && tm.fontSize > 0) origFs = tm.fontSize;
                    else if (tm.font.fontSize > 0) origFs = tm.font.fontSize;
                }
                info = new OrigFontInfo
                {
                    OrigCharSize = tm.characterSize > 0 ? tm.characterSize : 1f,
                    OrigEffectiveFontSize = origFs,
                    OrigFontName = origName
                };
                _origFonts[id] = info;
            }

            int dynSize = DynamicFontSizeConfig.Value;
            if (tm.font != ZhFont)
            {
                tm.font = ZhFont;
                tm.fontSize = 0; // use ZhFont's native dynamic size
                MeshRenderer mr = tm.GetComponent<MeshRenderer>();
                if (mr != null && ZhFont.material != null)
                {
                    mr.sharedMaterial = ZhFont.material;
                }
            }

            float targetCharSize = info.OrigCharSize * ((float)info.OrigEffectiveFontSize / (float)dynSize) * FontScaleConfig.Value;
            if (Mathf.Abs(tm.characterSize - targetCharSize) > 0.0001f)
            {
                tm.characterSize = targetCharSize;
            }

            if (!string.IsNullOrEmpty(text))
            {
                ZhFont.RequestCharactersInTexture(text, dynSize, tm.fontStyle);
            }
        }

        internal static string Translate(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;
            if (!ContainsAsciiLetter(input)) return input;

            // 1. Direct exact match
            string res;
            if (ExactMap.TryGetValue(input, out res)) return res;

            // 2. Color tag wrapper
            Match cm = RxColorTag.Match(input);
            if (cm.Success)
            {
                string inner = Translate(cm.Groups[2].Value);
                return cm.Groups[1].Value + inner + cm.Groups[3].Value;
            }

            // 3. Preserve leading/trailing whitespace on exact match
            string trimmed = input.Trim();
            if (trimmed.Length != input.Length)
            {
                if (ExactMap.TryGetValue(trimmed, out res) || LowerMap.TryGetValue(trimmed, out res))
                {
                    int start = input.IndexOf(trimmed, StringComparison.Ordinal);
                    string lead = input.Substring(0, start);
                    string trail = input.Substring(start + trimmed.Length);
                    return lead + res + trail;
                }
            }

            // 4. Case-insensitive exact match
            if (LowerMap.TryGetValue(input, out res)) return res;

            // 5. Multi-line translation
            if (input.IndexOf('\n') >= 0)
            {
                string[] lines = input.Split('\n');
                bool changed = false;
                for (int i = 0; i < lines.Length; i++)
                {
                    string t = TranslateSingleLine(lines[i]);
                    if (t != lines[i])
                    {
                        lines[i] = t;
                        changed = true;
                    }
                }
                if (changed) return string.Join("\n", lines);
            }
            else
            {
                string t = TranslateSingleLine(input);
                if (t != input) return t;
            }

            // Log untranslated string if enabled
            if (LogUntranslatedConfig.Value && !ContainsCJK(input) && input.Length <= 300)
            {
                if (_loggedUntranslated.Add(input))
                {
                    try
                    {
                        File.AppendAllText(_untranslatedPath, Escape(input) + "\n", Encoding.UTF8);
                    }
                    catch { }
                }
            }

            return input;
        }

        private static string LookupPhrase(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            string res;
            if (ExactMap.TryGetValue(s, out res)) return res;
            string tr = s.Trim();
            if (ExactMap.TryGetValue(tr, out res)) return res;
            if (LowerMap.TryGetValue(tr, out res)) return res;
            return null;
        }

        private static string TranslateSingleLine(string line)
        {
            if (string.IsNullOrEmpty(line) || !ContainsAsciiLetter(line)) return line;

            string hit = LookupPhrase(line);
            if (hit != null)
            {
                string tr = line.Trim();
                if (tr.Length == line.Length) return hit;
                int start = line.IndexOf(tr, StringComparison.Ordinal);
                return line.Substring(0, start) + hit + line.Substring(start + tr.Length);
            }

            string trimmed = line.Trim();
            int leadLen = line.IndexOf(trimmed, StringComparison.Ordinal);
            string lead = leadLen > 0 ? line.Substring(0, leadLen) : "";
            string trail = (leadLen + trimmed.Length < line.Length) ? line.Substring(leadLen + trimmed.Length) : "";

            string core = TranslateCorePattern(trimmed);
            if (core != trimmed) return lead + core + trail;
            return line;
        }

        private static string TranslateCorePattern(string s)
        {
            // Compound bottom EXP bar: "Total EXP: 0     EXP to next Lv: 10"
            if (s.IndexOf("EXP to next Lv:", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                string rep = Regex.Replace(s, @"Total EXP:", "总经验:", RegexOptions.IgnoreCase);
                rep = Regex.Replace(rep, @"EXP to next Lv:", "升级所需经验:", RegexOptions.IgnoreCase);
                if (rep != s) return rep;
            }

            Match m;

            // <PlayerName>'s Combat Chips
            m = RxPossessiveChips.Match(s);
            if (m.Success) return m.Groups[1].Value + " 的战斗芯片";

            // Challenge Lv.3
            m = RxChallengeLv.Match(s);
            if (m.Success) return "挑战等级 " + m.Groups[1].Value;

            // Age: 348 Minutes
            m = RxAgeMinutes.Match(s);
            if (m.Success) return "存活时间: " + m.Groups[1].Value + " 分钟";

            // Deliver 20 Tasty Herbs
            m = RxDeliver.Match(s);
            if (m.Success)
            {
                string item = LookupPhrase(m.Groups[2].Value) ?? m.Groups[2].Value;
                return "交付 " + m.Groups[1].Value + " 个" + item;
            }

            // Slay 10 Slimes
            m = RxSlay.Match(s);
            if (m.Success)
            {
                string enemy = LookupPhrase(m.Groups[2].Value) ?? m.Groups[2].Value;
                return "击杀 " + m.Groups[1].Value + " 只" + enemy;
            }

            // Collect 10 ...
            m = RxCollect.Match(s);
            if (m.Success)
            {
                string item = LookupPhrase(m.Groups[2].Value) ?? m.Groups[2].Value;
                return "收集 " + m.Groups[1].Value + " 个" + item;
            }

            // BURNING 25%
            m = RxStatusPct.Match(s);
            if (m.Success)
            {
                string st;
                if (StatWords.TryGetValue(m.Groups[1].Value, out st))
                    return st + " " + m.Groups[2].Value;
            }

            // +1 STR, +3 Portal Uses, +300 WEAPON EXP
            m = RxStatDelta.Match(s);
            if (m.Success)
            {
                string st;
                if (StatWords.TryGetValue(m.Groups[2].Value, out st))
                    return m.Groups[1].Value + " " + st;
            }

            // DEX+1, TEC+1, VIT+1, STR+1, MAG+1, FTH+1
            m = RxStatSuffix.Match(s);
            if (m.Success)
            {
                string st;
                if (StatWords.TryGetValue(m.Groups[1].Value, out st))
                    return st + m.Groups[2].Value;
            }

            // [VIT +2], [ATK +8]
            m = RxBracketStat.Match(s);
            if (m.Success)
            {
                string st;
                if (StatWords.TryGetValue(m.Groups[1].Value, out st))
                    return "[" + st + " " + m.Groups[2].Value + "]";
            }

            // 500 Credits
            m = RxCreditsNum.Match(s);
            if (m.Success) return m.Groups[1].Value + " 星币";

            // Tier 3 / Floor 2 / Wave 5 / Player 1
            m = RxTierFloor.Match(s);
            if (m.Success)
            {
                string w = m.Groups[1].Value.ToLowerInvariant();
                string n = m.Groups[2].Value;
                if (w == "tier") return "第 " + n + " 阶";
                if (w == "floor") return "第 " + n + " 层";
                if (w == "stage") return "第 " + n + " 关";
                if (w == "wave") return "第 " + n + " 波";
                if (w == "level") return "等级 " + n;
                if (w == "player") return "玩家 " + n;
                if (w == "slot") return "槽位 " + n;
                if (w == "page") return "第 " + n + " 页";
            }

            // Something Unlocked: 45%
            m = RxUnlockedPct.Match(s);
            if (m.Success)
            {
                string k = LookupPhrase(m.Groups[1].Value + ":") ?? LookupPhrase(m.Groups[1].Value);
                if (k != null)
                {
                    if (!k.EndsWith(":") && !k.EndsWith("：")) k += ": ";
                    else if (k.EndsWith(":")) k += " ";
                    return k + m.Groups[2].Value;
                }
            }

            // Key: Value (e.g. "Desolate Canyon: 0 / 1000", "Exp: 20/564", "Augment: None")
            m = RxColonPair.Match(s);
            if (m.Success)
            {
                string left = m.Groups[1].Value.Trim();
                string right = m.Groups[3].Value.Trim();
                string zhLeft = LookupPhrase(left + ":") ?? LookupPhrase(left + ": ") ?? LookupPhrase(left);
                string zhRight = LookupPhrase(right) ?? TranslateCorePattern(right);
                if (zhLeft != null)
                {
                    zhLeft = zhLeft.TrimEnd(':', '：', ' ');
                    return zhLeft + ": " + zhRight;
                }
                else if (zhRight != right)
                {
                    return left + ": " + zhRight;
                }
            }

            // Item x10 / Item (10)
            m = RxItemQtyX.Match(s);
            if (m.Success)
            {
                string it = LookupPhrase(m.Groups[1].Value);
                if (it != null) return it + " x" + m.Groups[2].Value;
            }
            m = RxItemQtyParen.Match(s);
            if (m.Success)
            {
                string it = LookupPhrase(m.Groups[1].Value);
                if (it != null) return it + " (" + m.Groups[2].Value + ")";
            }

            // Name Lv.5
            m = RxLvPrefix.Match(s);
            if (m.Success)
            {
                string nm = LookupPhrase(m.Groups[1].Value);
                if (nm != null) return nm + " Lv." + m.Groups[2].Value;
            }

            return s;
        }

        [HarmonyPatch(typeof(TextMesh), "set_text")]
        internal static class TextMeshPatches
        {
            static void Prefix(TextMesh __instance, ref string value)
            {
                if (_inHook || !EnablePluginConfig.Value || string.IsNullOrEmpty(value)) return;
                _inHook = true;
                try
                {
                    string translated = Translate(value);
                    if (translated != value)
                    {
                        value = translated;
                        ApplyChineseFont(__instance, value);
                    }
                    else if (ContainsCJK(value))
                    {
                        ApplyChineseFont(__instance, value);
                    }
                }
                catch { }
                finally
                {
                    _inHook = false;
                }
            }
        }

        [HarmonyPatch(typeof(TxtScript))]
        internal static class TxtScriptPatches
        {
            [HarmonyPatch("Awake")]
            [HarmonyPostfix]
            static void AwakePostfix(TxtScript __instance)
            {
                if (!EnablePluginConfig.Value || __instance == null) return;
                try
                {
                    TextMesh[] all = __instance.GetComponentsInChildren<TextMesh>(true);
                    bool isCrit = __instance.isCrit;
                    if (!isCrit)
                    {
                        for (int i = 0; i < all.Length; i++)
                        {
                            if (all[i] != null && all[i].text != null &&
                                all[i].text.IndexOf("CRIT", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                isCrit = true;
                                break;
                            }
                        }
                    }

                    if (isCrit)
                    {
                        __instance.isCrit = true;
                        __instance.transform.localScale = __instance.transform.localScale * 1.22f;
                        for (int i = 0; i < all.Length; i++)
                        {
                            TextMesh tm = all[i];
                            if (tm == null) continue;
                            _inHook = true;
                            try
                            {
                                ApplyChineseFont(tm, "暴击！");
                                tm.fontStyle = FontStyle.Bold;
                                tm.text = "暴击！";
                            }
                            finally { _inHook = false; }
                        }
                        if (__instance.text != null)
                        {
                            if (__instance.text.Length > 0 && __instance.text[0] != null)
                                __instance.text[0].color = new Color(1.0f, 0.14f, 0.14f, 1f);
                            if (__instance.text.Length > 1 && __instance.text[1] != null)
                                __instance.text[1].color = new Color(0.28f, 0.0f, 0.0f, 0.95f);
                        }
                    }
                    else
                    {
                        for (int i = 0; i < all.Length; i++)
                            TranslateTextMeshInstance(all[i]);
                    }
                }
                catch { }
            }

            [HarmonyPatch("Update")]
            [HarmonyPostfix]
            static void UpdatePostfix(TxtScript __instance)
            {
                if (!EnablePluginConfig.Value || __instance == null || !__instance.isCrit) return;
                if (__instance.text != null && __instance.text.Length > 0 && __instance.text[0] != null)
                {
                    // Shiny fiery crimson-red shimmer pulse
                    float s = 0.5f + 0.5f * Mathf.Sin(Time.time * 28f);
                    __instance.text[0].color = Color.Lerp(
                        new Color(1.0f, 0.06f, 0.10f, 1f),
                        new Color(1.0f, 0.62f, 0.20f, 1f),
                        s);
                }
            }
        }

        [HarmonyPatch(typeof(PortalScript))]
        internal static class PortalScriptPatches
        {
            private static void TranslatePortal(PortalScript portal)
            {
                if (!EnablePluginConfig.Value || portal == null) return;
                try
                {
                    TextMesh[] all = portal.GetComponentsInChildren<TextMesh>(true);
                    for (int i = 0; i < all.Length; i++)
                        TranslateTextMeshInstance(all[i]);
                }
                catch { }
            }

            [HarmonyPatch("Awake")]
            [HarmonyPostfix]
            static void AwakePostfix(PortalScript __instance) { TranslatePortal(__instance); }

            [HarmonyPatch("OnTriggerEnter")]
            [HarmonyPostfix]
            static void OnTriggerEnterPostfix(PortalScript __instance) { TranslatePortal(__instance); }

            [HarmonyPatch("SE")]
            [HarmonyPostfix]
            static void SEPostfix(PortalScript __instance) { TranslatePortal(__instance); }

            [HarmonyPatch("SetName")]
            [HarmonyPostfix]
            static void SetNamePostfix(PortalScript __instance) { TranslatePortal(__instance); }
        }
    }
}
