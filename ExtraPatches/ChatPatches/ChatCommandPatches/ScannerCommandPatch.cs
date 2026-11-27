using HarmonyLib;
using Hazel;
using InnerNet;
using AmongUs.InnerNet.GameDataMessages;
using System;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace AmongUsRevamped;

/// <summary>
/// 移植自 MalumMenu 的掃描（MedScan）功能。
///
/// 使用方式：
///   任何玩家在遊戲中輸入 /scan，就會掃描「自己」。
///   不需要輸入名字，非主機也能用。
///   只有遊戲開始後（GameState == Started）才能用。
/// </summary>
[HarmonyPatch]
internal static class ScannerPatch
{
    private const string Tag = "ScannerPatch";

    // 是否正在播放掃描動畫（對本地玩家）
    private static bool _isScanAnimActive;

    // 是否啟用掃描（由 /scan 指令切換）
    internal static bool Enabled = false;

    // ============================================================
    // 1. 聊天指令：/scan
    //    打出 /scan，就掃描誰
    // ============================================================
    [HarmonyPatch(typeof(ChatController), nameof(ChatController.SendChat))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static bool SendChatPrefix(ChatController __instance)
    {
        if (__instance == null || __instance.freeChatField == null || __instance.freeChatField.textArea == null)
            return true;

        string msgtext = __instance.freeChatField.textArea.text.Trim();
        string text = msgtext.ToLower();

        if (text != "/scan") return true;

        // 清空聊天框（無論成功或失敗都清）
        __instance.freeChatField.textArea.Clear();
        __instance.freeChatField.textArea.SetText(string.Empty);

        if (PlayerControl.LocalPlayer == null || PlayerControl.LocalPlayer.Data == null)
        {
            Logger.Warn($"[{Tag}] /scan：LocalPlayer 為 null，忽略", Tag);
            return false;
        }

        // 大廳限制：只有遊戲開始後才能用
        if (AmongUsClient.Instance == null ||
            AmongUsClient.Instance.GameState != InnerNetClient.GameStates.Started)
        {
            HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer, "請在遊戲開始後使用此指令。");
            Logger.Warn($"[{Tag}] /scan：不在遊戲中（GameState != Started），已拒絕", Tag);
            return false;
        }

        ToggleScanner();

        HudManager.Instance.Chat.AddChat(
            PlayerControl.LocalPlayer,
            Enabled ? "掃描已開啟" : "掃描已關閉");

        Logger.Info($"[{Tag}] /scan -> Enabled={Enabled}", Tag);
        return false;
    }

    // ============================================================
    // 2. 每幀檢查（HudManager.Update）
    //    移植自 MalumMenu 的 MalumCheats.PlayScannerCheat()
    // ============================================================
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    private static void HudManagerUpdatePostfix()
    {
        if (PlayerControl.LocalPlayer == null) return;
        if (PlayerControl.LocalPlayer.Data == null) return;

        // 不在遊戲中時，強制關閉（避免大廳或結算畫面殘留）
        if (AmongUsClient.Instance == null ||
            AmongUsClient.Instance.GameState != InnerNetClient.GameStates.Started)
        {
            if (Enabled || _isScanAnimActive)
            {
                Logger.Info($"[{Tag}] 不在遊戲中，強制關閉掃描", Tag);
                Enabled = false;
                _isScanAnimActive = false;
            }
            return;
        }

        if (Enabled && !_isScanAnimActive)
        {
            ForceSetScanner(PlayerControl.LocalPlayer, true);
            _isScanAnimActive = true;
            Logger.Info($"[{Tag}] 開始掃描", Tag);
        }
        else if (!Enabled && _isScanAnimActive)
        {
            ForceSetScanner(PlayerControl.LocalPlayer, false);
            _isScanAnimActive = false;
            Logger.Info($"[{Tag}] 停止掃描", Tag);
        }
    }

    // ============================================================
    // 3. 遊戲結束 / 斷線時重置狀態
    // ============================================================
    [HarmonyPatch(typeof(EndGameManager), nameof(EndGameManager.ShowButtons))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static void EndGameManagerShowButtonsPrefix()
    {
        ResetState("EndGameManager.ShowButtons");
    }

    [HarmonyPatch(typeof(InnerNetClient), nameof(InnerNetClient.DisconnectInternal))]
    [HarmonyPrefix]
    private static void DisconnectInternalPrefix()
    {
        ResetState("DisconnectInternal");
    }

    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameJoined))]
    [HarmonyPostfix]
    private static void OnGameJoinedPostfix()
    {
        ResetState("OnGameJoined");
    }

    private static void ResetState(string source)
    {
        if (Enabled || _isScanAnimActive)
        {
            Logger.Info($"[{Tag}] {source}：重設掃描狀態", Tag);
        }

        Enabled = false;
        _isScanAnimActive = false;
    }

    // ============================================================
    // 4. 對外 API
    // ============================================================
    internal static void EnableScanner()
    {
        Enabled = true;
        Logger.Info($"[{Tag}] EnableScanner()", Tag);
    }

    internal static void DisableScanner()
    {
        Enabled = false;
        Logger.Info($"[{Tag}] DisableScanner()", Tag);
    }

    internal static void ToggleScanner()
    {
        Enabled = !Enabled;
        Logger.Info($"[{Tag}] ToggleScanner() -> {Enabled}", Tag);
    }

    // ============================================================
    // 5. 核心：強制設定掃描狀態
    //    移植自 MalumMenu.Utils.ForceSetScanner()
    // ============================================================
    internal static void ForceSetScanner(PlayerControl player, bool toggle)
    {
        if (player == null || player.Data == null) return;

        var count = ++player.scannerCount;
        player.SetScanner(toggle, count);

        // 讓其他玩家也看到掃描動畫
        RpcSetScannerMessage rpcMessage = new(player.NetId, toggle, count);
        AmongUsClient.Instance.LateBroadcastReliableMessage(Unsafe.As<IGameDataMessage>(rpcMessage));

        Logger.Info($"[{Tag}] ForceSetScanner：{player.Data.PlayerName} -> {(toggle ? "開始" : "停止")}（count={count}）", Tag);
    }
}