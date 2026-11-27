using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using AmongUs.GameOptions;
using BepInEx;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace AmongUsRevamped;

/// <summary>
/// 在「遊戲設定」選單新增原版遊戲設定預設（Preset 1～5）。
/// 只儲存/載入 IGameOptions（原版設定），不碰模組設定。
/// 檔案位置：BepInEx/config/AmongUsRevamped/GameOptionsPresets.json
/// </summary>
[HarmonyPatch]
internal static class GameOptionsPresetManager
{
    private static readonly string ConfigDir =
        Path.Combine(Paths.ConfigPath, "AmongUsRevamped");

    private static readonly string FilePath =
        Path.Combine(ConfigDir, "GameOptionsPresets.json");

    internal static int SelectedPreset = 0;

    internal class PresetData
    {
        public string Name { get; set; } = "";
        public Dictionary<string, float> Floats { get; set; } = new();
        public Dictionary<string, int> Ints { get; set; } = new();
        public Dictionary<string, bool> Bools { get; set; } = new();
        public Dictionary<string, byte> Bytes { get; set; } = new();
        public Dictionary<string, int> RoleNum { get; set; } = new();
        public Dictionary<string, int> RoleChance { get; set; } = new();
    }

    internal static List<PresetData> Presets = new();

    // ============================================================
    // 初始化：讀取或建立預設檔
    // ============================================================
    internal static void EnsureLoaded()
    {
        if (Presets.Count > 0) return;

        try
        {
            if (!Directory.Exists(ConfigDir))
                Directory.CreateDirectory(ConfigDir);

            if (File.Exists(FilePath))
            {
                string json = File.ReadAllText(FilePath);
                var loaded = JsonSerializer.Deserialize<List<PresetData>>(json);
                if (loaded != null && loaded.Count > 0)
                {
                    Presets = loaded;
                    while (Presets.Count < 5)
                        Presets.Add(new PresetData { Name = $"預設 {Presets.Count + 1}" });
                    return;
                }
            }
        }
        catch (Exception e)
        {
            Logger.Warn($"[GameOptionsPreset] 讀取預設失敗：{e.Message}", "GameOptionsPreset");
        }

        Presets = new List<PresetData>();
        for (int i = 0; i < 5; i++)
            Presets.Add(new PresetData { Name = $"預設 {i + 1}" });

        SaveFile();
    }

    private static void SaveFile()
    {
        try
        {
            if (!Directory.Exists(ConfigDir))
                Directory.CreateDirectory(ConfigDir);

            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(Presets, options);
            File.WriteAllText(FilePath, json);
        }
        catch (Exception e)
        {
            Logger.Warn($"[GameOptionsPreset] 儲存預設失敗：{e.Message}", "GameOptionsPreset");
        }
    }

