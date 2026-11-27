using AmongUs.GameOptions;
using Hazel;
using InnerNet;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace AmongUsRevamped;

/// <summary>
/// 當符合好友 ID 的玩家進入大廳時，發送歡迎訊息。
/// 使用原有的 AUR-DATA/VIP.txt、Moderator.txt、Admin.txt。
///
/// 發送策略：
/// - 同一房間內每位有權限玩家只歡迎一次。
/// - 多名玩家連續進入時，依佇列順序延遲發送，彼此間隔 2.2 秒。
/// - 若主機目前正在發送其他訊息（WaitingForChat），會延後重試，
///   避免與主機自己的 ChatCommand / ModeratorChatCommand 撞在一起。
/// - 重開房間時清空狀態並重新載入權限名單。
/// </summary>
[HarmonyPatch]
internal static class WelcomeChat
{
    private static readonly string VIPPath       = $"{BanManager.DataPath}/AUR-DATA/VIP.txt";
    private static readonly string ModeratorPath = $"{BanManager.DataPath}/AUR-DATA/Moderator.txt";
    private static readonly string AdminPath     = $"{BanManager.DataPath}/AUR-DATA/Admin.txt";

    private static readonly HashSet<string> VIPList       = new();
    private static readonly HashSet<string> ModeratorList = new();
    private static readonly HashSet<string> AdminList     = new();

    private static bool _loaded = false;

    // 同一房間內已歡迎過的玩家（好友代碼）
    private static readonly HashSet<string> AlreadyWelcomed = new();

    // 待發送的歡迎訊息佇列（按進入順序）
    private static readonly Queue<string> PendingMessages = new();

    // 是否正在發送流程中（避免重入）
    private static bool _sending = false;

    // 兩條訊息之間的間隔
    private const float MessageInterval = 2.2f;

    // 條件不滿足時的重試間隔
    private const float RetryInterval = 0.5f;

    // ============================================================
    // 檔案讀寫
    // ============================================================
    private static void EnsureLoaded(bool force = false)
    {
        if (_loaded && !force) return;

        _loaded = true;

        VIPList.Clear();
        ModeratorList.Clear();
        AdminList.Clear();

        try
        {
            LoadFile(VIPPath, VIPList);
            LoadFile(ModeratorPath, ModeratorList);
            LoadFile(AdminPath, AdminList);

            Logger.Info(
                $"[WelcomeChat] 已載入權限名單：VIP={VIPList.Count}，Moderator={ModeratorList.Count}，Admin={AdminList.Count}",
                "WelcomeChat");
        }
        catch (Exception ex)
        {
            Logger.Exception(ex, "WelcomeChat");
        }
    }

    private static void LoadFile(string path, HashSet<string> set)
    {
        if (!File.Exists(path)) return;

        foreach (var line in File.ReadAllLines(path))
        {
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#")) continue;
            set.Add(line.Trim());
        }
    }

    // ============================================================
    // 加入 / 重開房間時：清空狀態並重新載入權限名單
    // ============================================================
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameJoined))]
    [HarmonyPostfix]
    private static void OnGameJoinedPostfix()
    {
        if (!AmongUsClient.Instance.AmHost) return;

        AlreadyWelcomed.Clear();
        PendingMessages.Clear();
        _sending = false;

        EnsureLoaded(force: true);

        Logger.Info("[WelcomeChat] 重設歡迎狀態與權限名單", "WelcomeChat");
    }

    // ============================================================
    // 玩家進入大廳時，加入歡迎訊息佇列
    // ============================================================
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnPlayerJoined))]
    [HarmonyPostfix]
    private static void OnPlayerJoinedPostfix([HarmonyArgument(0)] ClientData client)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        if (client == null) return;

        EnsureLoaded();

        string friendCode = client.FriendCode;
        if (string.IsNullOrEmpty(friendCode))
        {
            Logger.Info($"[WelcomeChat] {client.PlayerName} 沒有好友代碼，跳過歡迎", "WelcomeChat");
            return;
        }

        if (AlreadyWelcomed.Contains(friendCode))
        {
            Logger.Info($"[WelcomeChat] {client.PlayerName} ({friendCode}) 已歡迎過，跳過", "WelcomeChat");
            return;
        }

        string permission = null;

        if (AdminList.Contains(friendCode))
            permission = "超級管理員";
        else if (ModeratorList.Contains(friendCode))
            permission = "管理員";
        else if (VIPList.Contains(friendCode))
            permission = "VIP";

        if (permission == null)
        {
            Logger.Info($"[WelcomeChat] {client.PlayerName} ({friendCode}) 無權限，跳過", "WelcomeChat");
            return;
        }

        string playerName = client.PlayerName;

        string message =
            "【歡迎資訊】\n" +
            $"歡迎 {playerName} 進入此房間！\n" +
            $"此玩家擁有【{permission}】權限！";

        AlreadyWelcomed.Add(friendCode);

        Logger.Info($"[WelcomeChat] 加入歡迎佇列：{playerName} ({friendCode})，權限={permission}", "WelcomeChat");

        PendingMessages.Enqueue(message);

        if (!_sending)
        {
            _sending = true;
            ScheduleNext(MessageInterval);
        }
    }

    // ============================================================
    // 排程下一條訊息的嘗試（可重試）
    // ============================================================
    private static void ScheduleNext(float delay)
    {
        new LateTask(() => TrySendNext(), delay, "WelcomeChat_Send");
    }

    // ============================================================
    // 嘗試發送下一條；若條件不滿足，延後重試
    // ============================================================
    private static void TrySendNext()
    {
        if (PendingMessages.Count == 0)
        {
            _sending = false;
            return;
        }

        // 主機正在發送其他訊息 → 等它發完
        if (OnGameJoinedPatch.WaitingForChat)
        {
            ScheduleNext(RetryInterval);
            return;
        }

        // 不在大廳（已開局或切場景）→ 稍後再試
        if (!Utils.IsLobby)
        {
            ScheduleNext(RetryInterval);
            return;
        }

        string message = PendingMessages.Dequeue();

        if (string.IsNullOrEmpty(message))
        {
            // 空訊息直接跳過，繼續處理下一條
            ScheduleNext(0f);
            return;
        }

        try
        {
            Utils.ModeratorChatCommand(message, "", false);
        }
        catch (Exception ex)
        {
            Logger.Exception(ex, "WelcomeChat");
        }

        // 間隔一段時間再處理下一條
        ScheduleNext(MessageInterval);
    }

    // ============================================================
    // 玩家離開時，從已發送清單移除（備援）
    // ============================================================
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnPlayerLeft))]
    [HarmonyPostfix]
    private static void OnPlayerLeftPostfix([HarmonyArgument(0)] ClientData client)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        if (client == null) return;

        string friendCode = client.FriendCode;
        if (string.IsNullOrEmpty(friendCode)) return;

        AlreadyWelcomed.Remove(friendCode);
    }
}