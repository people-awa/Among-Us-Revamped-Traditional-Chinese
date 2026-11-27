using AmongUs.GameOptions;
using Hazel;
using InnerNet;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AmongUsRevamped;

/// <summary>
/// 獨立處理 /pk 與 /playerkill 指令。
/// 支援遊戲結束後在大廳查看上一局擊殺記錄。
/// </summary>
[HarmonyPatch]
internal static class PlayerKillCommand
{
    private static readonly string[] CommandPrefixes = { "/pk", "/playerkill" };

    // 上一局擊殺快照（只存名字與擊殺數，不依賴 PlayerControl）
    private static readonly List<(string Name, int Kills)> LastGameKills = new();

    // 玩家名字快取：PlayerId -> Name（避免快照時 PlayerControl 已銷毀）
    private static readonly Dictionary<byte, string> KnownNames = new();

    // 是否已有本局快照（避免重複快照）
    private static bool _snapshotTaken = false;

    private static bool IsOurCommand(string text)
    {
        foreach (var prefix in CommandPrefixes)
        {
            if (text.Equals(prefix, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    // ============================================================
    // 更新名字快取
    // ============================================================
    private static void RefreshKnownNames()
    {
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (p == null || p.Data == null) continue;
            KnownNames[p.PlayerId] = p.Data.PlayerName;
        }
    }

    // ============================================================
    // 快照：把 killCount 複製到 LastGameKills
    // ============================================================
    private static void SnapshotKills()
    {
        if (_snapshotTaken) return;

        LastGameKills.Clear();

        if (MurderPlayerPatch.killCount == null || MurderPlayerPatch.killCount.Count == 0)
        {
            Logger.Info("[PlayerKillCommand] Snapshot skipped: killCount empty.", "PlayerKillCommand");
            _snapshotTaken = true;
            return;
        }

        // 先刷新名字快取（此時若 PlayerControl 還在，就能補到最新名字）
        RefreshKnownNames();

        foreach (var kv in MurderPlayerPatch.killCount)
        {
            if (kv.Value <= 0) continue;
            string name = KnownNames.TryGetValue(kv.Key, out var n) ? n : $"Player#{kv.Key}";
            LastGameKills.Add((name, kv.Value));
        }

        LastGameKills.Sort((a, b) => b.Kills.CompareTo(a.Kills));
        _snapshotTaken = true;

        Logger.Info($"[PlayerKillCommand] Snapshot saved: {LastGameKills.Count} entries.", "PlayerKillCommand");
    }

    // ============================================================
    // 快照觸發點 1：GameManager.EndGame
    // ============================================================
    [HarmonyPatch(typeof(GameManager), nameof(GameManager.EndGame))]
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    private static void EndGamePostfix()
    {
        SnapshotKills();
    }

    // ============================================================
    // 快照觸發點 2：ShipStatus.OnDestroy（地圖卸載時）
    // ============================================================
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.OnDestroy))]
    [HarmonyPostfix]
    private static void ShipStatusOnDestroyPostfix()
    {
        SnapshotKills();
    }

    // ============================================================
    // 開新局時重置快照狀態並預熱名字快取
    // ============================================================
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    [HarmonyPostfix]
    private static void ShipStatusStartPostfix()
    {
        _snapshotTaken = false;
        KnownNames.Clear();
        RefreshKnownNames();
        Logger.Info("[PlayerKillCommand] New game started, snapshot flag reset.", "PlayerKillCommand");
    }

    // ============================================================
    // 收集擊殺資料：遊戲中讀 killCount，大廳讀快照
    // ============================================================
    private static List<(string Name, int Kills)> CollectKillEntries()
    {
        var entries = new List<(string Name, int Kills)>();

        if (Utils.InGame)
        {
            // 遊戲中：讀當前 killCount
            if (MurderPlayerPatch.killCount == null) return entries;

            RefreshKnownNames();

            foreach (var p in PlayerControl.AllPlayerControls)
            {
                if (p == null || p.Data == null || p.Data.Disconnected) continue;
                if (!MurderPlayerPatch.killCount.TryGetValue(p.PlayerId, out int kills)) continue;
                if (kills <= 0) continue;
                entries.Add((p.Data.PlayerName, kills));
            }

            entries.Sort((a, b) => b.Kills.CompareTo(a.Kills));

            // Fallback：當前 killCount 為空但上局有快照
            if (entries.Count == 0 && LastGameKills.Count > 0)
                entries.AddRange(LastGameKills);
        }
        else
        {
            // 大廳：直接讀快照
            entries.AddRange(LastGameKills);
        }

        return entries;
    }

