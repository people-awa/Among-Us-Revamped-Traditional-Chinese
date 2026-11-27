using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using AmongUs.Data;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace AmongUsRevamped;

/// <summary>
/// 在「裝扮」選單新增裝扮預設（Preset 1～5）。
/// 儲存/載入：ColorId、HatId、VisorId、SkinId、PetId、NamePlateId。
/// 檔案位置：BepInEx/config/AmongUsRevamped/CosmeticsPresets.json
/// </summary>
[HarmonyPatch]
internal static class CosmeticsPresetManager
{
    private static readonly string ConfigDir =
        Path.Combine(BepInEx.Paths.ConfigPath, "AmongUsRevamped");

    private static readonly string FilePath =
        Path.Combine(ConfigDir, "CosmeticsPresets.json");

    internal static int SelectedPreset = 0;

    internal class PresetData
    {
        public string Name { get; set; } = "";
        public int ColorId { get; set; } = 0;
        public string HatId { get; set; } = "";
        public string VisorId { get; set; } = "";
        public string SkinId { get; set; } = "";
        public string PetId { get; set; } = "";
        public string NamePlateId { get; set; } = "";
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
            Logger.Warn($"[CosmeticsPreset] 讀取預設失敗：{e.Message}", "CosmeticsPreset");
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
            Logger.Warn($"[CosmeticsPreset] 儲存預設失敗：{e.Message}", "CosmeticsPreset");
        }
    }

    // ============================================================
    // 儲存目前裝扮到指定預設
    // ============================================================
    internal static void SaveCurrentToPreset(int index)
    {
        EnsureLoaded();
        if (index < 0 || index >= Presets.Count) return;

        try
        {
            var c = DataManager.Player.Customization;
            if (c == null) return;

            var data = new PresetData
            {
                Name = Presets[index].Name,
                ColorId = c.Color,
                HatId = c.Hat ?? "",
                VisorId = c.Visor ?? "",
                SkinId = c.Skin ?? "",
                PetId = c.Pet ?? "",
                NamePlateId = c.NamePlate ?? ""
            };

            Presets[index] = data;
            SaveFile();

            Logger.Info($"[CosmeticsPreset] 已儲存至預設 {index + 1}", "CosmeticsPreset");
        }
        catch (Exception e)
        {
            Logger.Warn($"[CosmeticsPreset] 儲存預設失敗：{e.Message}", "CosmeticsPreset");
        }
    }

    // ============================================================
    // 載入指定預設並套用
    // ============================================================
    internal static void LoadPreset(int index)
    {
        EnsureLoaded();
        if (index < 0 || index >= Presets.Count) return;

        try
        {
            var pc = PlayerControl.LocalPlayer;
            if (pc == null || pc.Data == null) return;

            var data = Presets[index];

            pc.CmdCheckColor((byte)data.ColorId);

            if (!string.IsNullOrEmpty(data.HatId)) pc.RpcSetHat(data.HatId);
            if (!string.IsNullOrEmpty(data.VisorId)) pc.RpcSetVisor(data.VisorId);
            if (!string.IsNullOrEmpty(data.SkinId)) pc.RpcSetSkin(data.SkinId);
            if (!string.IsNullOrEmpty(data.PetId)) pc.RpcSetPet(data.PetId);

            Logger.Info($"[CosmeticsPreset] 已載入預設 {index + 1}", "CosmeticsPreset");
        }
        catch (Exception e)
        {
            Logger.Warn($"[CosmeticsPreset] 載入預設失敗：{e.Message}", "CosmeticsPreset");
        }
    }

    // ============================================================
    // Canvas 式 UI：在 PlayerCustomizationMenu 開啟時建立
    // 只 patch Start 與 Close（此版本沒有 Awake / OnEnable）
    // ============================================================
    private static GameObject _canvasRoot;

    [HarmonyPatch(typeof(PlayerCustomizationMenu), nameof(PlayerCustomizationMenu.Start))]
    [HarmonyPostfix]
    private static void StartPostfix(PlayerCustomizationMenu __instance)
    {
        TryBuildCanvas();
    }

    [HarmonyPatch(typeof(PlayerCustomizationMenu), nameof(PlayerCustomizationMenu.Close))]
    [HarmonyPostfix]
    private static void ClosePostfix()
    {
        DestroyCanvas();
    }

    private static void TryBuildCanvas()
    {
        EnsureLoaded();

        if (_canvasRoot != null) return;

        _canvasRoot = BuildCanvas();
        Logger.Info("[CosmeticsPreset] 已建立 Canvas UI", "CosmeticsPreset");
    }

    private static void DestroyCanvas()
    {
        if (_canvasRoot != null)
        {
            UnityEngine.Object.Destroy(_canvasRoot);
            _canvasRoot = null;
            Logger.Info("[CosmeticsPreset] 已銷毀 Canvas UI", "CosmeticsPreset");
        }
    }

    private static GameObject BuildCanvas()
    {
        var canvasObj = new GameObject("AUR_CosmeticsPresetCanvas");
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
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(260f, 220f);
        panelRect.anchoredPosition = new Vector2(0f, 0f);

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
        titleText.text = "裝扮預設";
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