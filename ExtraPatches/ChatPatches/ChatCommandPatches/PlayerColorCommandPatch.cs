using AmongUs.GameOptions;
using Hazel;
using InnerNet;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace AmongUsRevamped;

/// <summary>
/// /pc 或 /playercolor 指令（好友 ID 版）：
/// 1. 輸入 /pc {好友ID}，記錄該玩家的好友代碼與顏色到 AUR-DATA/PlayerColors.txt
/// 2. 當符合好友代碼的玩家進入大廳時，自動修改其顏色
/// 支援格式：friendcode#0000 或 friendcode（不含 # 部分）
/// </summary>
[HarmonyPatch]
internal static class PlayerColorCommand
{
    private static readonly string FilePath = $"{BanManager.DataPath}/AUR-DATA/PlayerColors.txt";

    // 好友代碼 -> 顏色 ID
    private static readonly Dictionary<string, int> PlayerColors = new();

    private static bool _loaded = false;

    // ============================================================
    // 檔案讀寫
    // ============================================================
    private static void EnsureLoaded()
    {
        if (_loaded) return;
        _loaded = true;

        try
        {
            if (!Directory.Exists($"{BanManager.DataPath}/AUR-DATA"))
                Directory.CreateDirectory($"{BanManager.DataPath}/AUR-DATA");

            if (!File.Exists(FilePath))
            {
                File.WriteAllText(FilePath, "# 這個文件是用來自動設定玩家顏色的。\n# Red：0，Blue：1，Green：2，Pink：3，Orange：4，Yellow：5，Black：6，White：7，Purple：8，Brown：9\nCyan：10，Lime：11，Maroon：12，Rose：13，Banana：14，Gray：15，Tan：16，Coral：17，Fortegreen：18\n# 格式：好友代碼 顏色\n# 例如：friendcode#0000 9\n");
                return;
            }

            foreach (var line in File.ReadAllLines(FilePath))
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#")) continue;

                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2) continue;

                if (int.TryParse(parts[1], out int colorId))
                {
                    PlayerColors[parts[0]] = colorId;
                }
            }
        }
        catch (Exception ex)
        {
            Logger.Exception(ex, "PlayerColorCommand");
        }
    }

    private static void SaveFile()
    {
        try
        {
            var lines = new List<string>
            {
                "# 這個文件是用來自動設定玩家顏色的。\n# Red：0，Blue：1，Green：2，Pink：3，Orange：4，Yellow：5，Black：6，White：7，Purple：8，Brown：9\nCyan：10，Lime：11，Maroon：12，Rose：13，Banana：14，Gray：15，Tan：16，Coral：17，Fortegreen：18\n# 格式：好友代碼 顏色\n# 例如：friendcode#0000 9\n",
            };

            foreach (var kvp in PlayerColors)
            {
                lines.Add($"{kvp.Key} {kvp.Value}");
            }

            File.WriteAllLines(FilePath, lines);
        }
        catch (Exception ex)
        {
            Logger.Exception(ex, "PlayerColorCommand");
        }
    }

    // ============================================================
    // 好友 ID 匹配（支援完整 friendcode#0000 或僅 friendcode）
    // ============================================================
    private static bool IsFriendCodeMatch(string fullCode, string input)
    {
        if (string.IsNullOrEmpty(fullCode) || string.IsNullOrEmpty(input)) return false;

        // 完整匹配
        if (fullCode.Equals(input, StringComparison.OrdinalIgnoreCase)) return true;

        // 輸入不含 #，只比對 # 前面的部分
        if (!input.Contains('#'))
        {
            int hashIndex = fullCode.IndexOf('#');
            string noHash = hashIndex >= 0 ? fullCode[..hashIndex] : fullCode;
            if (noHash.Equals(input, StringComparison.OrdinalIgnoreCase)) return true;
        }

        return false;
    }

    // ============================================================
    // 1. 聊天指令處理：/pc 或 /playercolor
    // ============================================================
    [HarmonyPatch(typeof(ChatController), nameof(ChatController.SendChat))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static bool SendChatPrefix(ChatController __instance)
    {
        string msgtext = __instance.freeChatField.textArea.text.Trim();
        string text = msgtext.ToLower();

        string arg = null;
        if (text.StartsWith("/pc ")) arg = msgtext.Substring(4).Trim();
        else if (text.StartsWith("/playercolor ")) arg = msgtext.Substring(13).Trim();
        else return true;

        if (!AmongUsClient.Instance.AmHost)
        {
            HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer, "非主機端不可使用此指令。");
            __instance.freeChatField.textArea.Clear();
            __instance.freeChatField.textArea.SetText(string.Empty);
            return false;
        }

        if (string.IsNullOrEmpty(arg))
        {
            HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer,
                "請輸入好友 ID，例如 /pc friendcode#0000 或 /pc friendcode。");
            __instance.freeChatField.textArea.Clear();
            __instance.freeChatField.textArea.SetText(string.Empty);
            return false;
        }

        EnsureLoaded();

        // 用好友 ID 精確匹配玩家
        var matches = new List<PlayerControl>();
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (p == null || p.Data == null || p.Data.Disconnected) continue;

            string playerFriendCode = p.Data.FriendCode;
            if (IsFriendCodeMatch(playerFriendCode, arg))
                matches.Add(p);
        }

        if (matches.Count == 0)
        {
            HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer,
                $"找不到好友 ID 符合「{arg}」的玩家。");
            __instance.freeChatField.textArea.Clear();
            __instance.freeChatField.textArea.SetText(string.Empty);
            return false;
        }

        if (matches.Count > 1)
        {
            var codes = new List<string>();
            foreach (var m in matches) codes.Add(m.Data.FriendCode);
            HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer,
                $"找到多個符合的玩家：{string.Join("、", codes)}\n請輸入完整好友 ID（含 #）。");
            __instance.freeChatField.textArea.Clear();
            __instance.freeChatField.textArea.SetText(string.Empty);
            return false;
        }

        var target = matches[0];
        string targetFriendCode = target.Data.FriendCode;
        int colorId = target.Data.DefaultOutfit.ColorId;

        if (string.IsNullOrEmpty(targetFriendCode) || !targetFriendCode.Contains('#'))
        {
            HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer,
                $"無法取得 {target.Data.PlayerName} 的有效好友代碼。");
            __instance.freeChatField.textArea.Clear();
            __instance.freeChatField.textArea.SetText(string.Empty);
            return false;
        }

        PlayerColors[targetFriendCode] = colorId;
        SaveFile();

        HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer,
            $"已記錄：{target.Data.PlayerName}\n好友代碼：{targetFriendCode}\n顏色 ID：{colorId}");

        __instance.freeChatField.textArea.Clear();
        __instance.freeChatField.textArea.SetText(string.Empty);
        return false;
    }

    // ============================================================
    // 2. 玩家進入大廳時，自動套用顏色（延遲執行）
    // ============================================================
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.Start))]
    [HarmonyPostfix]
    private static void PlayerControlStartPostfix(PlayerControl __instance)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        if (__instance == null || __instance.Data == null) return;

        EnsureLoaded();

        string friendCode = __instance.Data.FriendCode;
        if (string.IsNullOrEmpty(friendCode)) return;
        if (!PlayerColors.TryGetValue(friendCode, out int colorId)) return;

        // 只在顏色不同時才修改
        if (__instance.Data.DefaultOutfit.ColorId == colorId) return;

        // 延遲 1.5 秒，確保玩家完全加入大廳
        new LateTask(() =>
        {
            if (__instance == null || __instance.Data == null) return;
            if (!Utils.IsLobby) return;

            __instance.SetColor((byte)colorId);
            __instance.RpcSetColor((byte)colorId);
            __instance.Data.MarkDirty();

            Logger.Info($"Auto-set color for {__instance.Data.PlayerName} ({friendCode}) to {colorId}", "PlayerColor");
        }, 1.5f, $"SetColor_{friendCode}");
    }
}