    // ============================================================
    // 組裝分段訊息
    // ============================================================
    private static List<string> BuildMessageParts(List<(string Name, int Kills)> entries)
    {
        var lines = new List<string>();
        foreach (var e in entries)
            lines.Add($"玩家：{e.Name}\n擊殺數：{SendChatPatch_1.ToChineseNumber(e.Kills)}");

        const int MaxLength = 120;
        const int HeaderReserve = 20;
        int bodyLimit = MaxLength - HeaderReserve;

        var rawParts = new List<string>();
        string remaining = string.Join("\n", lines);

        while (remaining.Length > bodyLimit)
        {
            int splitIndex = remaining.LastIndexOf('\n', bodyLimit);
            if (splitIndex <= 0) splitIndex = bodyLimit;
            rawParts.Add(remaining[..splitIndex]);
            remaining = remaining[(splitIndex + 1)..];
        }
        if (!string.IsNullOrEmpty(remaining)) rawParts.Add(remaining);

        int total = rawParts.Count;
        string title = "擊殺記錄";

        var finalParts = new List<string>();
        for (int i = 0; i < total; i++)
            finalParts.Add($"{title}（{i + 1}/{total}）：\n{rawParts[i]}");

        return finalParts;
    }

    // ============================================================
    // 發送分段訊息
    // ============================================================
    private static void SendParts(List<string> parts, bool isHostSide)
    {
        if (parts.Count == 0) return;

        if (parts.Count == 1)
        {
            if (isHostSide) Utils.ModeratorChatCommand(parts[0], "", false);
            else Utils.ChatCommand(HudManager.Instance.Chat, parts[0], "", false);
            return;
        }

        if (isHostSide) Utils.ModeratorChatCommand(parts[0], parts[1], true);
        else Utils.ChatCommand(HudManager.Instance.Chat, parts[0], parts[1], true);

        if (parts.Count > 2)
        {
            float delay = isHostSide ? 6.6f : 4.4f;
            for (int i = 2; i < parts.Count; i++)
            {
                string part = parts[i];
                new LateTask(() => PlayerControl.LocalPlayer.RpcSendChat(part), delay, $"PlayerKillPart{i}");
                delay += 2.2f;
            }
        }
    }

    // ============================================================
    // 1. 本地端 SendChat
    // ============================================================
    [HarmonyPatch(typeof(ChatController), nameof(ChatController.SendChat))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static bool SendChatPrefix(ChatController __instance)
    {
        string msgtext = __instance.freeChatField.textArea.text.Trim();
        string text = msgtext.ToLower();

        if (!IsOurCommand(text)) return true;
        if (!AmongUsClient.Instance.AmHost) return true;

        var entries = CollectKillEntries();
        if (entries.Count == 0)
        {
            HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer, "沒有擊殺記錄。");
            __instance.freeChatField.textArea.Clear();
            __instance.freeChatField.textArea.SetText(string.Empty);
            return false;
        }

        var parts = BuildMessageParts(entries);
        SendParts(parts, isHostSide: false);

        __instance.freeChatField.textArea.Clear();
        __instance.freeChatField.textArea.SetText(string.Empty);
        return false;
    }

    // ============================================================
    // 2. 主機端 HandleRpc
    // ============================================================
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.HandleRpc))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static void HandleRpcPrefix(PlayerControl __instance, [HarmonyArgument(0)] byte callId, [HarmonyArgument(1)] MessageReader reader)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        if ((RpcCalls)callId != RpcCalls.SendChat) return;

        MessageReader subReader = MessageReader.Get(reader);
        string msgtext = subReader.ReadString();
        string text = msgtext.ToLower();

        if (!IsOurCommand(text)) return;

        var entries = CollectKillEntries();
        if (entries.Count == 0)
        {
            Utils.ModeratorChatCommand("沒有擊殺記錄。", "", false);
            return;
        }

        var parts = BuildMessageParts(entries);
        SendParts(parts, isHostSide: true);
    }
}