    // ============================================================
    // 儲存目前遊戲設定到指定預設
    // ============================================================
    internal static void SaveCurrentToPreset(int index)
    {
        EnsureLoaded();
        if (index < 0 || index >= Presets.Count) return;

        try
        {
            IGameOptions opt = GameOptionsManager.Instance.CurrentGameOptions;
            if (opt == null) return;

            var data = new PresetData
            {
                Name = Presets[index].Name,
                Floats = new Dictionary<string, float>(),
                Ints = new Dictionary<string, int>(),
                Bools = new Dictionary<string, bool>(),
                Bytes = new Dictionary<string, byte>(),
                RoleNum = new Dictionary<string, int>(),
                RoleChance = new Dictionary<string, int>()
            };

            foreach (FloatOptionNames name in Enum.GetValues(typeof(FloatOptionNames)))
                if (opt.TryGetFloat(name, out float v)) data.Floats[name.ToString()] = v;
            foreach (Int32OptionNames name in Enum.GetValues(typeof(Int32OptionNames)))
                if (opt.TryGetInt(name, out int v)) data.Ints[name.ToString()] = v;
            foreach (BoolOptionNames name in Enum.GetValues(typeof(BoolOptionNames)))
                if (opt.TryGetBool(name, out bool v)) data.Bools[name.ToString()] = v;
            foreach (ByteOptionNames name in Enum.GetValues(typeof(ByteOptionNames)))
                if (opt.TryGetByte(name, out byte v)) data.Bytes[name.ToString()] = v;

            foreach (RoleTypes role in new[]
            {
                RoleTypes.Scientist, RoleTypes.Engineer, RoleTypes.GuardianAngel,
                RoleTypes.Shapeshifter, RoleTypes.Noisemaker, RoleTypes.Phantom,
                RoleTypes.Tracker, RoleTypes.Detective, RoleTypes.Viper
            })
            {
                try
                {
                    data.RoleNum[role.ToString()] = opt.RoleOptions.GetNumPerGame(role);
                    data.RoleChance[role.ToString()] = opt.RoleOptions.GetChancePerGame(role);
                }
                catch { }
            }

            Presets[index] = data;
            SaveFile();

            Logger.Info($"[GameOptionsPreset] 已儲存至預設 {index + 1}", "GameOptionsPreset");
        }
        catch (Exception e)
        {
            Logger.Warn($"[GameOptionsPreset] 儲存預設失敗：{e.Message}", "GameOptionsPreset");
        }
    }

    // ============================================================
    // 載入指定預設到目前遊戲設定
    // ============================================================
    internal static void LoadPreset(int index)
    {
        EnsureLoaded();
        if (index < 0 || index >= Presets.Count) return;

        try
        {
            IGameOptions opt = GameOptionsManager.Instance.CurrentGameOptions;
            if (opt == null) return;

            var data = Presets[index];

            foreach (var kv in data.Floats)
                if (Enum.TryParse(kv.Key, out FloatOptionNames name)) opt.SetFloat(name, kv.Value);
            foreach (var kv in data.Ints)
                if (Enum.TryParse(kv.Key, out Int32OptionNames name)) opt.SetInt(name, kv.Value);
            foreach (var kv in data.Bools)
                if (Enum.TryParse(kv.Key, out BoolOptionNames name)) opt.SetBool(name, kv.Value);
            foreach (var kv in data.Bytes)
                if (Enum.TryParse(kv.Key, out ByteOptionNames name)) opt.SetByte(name, kv.Value);

            foreach (var kv in data.RoleNum)
            {
                if (!Enum.TryParse(kv.Key, out RoleTypes role)) continue;
                int num = kv.Value;
                int chance = data.RoleChance.TryGetValue(kv.Key, out int c) ? c : 0;
                try { opt.RoleOptions.SetRoleRate(role, num, chance); } catch { }
            }

            if (AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost)
            {
                OptionManager.SyncGameOptions();
            }

            Logger.Info($"[GameOptionsPreset] 已載入預設 {index + 1}", "GameOptionsPreset");
        }
        catch (Exception e)
        {
            Logger.Warn($"[GameOptionsPreset] 載入預設失敗：{e.Message}", "GameOptionsPreset");
        }
    }

    // ============================================================
    // Canvas 式 UI：在 GameSettingMenu.OnEnable 時建立
    // ============================================================
    private static GameObject _canvasRoot;

    [HarmonyPatch(typeof(GameSettingMenu), nameof(GameSettingMenu.OnEnable))]
    [HarmonyPostfix]
    private static void OnEnablePostfix(GameSettingMenu __instance)
    {
        EnsureLoaded();

        if (_canvasRoot != null) return;

        _canvasRoot = BuildCanvas();
        Logger.Info("[GameOptionsPreset] 已建立 Canvas UI", "GameOptionsPreset");
    }

    [HarmonyPatch(typeof(GameSettingMenu), nameof(GameSettingMenu.Close))]
    [HarmonyPostfix]
    private static void ClosePostfix()
    {
        if (_canvasRoot != null)
        {
            UnityEngine.Object.Destroy(_canvasRoot);
            _canvasRoot = null;
            Logger.Info("[GameOptionsPreset] 已銷毀 Canvas UI", "GameOptionsPreset");
        }
    }

