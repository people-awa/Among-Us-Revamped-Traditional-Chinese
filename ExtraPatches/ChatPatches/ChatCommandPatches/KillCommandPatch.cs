using AmongUs.GameOptions;
using Hazel;
using InnerNet;
using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

namespace AmongUsRevamped;

/// <summary>
/// 集中處理 /ck 與 /colorkill 指令的所有邏輯：
/// - /ck brown0：擊殺主機自己（顏色 brown，編號 0）
/// - /ck brown1：擊殺第 1 位其他棕色玩家
/// - /ck brown2：擊殺第 2 位其他棕色玩家
/// 補全提示：玩家：（名字） ID：brown0，玩家：（名字） ID：brown1 ...
/// 非主機玩家不可使用此指令。
/// </summary>
[HarmonyPatch]
internal static class KillCommandHelper
{
    private static TextMeshPro HelperText;

    private static readonly string[] ColorNames =
    {
        "red", "blue", "green", "pink", "orange", "yellow", "black", "white",
        "purple", "brown", "cyan", "lime", "maroon", "rose", "banana",
        "gray", "tan", "coral", "fortegreen"
    };

    private static readonly string[] CommandPrefixes = { "/ck ", "/colorkill " };

    private static bool IsOurCommand(string text, out string arg)
    {
        arg = null;
        foreach (var prefix in CommandPrefixes)
        {
            if (text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                arg = text.Substring(prefix.Length).Trim();
                return true;
            }
        }
        return false;
    }

    // 解析輸入：顏色 + 編號（0 = 主機自己）
    private static (string color, int index) ParseArg(string arg)
    {
        arg = arg.Trim().ToLower();

        foreach (var color in ColorNames)
        {
            if (arg == color) return (color, 0);
            if (arg.StartsWith(color))
            {
                string suffix = arg.Substring(color.Length);
                if (int.TryParse(suffix, out int idx) && idx >= 0)
                    return (color, idx);
            }
        }

        return (null, -1);
    }

    private static bool IsColorMatch(PlayerControl p, string color)
    {
        if (p == null || p.Data == null) return false;
        int colorId = p.Data.DefaultOutfit.ColorId;
        if (colorId < 0 || colorId >= ColorNames.Length) return false;
        return ColorNames[colorId].Equals(color, StringComparison.OrdinalIgnoreCase);
    }

    // 擊殺提示用：顯示玩家名字
    private static string DescribeTarget(PlayerControl p)
    {
        if (p == null || p.Data == null) return "未知玩家";
        return $"{p.Data.PlayerName}";
    }

    // 補全提示用：玩家：（名字） ID：brown0
    private static string DescribeForHelper(PlayerControl p, string color, int index)
    {
        if (p == null || p.Data == null) return $"玩家：{color}{index}";
        return $"玩家：{p.Data.PlayerName} ID：{color}{index}";
    }

    // ============================================================
    // 1. 聊天指令處理：攔截本地玩家輸入 /ck 或 /colorkill
    // ============================================================
    [HarmonyPatch(typeof(ChatController), nameof(ChatController.SendChat))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static bool SendChatPrefix(ChatController __instance)
    {
        string msgtext = __instance.freeChatField.textArea.text.Trim();
        string text = msgtext.ToLower();

        if (!IsOurCommand(text, out string arg)) return true;

        if (!Utils.InGame)
        {
            HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer, "請在遊戲開始後使用此指令。");
            __instance.freeChatField.textArea.Clear();
            __instance.freeChatField.textArea.SetText(string.Empty);
            return false;
        }

        if (!AmongUsClient.Instance.AmHost)
        {
            HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer, "非主機端不可使用此指令。");
            __instance.freeChatField.textArea.Clear();
            __instance.freeChatField.textArea.SetText(string.Empty);
            return false;
        }

