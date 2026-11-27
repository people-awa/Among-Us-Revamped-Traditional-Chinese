using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HarmonyLib;
using InnerNet;
using UnityEngine;

namespace AmongUsRevamped;

/// <summary>
/// 記錄「自己作為主機」時，主動退出大廳的玩家（名字 + 好友 ID + 進入次數）。
/// - 記錄檔：<遊戲目錄>/AUR-DATA/LobbyPlayers.txt（單一檔案）
/// - 只保留最近兩次遊戲啟動的記錄，第三次啟動時清掉最舊的一段。
/// - 只記錄 DisconnectReasons.ExitGame（主動退出）。
/// </summary>
[HarmonyPatch]
internal static class LobbyPlayerLogger
{
    private static readonly string DataDir =
        Path.Combine(Directory.GetCurrentDirectory(), "AUR-DATA");

    private static readonly string LogPath =
        Path.Combine(DataDir, "LobbyPlayers.txt");

    private const string SessionSeparator = "=== 記錄大廳進入次數";

    private static readonly Dictionary<int, PlayerSession> Sessions = new();
    private static readonly Dictionary<string, int> JoinCounts = new();
    private static readonly HashSet<string> Written = new();
    private static readonly Dictionary<string, string> NameCache = new();

    private static bool _initialized;
    private static bool _isHost;

    private class PlayerSession
    {
        public string PlayerName;
        public string FriendCode;
        public string Puid;
    }