    private static GameObject BuildCanvas()
    {
        var canvasObj = new GameObject("AUR_GameOptionsPresetCanvas");
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32760;
        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasObj.AddComponent<GraphicRaycaster>();

        var panel = new GameObject("Panel");
        panel.transform.SetParent(canvasObj.transform, false);
        var panelRect = panel.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 1f);
        panelRect.anchorMax = new Vector2(0.5f, 1f);
        panelRect.pivot = new Vector2(0.5f, 1f);
        panelRect.sizeDelta = new Vector2(260f, 200f);
        panelRect.anchoredPosition = new Vector2(0f, -20f);

        var bg = panel.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.85f);

        // 標題
        var titleObj = new GameObject("Title");
        titleObj.transform.SetParent(panel.transform, false);
        var titleRect = titleObj.AddComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.sizeDelta = new Vector2(0f, 30f);
        titleRect.anchoredPosition = new Vector2(0f, -5f);
        var titleText = titleObj.AddComponent<TextMeshProUGUI>();
        titleText.text = "原版設定預設";
        titleText.fontSize = 20f;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = Color.white;

        // 目前預設名稱
        var labelObj = new GameObject("Label");
        labelObj.transform.SetParent(panel.transform, false);
        var labelRect = labelObj.AddComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0f, 1f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.pivot = new Vector2(0.5f, 1f);
        labelRect.sizeDelta = new Vector2(0f, 24f);
        labelRect.anchoredPosition = new Vector2(0f, -40f);
        var labelText = labelObj.AddComponent<TextMeshProUGUI>();
        labelText.text = "目前：預設 1";
        labelText.fontSize = 16f;
        labelText.alignment = TextAlignmentOptions.Center;
        labelText.color = Color.white;

        // 上一個 / 下一個
        var prevObj = MakeButton(panel.transform, "Prev", "◀", new Vector2(-90f, -70f));
        var nextObj = MakeButton(panel.transform, "Next", "▶", new Vector2(90f, -70f));

        // 儲存 / 載入
        var saveObj = MakeButton(panel.transform, "Save", "儲存", new Vector2(-60f, -110f));
        var loadObj = MakeButton(panel.transform, "Load", "載入", new Vector2(60f, -110f));

        // 按鈕事件
        prevObj.GetComponent<Button>().onClick.AddListener((Action)(() =>
        {
            SelectedPreset = (SelectedPreset + 4) % 5;
            UpdateLabel(labelText);
        }));
        nextObj.GetComponent<Button>().onClick.AddListener((Action)(() =>
        {
            SelectedPreset = (SelectedPreset + 1) % 5;
            UpdateLabel(labelText);
        }));
        saveObj.GetComponent<Button>().onClick.AddListener((Action)(() =>
        {
            SaveCurrentToPreset(SelectedPreset);
        }));
        loadObj.GetComponent<Button>().onClick.AddListener((Action)(() =>
        {
            LoadPreset(SelectedPreset);
        }));

        UpdateLabel(labelText);

        return canvasObj;
    }

    private static void UpdateLabel(TextMeshProUGUI label)
    {
        try
        {
            EnsureLoaded();
            label.text = $"目前：{Presets[SelectedPreset].Name}";
        }
        catch { }
    }

    private static GameObject MakeButton(Transform parent, string name, string text, Vector2 pos)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        var rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(50f, 30f);
        rect.anchoredPosition = pos;

        var img = obj.AddComponent<Image>();
        img.color = new Color(0.2f, 0.2f, 0.2f, 1f);

        obj.AddComponent<Button>();

        var txtObj = new GameObject("Text");
        txtObj.transform.SetParent(obj.transform, false);
        var txtRect = txtObj.AddComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = Vector2.zero;
        txtRect.offsetMax = Vector2.zero;
        var txt = txtObj.AddComponent<TextMeshProUGUI>();
        txt.text = text;
        txt.fontSize = 16f;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = Color.white;

        return obj;
    }
}