        if (string.IsNullOrEmpty(arg))
        {
            HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer, "請輸入顏色，例如 /ck brown0 或 /ck brown1。");
            __instance.freeChatField.textArea.Clear();
            __instance.freeChatField.textArea.SetText(string.Empty);
            return false;
        }

        var (color, index) = ParseArg(arg);
        if (color == null || index < 0)
        {
            HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer, $"無效的顏色：{arg}\n可用顏色：{string.Join(", ", ColorNames)}");
            __instance.freeChatField.textArea.Clear();
            __instance.freeChatField.textArea.SetText(string.Empty);
            return false;
        }

        var colorMatches = new List<PlayerControl>();
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (p == null || p.Data == null || p.Data.Disconnected || p.Data.IsDead) continue;
            if (IsColorMatch(p, color)) colorMatches.Add(p);
        }

        if (colorMatches.Count == 0)
        {
            HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer, $"找不到顏色為 {color} 的在線玩家。");
            __instance.freeChatField.textArea.Clear();
            __instance.freeChatField.textArea.SetText(string.Empty);
            return false;
        }

        var self = colorMatches.Find(p => p == PlayerControl.LocalPlayer);
        if (self != null)
        {
            colorMatches.Remove(self);
            colorMatches.Insert(0, self);
        }

        PlayerControl target = null;
        if (index == 0)
        {
            target = self;
            if (target == null)
            {
                HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer, $"你不是顏色為 {color} 的玩家，無法用 {color}0 擊殺自己。");
                __instance.freeChatField.textArea.Clear();
                __instance.freeChatField.textArea.SetText(string.Empty);
                return false;
            }
        }
        else
        {
            var others = colorMatches.FindAll(p => p != PlayerControl.LocalPlayer);
            if (others.Count == 0)
            {
                HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer, $"找不到其他顏色為 {color} 的玩家。");
                __instance.freeChatField.textArea.Clear();
                __instance.freeChatField.textArea.SetText(string.Empty);
                return false;
            }
            if (index > others.Count)
            {
                HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer, $"顏色 {color} 的其他玩家只有 {others.Count} 位，沒有第 {index} 位。");
                __instance.freeChatField.textArea.Clear();
                __instance.freeChatField.textArea.SetText(string.Empty);
                return false;
            }
            target = others[index - 1];
        }

        PlayerControl.LocalPlayer.RpcMurderPlayer(target, true);
        HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer, $"已擊殺：{DescribeTarget(target)}");

        __instance.freeChatField.textArea.Clear();
        __instance.freeChatField.textArea.SetText(string.Empty);
        return false;
    }

    // ============================================================
    // 2. RPC 端處理：只允許主機自己使用
    // ============================================================
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.HandleRpc))]
    [HarmonyPrefix]
    private static void HandleRpcPrefix(PlayerControl __instance, [HarmonyArgument(0)] byte callId, [HarmonyArgument(1)] MessageReader reader)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        if ((RpcCalls)callId != RpcCalls.SendChat) return;

        MessageReader subReader = MessageReader.Get(reader);
        string msgtext = subReader.ReadString();
        string text = msgtext.ToLower();

        if (!IsOurCommand(text, out string arg)) return;

        // 只允許主機自己使用此指令
        if (__instance != PlayerControl.LocalPlayer)
        {
            Utils.ModeratorChatCommand("非主機端不可使用此指令。", "", false);
            return;
        }

        if (!Utils.InGame)
        {
            Utils.ModeratorChatCommand("請在遊戲開始後使用此指令。", "", false);
            return;
        }

        if (string.IsNullOrEmpty(arg))
        {
            Utils.ModeratorChatCommand("請輸入顏色，例如 /ck brown0 或 /ck brown1。", "", false);
            return;
        }

        var (color, index) = ParseArg(arg);
        if (color == null || index < 0)
        {
            Utils.ModeratorChatCommand($"無效的顏色：{arg}\n可用顏色：{string.Join(", ", ColorNames)}", "", false);
            return;
        }

        var colorMatches = new List<PlayerControl>();
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (p == null || p.Data == null || p.Data.Disconnected || p.Data.IsDead) continue;
            if (IsColorMatch(p, color)) colorMatches.Add(p);
        }

        if (colorMatches.Count == 0)
        {
            Utils.ModeratorChatCommand($"找不到顏色為 {color} 的在線玩家。", "", false);
            return;
        }

        var self = colorMatches.Find(p => p == PlayerControl.LocalPlayer);
        if (self != null)
        {
            colorMatches.Remove(self);
            colorMatches.Insert(0, self);
        }

        PlayerControl target = null;
        if (index == 0)
        {
            target = self;
            if (target == null)
            {
                Utils.ModeratorChatCommand($"你不是顏色為 {color} 的玩家，無法用 {color}0 擊殺自己。", "", false);
                return;
            }
        }
        else
        {
            var others = colorMatches.FindAll(p => p != PlayerControl.LocalPlayer);
            if (others.Count == 0)
            {
                Utils.ModeratorChatCommand($"找不到其他顏色為 {color} 的玩家。", "", false);
                return;
            }
            if (index > others.Count)
            {
                Utils.ModeratorChatCommand($"顏色 {color} 的其他玩家只有 {others.Count} 位，沒有第 {index} 位。", "", false);
                return;
            }
            target = others[index - 1];
        }

        PlayerControl.LocalPlayer.RpcMurderPlayer(target, true);
        Utils.ModeratorChatCommand($"已擊殺：{DescribeTarget(target)}", "", false);
    }

    // ============================================================
    // 3. 顏色補全：輸入 /ck 或 /colorkill 時顯示虛影提示
    // ============================================================
    [HarmonyPatch(typeof(TextBoxTMP), nameof(TextBoxTMP.SetText))]
    [HarmonyPostfix]
    private static void SetTextPostfix(TextBoxTMP __instance)
    {
        if (!HudManager.InstanceExists
            || HudManager.Instance.Chat == null
            || HudManager.Instance.Chat.freeChatField == null
            || HudManager.Instance.Chat.freeChatField.textArea == null
            || __instance != HudManager.Instance.Chat.freeChatField.textArea)
            return;

        if (!AmongUsClient.Instance.AmHost)
        {
            if (HelperText != null) HelperText.enabled = false;
            return;
        }

        if (!HelperText)
        {
            HelperText = UnityEngine.Object.Instantiate(__instance.outputText, __instance.outputText.transform.parent);
            HelperText.name = "KillHelperText";
            HelperText.color = new Color(0.7f, 0.7f, 0.7f, 0.7f);
            HelperText.transform.localPosition = __instance.outputText.transform.localPosition;
            HelperText.enabled = false;
            HelperText.fontSharedMaterial = new Material(__instance.outputText.fontSharedMaterial);
        }

        string t = __instance.text;

        if (string.IsNullOrEmpty(t) || !IsOurCommand(t.ToLower(), out string arg))
        {
            HelperText.enabled = false;
            return;
        }

        if (string.IsNullOrEmpty(arg))
        {
            HelperText.text = $"\n\n<size=80%><color=#FFFF00>可用顏色：{string.Join(", ", ColorNames)}</color></size>";
            HelperText.enabled = true;
            return;
        }

        var (color, index) = ParseArg(arg);

        if (color == null)
        {
            HelperText.text = $"\n\n<size=80%><color=#FF0000>無效的顏色</color></size>";
            HelperText.enabled = true;
            return;
        }

        var colorMatches = new List<PlayerControl>();
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (p == null || p.Data == null || p.Data.Disconnected || p.Data.IsDead) continue;
            if (IsColorMatch(p, color)) colorMatches.Add(p);
        }

        if (colorMatches.Count == 0)
        {
            HelperText.text = $"\n\n<size=80%><color=#FF0000>找不到顏色為 {color} 的玩家</color></size>";
            HelperText.enabled = true;
            return;
        }

        var self = colorMatches.Find(p => p == PlayerControl.LocalPlayer);
        if (self != null)
        {
            colorMatches.Remove(self);
            colorMatches.Insert(0, self);
        }

        // 建立提示清單：玩家：（名字） ID：brown0，玩家：（名字） ID：brown1 ...
        var list = new List<string>();
        int otherIndex = 0;
        foreach (var p in colorMatches)
        {
            if (p == PlayerControl.LocalPlayer)
            {
                list.Add(DescribeForHelper(p, color, 0));
            }
            else
            {
                otherIndex++;
                list.Add(DescribeForHelper(p, color, otherIndex));
            }
        }

        HelperText.text = $"\n\n<size=80%><color=#00FF00>{string.Join("，", list)}</color></size>";
        HelperText.enabled = true;
    }
}