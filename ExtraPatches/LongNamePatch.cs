using AmongUs.Data;
using HarmonyLib;
using InnerNet;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AmongUsRevamped;

[HarmonyPatch]
internal static class LongNamePatch
{
    private const string Tag = "LongName";
    private const int MaxNameLength = 20;

    // 危险字符：富文本标签（防止名字被用作 <color> 等标签注入）
    private static readonly HashSet<char> BlockedNameChars = new()
    {
        '<', '>', '[', ']'
    };

    // ============================================================
    // 1. 绕过 TextBoxTMP.SetText 的长度限制
    // ============================================================
    [HarmonyPatch(typeof(TextBoxTMP), nameof(TextBoxTMP.SetText))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static void TextBoxTMP_SetText_Prefix(TextBoxTMP __instance, [HarmonyArgument(0)] ref string text)
    {
        if (__instance == null || string.IsNullOrEmpty(text)) return;
        if (!IsNameInputField(__instance)) return;

        // 移除换行符（原版不支持换行，强行插入会崩溃）
        if (text.Contains('\n') || text.Contains('\r'))
        {
            text = text.Replace("\r", "").Replace("\n", "");
            Logger.Info($"[{Tag}] 移除名字中的换行符", Tag);
        }

        if (text.Length > MaxNameLength)
        {
            text = text.Substring(0, MaxNameLength);
            Logger.Info($"[{Tag}] 名字超过 {MaxNameLength} 字符，已截断", Tag);
        }
    }

    // ============================================================
    // 2. 绕过 TextBoxTMP.IsCharAllowed 的字符集限制
    //    允许繁体字、日文、韩文、Emoji；拒绝控制字符和危险字符
    // ============================================================
    [HarmonyPatch(typeof(TextBoxTMP), nameof(TextBoxTMP.IsCharAllowed))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static bool TextBoxTMP_IsCharAllowed_Prefix(TextBoxTMP __instance, ref bool __result)
    {
        if (__instance == null) return true;
        if (!IsNameInputField(__instance)) return true;

        // IME 组字阶段直接放行
        string composition = Input.compositionString;
        if (!string.IsNullOrEmpty(composition))
        {
            __result = true;
            return false;
        }

        string input = Input.inputString;
        if (string.IsNullOrEmpty(input))
        {
            __result = true;
            return false;
        }

        foreach (char c in input)
        {
            // 拒绝所有 C0 控制字符（\b、\r、\n、\t 等）
            // 原版会自己处理退格删除，这里拒绝插入即可
            if (c < 0x20)
            {
                __result = false;
                return false;
            }

            // 拒绝富文本危险字符
            if (BlockedNameChars.Contains(c))
            {
                Logger.Info($"[{Tag}] 封鎖字元：'{(int)c:X4}'", Tag);
                __result = false;
                return false;
            }
        }

        __result = true;
        return false;
    }

    // ============================================================
    // 3. 绕过 PlayerControl.SetName 的长度限制
    //    ★ 参数名 playerName（用 HarmonyArgument 按索引匹配）
    // ============================================================
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.SetName))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static void PlayerControl_SetName_Prefix([HarmonyArgument(0)] ref string playerName)
    {
        if (string.IsNullOrEmpty(playerName)) return;

        // 移除换行
        if (playerName.Contains('\n') || playerName.Contains('\r'))
        {
            playerName = playerName.Replace("\r", "").Replace("\n", "");
        }

        if (playerName.Length > MaxNameLength)
        {
            playerName = playerName.Substring(0, MaxNameLength);
            Logger.Info($"[{Tag}] SetName 名字超过 {MaxNameLength} 字符，已截断", Tag);
        }
    }

    // ============================================================
    // 4. 绕过 NetworkedPlayerInfo.PlayerName 的长度限制
    // ============================================================
    [HarmonyPatch(typeof(NetworkedPlayerInfo), nameof(NetworkedPlayerInfo.PlayerName), MethodType.Setter)]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static void NetworkedPlayerInfo_PlayerName_Prefix(ref string value)
    {
        if (string.IsNullOrEmpty(value)) return;

        if (value.Contains('\n') || value.Contains('\r'))
        {
            value = value.Replace("\r", "").Replace("\n", "");
        }

        if (value.Length > MaxNameLength)
        {
            value = value.Substring(0, MaxNameLength);
            Logger.Info($"[{Tag}] PlayerName 超过 {MaxNameLength} 字符，已截断", Tag);
        }
    }

    // ============================================================
    // 工具方法：判断是否为「名字输入框」
    // ============================================================
    private static bool IsNameInputField(TextBoxTMP textBox)
    {
        if (textBox == null) return false;

        // 必须在大厅或主菜单
        if (AmongUsClient.Instance == null) return false;
        var state = AmongUsClient.Instance.GameState;
        if (state != InnerNetClient.GameStates.Joined && state != InnerNetClient.GameStates.NotJoined)
            return false;

        // 排除聊天框
        try
        {
            var chat = HudManager.InstanceExists ? HudManager.Instance.Chat : null;
            if (chat != null && chat.freeChatField != null && chat.freeChatField.textArea == textBox)
                return false;
        }
        catch { }

        // 排除游戏设置搜索框
        try
        {
            if (GameSettingMenu.Instance != null)
            {
                var searchField = GameSettingMenu.Instance.GetComponentInChildren<TextBoxTMP>();
                if (searchField == textBox) return false;
            }
        }
        catch { }

        // 排除 FreeChatInputField（大厅聊天框）
        try
        {
            var freeChat = textBox.GetComponentInParent<FreeChatInputField>();
            if (freeChat != null) return false;
        }
        catch { }

        return true;
    }
}