    // ============================================================
    // 遊戲啟動時：保留最近兩段，建立新的當次段落
    // ============================================================
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.Awake))]
    [HarmonyPostfix]
    private static void AmongUsClientAwakePostfix()
    {
        if (_initialized) return;
        _initialized = true;

        try
        {
            if (!Directory.Exists(DataDir))
                Directory.CreateDirectory(DataDir);

            // 讀取舊檔，切割成「段落」
            var sections = new List<string>();
            if (File.Exists(LogPath))
            {
                string old = File.ReadAllText(LogPath, Encoding.UTF8);
                var parts = old.Split(new[] { SessionSeparator }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var p in parts)
                {
                    string trimmed = p.Trim();
                    if (trimmed.Length == 0) continue;
                    sections.Add(SessionSeparator + trimmed);
                }
            }

            // 只保留最近一段（上一次），加上本次會變成兩段
            if (sections.Count > 1)
                sections = sections.GetRange(sections.Count - 1, 1);

            // 加入本次段落
            sections.Add($"{SessionSeparator} === {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n");

            // 寫回
            var sb = new StringBuilder();
            foreach (var s in sections)
            {
                sb.AppendLine(s);
                sb.AppendLine();
            }
            File.WriteAllText(LogPath, sb.ToString(), Encoding.UTF8);

            Sessions.Clear();
            JoinCounts.Clear();
            Written.Clear();
            NameCache.Clear();

            Logger.Info($"[LobbyPlayerLogger] 已保留最近兩段記錄，寫入 {LogPath}", "LobbyPlayerLogger");
        }
        catch (Exception e)
        {
            Logger.Warn($"[LobbyPlayerLogger] 初始化記錄失敗：{e.Message}", "LobbyPlayerLogger");
        }
    }

    // ============================================================
    // 只有自己成為主機時才開始記錄
    // ============================================================
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameJoined))]
    [HarmonyPostfix]
    private static void OnGameJoinedPostfix()
    {
        var client = AmongUsClient.Instance;
        if (client == null) return;

        _isHost = client.AmHost && client.NetworkMode == NetworkModes.OnlineGame;

        if (_isHost)
            Logger.Info("[LobbyPlayerLogger] 自己是主機，開始記錄玩家", "LobbyPlayerLogger");
        else
            Logger.Info("[LobbyPlayerLogger] 自己不是主機，不記錄玩家", "LobbyPlayerLogger");
    }

    // ============================================================
    // 玩家進入：只有主機時記錄
    // ============================================================
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnPlayerJoined))]
    [HarmonyPostfix]
    private static void OnPlayerJoinedPostfix(ClientData data)
    {
        if (!_isHost || data == null) return;

        string name = data.Character?.Data?.PlayerName ?? data.PlayerName ?? "(未知)";
        string friendCode = data.FriendCode ?? "";
        string puid = data.ProductUserId ?? "";

        Sessions[data.Id] = new PlayerSession
        {
            PlayerName = name,
            FriendCode = friendCode,
            Puid = puid
        };

        string key = !string.IsNullOrEmpty(friendCode) ? friendCode
                   : !string.IsNullOrEmpty(puid) ? puid
                   : name;

        if (!JoinCounts.ContainsKey(key)) JoinCounts[key] = 0;
        JoinCounts[key]++;

        NameCache[key] = name;

        Logger.Info($"[LobbyPlayerLogger] 玩家加入：{name} ({key})，第 {JoinCounts[key]} 次", "LobbyPlayerLogger");
    }

    // ============================================================
    // 玩家離開：只有主機、且是主動退出才記錄
    // ============================================================
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnPlayerLeft))]
    [HarmonyPostfix]
    private static void OnPlayerLeftPostfix(ClientData data, DisconnectReasons reason)
    {
        if (!_isHost || data == null) return;

        if (reason != DisconnectReasons.ExitGame)
        {
            Sessions.Remove(data.Id);
            return;
        }

        if (!Sessions.TryGetValue(data.Id, out var session))
        {
            session = new PlayerSession
            {
                PlayerName = data.PlayerName ?? "(未知)",
                FriendCode = data.FriendCode ?? "",
                Puid = data.ProductUserId ?? ""
            };
        }

        Sessions.Remove(data.Id);

        string key = !string.IsNullOrEmpty(session.FriendCode) ? session.FriendCode
                   : !string.IsNullOrEmpty(session.Puid) ? session.Puid
                   : session.PlayerName;

        if (!JoinCounts.TryGetValue(key, out int count))
            count = 1;

        NameCache[key] = session.PlayerName;

        WritePlayerEntry(session.PlayerName, key, count);

        Logger.Info($"[LobbyPlayerLogger] 主動退出：{session.PlayerName} ({key})，進入次數 {count}", "LobbyPlayerLogger");
    }

    // ============================================================
    // 寫入 / 更新玩家區塊（只改「目前這段」）
    // ============================================================
    private static void WritePlayerEntry(string name, string friendId, int joinCount)
    {
        try
        {
            if (!Directory.Exists(DataDir))
                Directory.CreateDirectory(DataDir);

            if (Written.Contains(friendId))
            {
                RewriteCurrentSection();
                return;
            }

            Written.Add(friendId);

            var sb = new StringBuilder();
            sb.AppendLine($"玩家：{name}");
            sb.AppendLine($"好友ID：{friendId}");
            sb.AppendLine($"進入次數：{joinCount}");
            sb.AppendLine();

            File.AppendAllText(LogPath, sb.ToString(), Encoding.UTF8);
        }
        catch (Exception e)
        {
            Logger.Warn($"[LobbyPlayerLogger] 寫入記錄失敗：{e.Message}", "LobbyPlayerLogger");
        }
    }

    // 只重寫「目前這段」，保留前面那一段
    private static void RewriteCurrentSection()
    {
        try
        {
            if (!File.Exists(LogPath)) return;

            string old = File.ReadAllText(LogPath, Encoding.UTF8);
            int lastIndex = old.LastIndexOf(SessionSeparator, StringComparison.Ordinal);

            string prefix;
            if (lastIndex > 0)
                prefix = old.Substring(0, lastIndex);
            else
                prefix = "";

            var sb = new StringBuilder(prefix);
            sb.AppendLine($"{SessionSeparator} === {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine();

            foreach (var key in Written)
            {
                string name = NameCache.TryGetValue(key, out var n) ? n : key;
                int count = JoinCounts.TryGetValue(key, out int c) ? c : 1;

                sb.AppendLine($"玩家：{name}");
                sb.AppendLine($"好友ID：{key}");
                sb.AppendLine($"進入次數：{count}");
                sb.AppendLine();
            }

            File.WriteAllText(LogPath, sb.ToString(), Encoding.UTF8);
        }
        catch (Exception e)
        {
            Logger.Warn($"[LobbyPlayerLogger] 重寫當次記錄失敗：{e.Message}", "LobbyPlayerLogger");
        }
    }
}