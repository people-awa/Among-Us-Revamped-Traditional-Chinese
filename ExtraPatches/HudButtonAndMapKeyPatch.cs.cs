using System;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;

namespace AmongUsRevamped;

/// <summary>
/// 隱藏遊戲內右上角「聊天按鈕旁邊的資訊按鈕」（MatchInfoButton）。
/// 在 HudManager.Update 的 Postfix 中每幀檢查並保持隱藏，
/// 確保原版 SetMapAndInfoButtonsEnabled 等邏輯無法重新激活它。
/// </summary>
[HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
internal static class RemoveInfoButtonPatch
{
    [HarmonyPostfix]
    private static void Postfix(HudManager __instance)
    {
        if (__instance == null) return;

        var button = __instance.MatchInfoButton;
        if (button == null) return;

        if (button.gameObject.activeSelf)
            button.gameObject.SetActive(false);
    }
}

/// <summary>
/// 装上模组后：地图快捷键改为 J，并拦截原版打开/关闭地图的「按键」
/// （默认为 Tab / M），但保留「点击右上角地图按钮」开图/关图，使 J 成为唯一
/// 能用的键盘开图键。
///
/// 原版地图入口：
///  - MapBehaviour.ShowNormalMap()        → 一般地图（船員 / 大廳）
///  - MapBehaviour.ShowSabotageMap()      → 破壞地圖（偽裝者，無參數）
///  - MapBehaviour.ShowDetectiveMap()     → 偵探地圖
/// 原版地圖關閉：
///  - MapBehaviour.Close()                → 按地圖鍵再按一次、點右上角按鈕、程式內部呼叫
///
/// 攔截策略：
///  - 開圖：J 或滑鼠點擊放行，其他鍵盤攔截。
///  - 關圖：J（AllowOpen 旗標）或滑鼠點擊放行；若當幀按了 Tab/M 則攔截；
///          其他情況（會議開始、破壞結束等程式內部呼叫）放行。
/// </summary>
[HarmonyPatch]
internal static class RemapMapKeyToJPatch
{
    /// <summary>true 表示本次開/關圖由 J 鍵觸發，允許放行。</summary>
    internal static bool AllowOpen;

    // 註冊獨立的按鍵監聽組件（不依賴 HudManager.Update 的執行時機）
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Start))]
    [HarmonyPostfix]
    private static void HudStartPostfix()
    {
        if (MapKeyJBehaviour.Instance != null) return;

        try { ClassInjector.RegisterTypeInIl2Cpp<MapKeyJBehaviour>(); }
        catch (Exception) { /* 可能已註冊 */ }

        var go = new GameObject("AUR_MapKeyJ");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.AddComponent<MapKeyJBehaviour>();
    }

    // ------------------------------------------------------------
    // 開圖共用過濾：J 鍵、滑鼠點擊放行；純鍵盤輸入攔截
    // ------------------------------------------------------------
    private static bool ShouldAllowOpen()
    {
        if (AllowOpen) return true;
        if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonUp(0)) return true;
        return false;
    }

    // 一般地圖
    [HarmonyPatch(typeof(MapBehaviour), nameof(MapBehaviour.ShowNormalMap))]
    [HarmonyPrefix]
    private static bool BlockNormalMapOpen()
        => ShouldAllowOpen();

    // 破壞地圖（偽裝者）— 此版本簽名為無參數
    [HarmonyPatch(typeof(MapBehaviour), nameof(MapBehaviour.ShowSabotageMap))]
    [HarmonyPrefix]
    private static bool BlockSabotageMapOpen()
        => ShouldAllowOpen();

    // 偵探地圖
    [HarmonyPatch(typeof(MapBehaviour), nameof(MapBehaviour.ShowDetectiveMap))]
    [HarmonyPrefix]
    private static bool BlockDetectiveMapOpen()
        => ShouldAllowOpen();

    // ------------------------------------------------------------
    // 關圖過濾：
    //  - J 鍵觸發（AllowOpen = true）→ 放行
    //  - 滑鼠點擊那一幀 → 放行（點右上角按鈕關圖）
    //  - 當幀按了 Tab / M（原版地圖鍵）→ 攔截
    //  - 其他（會議開始、破壞結束等程式內部呼叫）→ 放行
    // ------------------------------------------------------------
    [HarmonyPatch(typeof(MapBehaviour), nameof(MapBehaviour.Close))]
    [HarmonyPrefix]
    private static bool BlockKeyboardClose()
    {
        if (AllowOpen) return true;
        if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonUp(0)) return true;

        if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.M))
            return false;

        return true;
    }
}

internal class MapKeyJBehaviour : MonoBehaviour
{
    internal static MapKeyJBehaviour Instance;

    private void Awake() => Instance = this;

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.J)) return;

        var map = MapBehaviour.Instance;
        if (map == null) return;

        // 已開啟任何一種地圖（一般 / 破壞 / 偵探）→ 關閉
        if (map.IsOpen)
        {
            RemapMapKeyToJPatch.AllowOpen = true;
            try { map.Close(); }
            finally { RemapMapKeyToJPatch.AllowOpen = false; }
            return;
        }

        // 短暫放行本次打開，隨後立刻復位，原版按鍵仍被 Prefix 攔住
        RemapMapKeyToJPatch.AllowOpen = true;
        try
        {
            if (ShouldOpenSabotageMap())
            {
                map.ShowSabotageMap();
            }
            else
            {
                map.ShowNormalMap();
            }
        }
        finally
        {
            RemapMapKeyToJPatch.AllowOpen = false;
        }
    }

    // 本地玩家是否為偽裝者陣營（且存活）
    private static bool ShouldOpenSabotageMap()
    {
        var local = PlayerControl.LocalPlayer;
        if (local == null || local.Data == null) return false;
        if (local.Data.IsDead) return false;
        if (local.Data.Role == null) return false;

        return local.Data.Role.IsImpostor;
    }
}