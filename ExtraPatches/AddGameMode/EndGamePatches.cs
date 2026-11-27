using AmongUs.Data;
using Hazel;
using InnerNet;
using System;
using UnityEngine;

namespace AmongUsRevamped.AddGameMode;

/// <summary>
/// 感染與搜尋（INS）模式專用的結束控制 Patch。
///
/// 職責：
///  1. 在 EndGameManager.ShowButtons 後設定自訂勝利文本（WinText）。
///  2. 確保 INS 結束時的勝利文本正確顯示，不依賴局內聊天。
///  3. 延遲清理 INS 狀態，避免殘留影響下一局。
///
/// 注意：
///  - 只在 INS 模式或 LastWinReason 明顯為 INS 文本時生效。
///  - 非 INS 模式下完全放行，不影響原版 EndGamePatches 的邏輯。
/// </summary>
[HarmonyPatch]
internal static class InfectionEndGamePatch
{
    private const string Tag = "InfectionEndGame";

    // ============================================================
    // 1. EndGameManager.ShowButtons —— 設定勝利文本 + 延遲清理
    //    合併成單一 Postfix，避免多個 Patch 的優先級/時序衝突。
    // ============================================================
    [HarmonyPatch(typeof(EndGameManager), nameof(EndGameManager.ShowButtons))]
    [HarmonyPostfix]
    [HarmonyPriority(Priority.First)]
    private static void ShowButtonsPostfix(EndGameManager __instance)
    {
        if (__instance == null) return;

        string reason = NormalGameEndChecker.LastWinReason;
        if (string.IsNullOrEmpty(reason))
        {
            Logger.Info($"[{Tag}] LastWinReason 為空，非 INS 結束或未設置，跳過", Tag);
            return;
        }

        // ★ 雙重判定：快照為 INS，或 LastWinReason 含 INS 關鍵字
        bool isInsEnd = InfectionMode.IsInfectionMode()
                        || reason.Contains("感染")
                        || reason.Contains("倖存者");

        if (!isInsEnd)
        {
            Logger.Info($"[{Tag}] 非 INS 結束，跳過自訂勝利文本", Tag);
            return;
        }

        // ---------- 1-1. 設定勝利文本 ----------
        try
        {
            if (__instance.WinText != null)
            {
                __instance.WinText.text = reason;
                __instance.WinText.color = Color.white;
                Logger.Info($"[{Tag}] 已設定 INS 勝利文本：{reason}", Tag);
            }
            else
            {
                Logger.Warn($"[{Tag}] EndGameManager.WinText 為 null，無法設定勝利文本", Tag);
            }

            // 調整字號，避免長文本溢出
            try
            {
                if (__instance.WinText != null)
                {
                    __instance.WinText.fontSize = 3.5f;
                    __instance.WinText.fontSizeMax = 3.5f;
                    __instance.WinText.fontSizeMin = 2f;
                    __instance.WinText.enableWordWrapping = true;
                    __instance.WinText.alignment = TMPro.TextAlignmentOptions.Center;
                }
            }
            catch (Exception e)
            {
                Logger.Warn($"[{Tag}] 調整勝利文本樣式失敗：{e.Message}", Tag);
            }
        }
        catch (Exception e)
        {
            Logger.Exception(e, Tag);
        }

        // ---------- 1-2. 延遲清理 INS 狀態 ----------
        // 延遲 0.5s，確保 EndGameManager 已完成文本顯示與 UI 繪製
        new LateTask(() =>
        {
            try
            {
                InfectionMode.ResetState("InfectionEndGamePatch");
                Logger.Info($"[{Tag}] INS 狀態已清理", Tag);
            }
            catch (Exception e)
            {
                Logger.Exception(e, Tag);
            }
        }, 0.5f, "InfectionEndGameCleanup");
    }

    // ============================================================
    // 2. SetEverythingUp（若版本存在）— 保險層
    //    某些版本會在 ShowButtons 之前呼叫 SetEverythingUp 設定文本，
    //    這裡做一層保險，確保 LastWinReason 被套用。
    //    （用 TargetMethod 反射匹配，避免版本差異導致編譯失敗）
    // ============================================================
    [HarmonyPatch]
    private static class SetEverythingUpPatch
    {
        public static System.Reflection.MethodBase TargetMethod()
        {
            // 嘗試尋找 EndGameManager.SetEverythingUp（部分版本存在）
            // 若為 null，Harmony 會跳過此 Patch
            return AccessTools.Method(typeof(EndGameManager), "SetEverythingUp");
        }

        [HarmonyPostfix]
        [HarmonyPriority(Priority.First)]
        public static void Postfix(EndGameManager __instance)
        {
            if (__instance == null) return;
            if (!InfectionMode.IsInfectionMode()) return;

            string reason = NormalGameEndChecker.LastWinReason;
            if (string.IsNullOrEmpty(reason)) return;

            try
            {
                if (__instance.WinText != null)
                {
                    __instance.WinText.text = reason;
                    Logger.Info($"[{Tag}] SetEverythingUp：已設定 INS 勝利文本", Tag);
                }
            }
            catch (Exception e)
            {
                Logger.Exception(e, Tag);
            }
        }
    }

    // ============================================================
    // 3. GameManager.RpcEndGame —— 記錄 INS 結束原因
    //    （僅記錄，不攔截；實際攔截在 InfectionMode.RpcEndGamePrefix 中）
    // ============================================================
    [HarmonyPatch(typeof(GameManager), nameof(GameManager.RpcEndGame))]
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    private static void RpcEndGamePostfix([HarmonyArgument(0)] GameOverReason endReason)
    {
        if (!InfectionMode.IsInfectionMode()) return;
        Logger.Info($"[{Tag}] 遊戲結束（reason={endReason}），LastWinReason={NormalGameEndChecker.LastWinReason}", Tag);
    }
}