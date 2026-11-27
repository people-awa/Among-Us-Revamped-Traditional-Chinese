using HarmonyLib;
using System.Collections.Generic;
using UnityEngine;

namespace AmongUsRevamped;

/// <summary>
/// 聊天歷史記錄（按上下鍵快速重發）。
/// - 記錄所有透過聊天框發送的訊息（含 /指令）
/// - 大廳與遊戲中都可用
/// - 最多保留 30 條，重複訊息自動去重
/// - ↑ 上翻、↓ 下翻、回到草稿
/// </summary>
[HarmonyPatch]
internal static class ChatHistoryPatch
{
    private const string Tag = "ChatHistory";
    private const int MaxHistory = 30;

    private static readonly List<string> History = new();
    private static int _index = -1;
    private static string _draft = "";

    // ============================================================
    // 1. 記錄發送的訊息（包括 /指令）
    //    在 SendChat 的 Prefix 先攔截，抓到原始文字
    // ============================================================
    [HarmonyPatch(typeof(ChatController), nameof(ChatController.SendChat))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static void SendChatPrefix(ChatController __instance)
    {
        if (__instance == null || __instance.freeChatField == null || __instance.freeChatField.textArea == null) return;

        string text = __instance.freeChatField.textArea.text?.Trim() ?? "";

        if (string.IsNullOrEmpty(text))
        {
            _index = -1;
            _draft = "";
            return;
        }

        // 避免重複加入相同訊息
        if (History.Count > 0 && History[^1] == text)
        {
            _index = -1;
            _draft = "";
            return;
        }

        History.Add(text);
        if (History.Count > MaxHistory) History.RemoveAt(0);

        _index = -1;
        _draft = "";

        Logger.Info($"[{Tag}] 記錄訊息 [{History.Count}/{MaxHistory}]：{text}", Tag);
    }

    // ============================================================
    // 2. 上下鍵瀏覽歷史
    // ============================================================
    [HarmonyPatch(typeof(TextBoxTMP), nameof(TextBoxTMP.Update))]
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    private static void TextBoxTMPUpdatePostfix(TextBoxTMP __instance)
    {
        if (__instance == null) return;
        if (!__instance.hasFocus) return;

        // 只處理聊天輸入框
        if (!HudManager.InstanceExists) return;
        var chat = HudManager.Instance.Chat;
        if (chat == null || chat.freeChatField == null || chat.freeChatField.textArea != __instance) return;

        if (History.Count == 0) return;

        // ↑ 上翻
        if (Input.GetKeyDown(KeyCode.UpArrow))
        {
            if (_index == -1)
            {
                _draft = __instance.text ?? "";
                _index = History.Count - 1;
            }
            else if (_index > 0)
            {
                _index--;
            }

            ApplyText(__instance, History[_index]);
            Logger.Info($"[{Tag}] ↑ 上翻到 [{_index}/{History.Count - 1}]：{History[_index]}", Tag);
        }

        // ↓ 下翻
        if (Input.GetKeyDown(KeyCode.DownArrow))
        {
            if (_index == -1) return;

            if (_index < History.Count - 1)
            {
                _index++;
                ApplyText(__instance, History[_index]);
                Logger.Info($"[{Tag}] ↓ 下翻到 [{_index}/{History.Count - 1}]：{History[_index]}", Tag);
            }
            else
            {
                // 回到草稿
                _index = -1;
                ApplyText(__instance, _draft);
                Logger.Info($"[{Tag}] ↓ 回到草稿：{_draft}", Tag);
            }
        }
    }

    // ============================================================
    // 工具：設定 TextBox 文字與光標位置
    // ============================================================
    private static void ApplyText(TextBoxTMP textBox, string text)
    {
        text = text ?? "";

        textBox.SetText(text);
        textBox.caretPos = text.Length;

        try { textBox.outputText.text = text; } catch { }
    }
}