using HarmonyLib;
using System.Collections.Generic;
using UnityEngine;

namespace AmongUsRevamped;

/// <summary>
/// 解鎖 Among Us 聊天框對中文與符號的限制。
/// 參考 MalumMenu 的做法：
/// - Patch TextBoxTMP.IsCharAllowed，直接繞過字元過濾（只封鎖 5 個危險字元）
/// - 處理 IME 組字（Input.compositionString），讓中文輸入法正常運作
/// - Patch TextBoxTMP.Update，支援 Ctrl+C / Ctrl+V / Ctrl+X
/// - 保留 AllowSymbols / allowAllCharacters / characterLimit 的備援設定
/// </summary>
[HarmonyPatch]
internal static class ChatInputUnlocker
{
    private const string Tag = "ChatInputUnlocker";

    // 追蹤 TextBoxTMP.SetText 目前正在檢查的字元位置
    private static int _currentCharPos = 0;

    // 是否正在貼上（讓 IsCharAllowed 從剪貼簿讀取，而非 Input.inputString）
    private static bool _isPastingInput = false;

    // 封鎖會破壞輸入或觸發反作弊的字元
    private static readonly HashSet<char> BlockedSymbols = new() { '\b', '\r', '>', '<', '[' };

    // 避免重複 log 的旗標
    private static bool _loggedAttached = false;
    private static bool _loggedFirstCharAllowed = false;
    private static bool _loggedFirstUnlock = false;
    private static bool _loggedFirstUpdate = false;

    // ============================================================
    // 0. 初始化：掛載時印一次 log
    // ============================================================
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Start))]
    [HarmonyPostfix]
    private static void HudManagerStartPostfix()
    {
        if (_loggedAttached) return;
        _loggedAttached = true;

        Logger.Info($"[{Tag}] 已掛載：IsCharAllowed / Update / UpdateCharCount / HudManager.Update", Tag);
        Logger.Info($"[{Tag}] BlockedSymbols = {{ '\\b', '\\r', '>', '<', '[' }}", Tag);
    }

    // ============================================================
    // 1. 複製 / 粘貼 / 剪切（Ctrl+C / Ctrl+V / Ctrl+X）
    // ============================================================
    [HarmonyPatch(typeof(TextBoxTMP), nameof(TextBoxTMP.Update))]
    [HarmonyPostfix]
    private static void TextBoxTMPUpdatePostfix(TextBoxTMP __instance)
    {
        if (!__instance.hasFocus) return;
        if (!IsChatTextBox(__instance)) return;

        if (!_loggedFirstUpdate)
        {
            _loggedFirstUpdate = true;
            Logger.Info($"[{Tag}] TextBoxTMP.Update 首次觸發（聊天框取得焦點）", Tag);
        }

        if (!Input.GetKey(KeyCode.LeftControl) && !Input.GetKey(KeyCode.RightControl)) return;

        if (Input.GetKeyDown(KeyCode.C))
        {
            GUIUtility.systemCopyBuffer = __instance.text;
            Logger.Info($"[{Tag}] Ctrl+C：已複製 {__instance.text.Length} 字元", Tag);
        }

        if (Input.GetKeyDown(KeyCode.V))
        {
            string clipboard = GUIUtility.systemCopyBuffer ?? "";
            Logger.Info($"[{Tag}] Ctrl+V：準備貼上 {clipboard.Length} 字元", Tag);

            _isPastingInput = true;
            try
            {
                __instance.SetText(__instance.text + clipboard);
            }
            finally
            {
                _isPastingInput = false;
            }

            Logger.Info($"[{Tag}] Ctrl+V：貼上完成，目前長度 {__instance.text.Length}", Tag);
        }

        if (Input.GetKeyDown(KeyCode.X))
        {
            GUIUtility.systemCopyBuffer = __instance.text;
            Logger.Info($"[{Tag}] Ctrl+X：已剪切 {__instance.text.Length} 字元", Tag);
            __instance.SetText("");
        }
    }

    // ============================================================
    // 2. 解鎖字元限制（含中文全角標點）
    // ============================================================
    [HarmonyPatch(typeof(TextBoxTMP), nameof(TextBoxTMP.IsCharAllowed))]
    [HarmonyPrefix]
    private static bool TextBoxTMPIsCharAllowedPrefix(TextBoxTMP __instance, ref bool __result)
    {
        if (!IsChatTextBox(__instance)) return true;

        if (!_loggedFirstCharAllowed)
        {
            _loggedFirstCharAllowed = true;
            Logger.Info($"[{Tag}] IsCharAllowed 首次觸發（聊天框）", Tag);
        }

        // IME 組字中：直接允許
        string compositionString = Input.compositionString;
        if (compositionString.Length > 0)
        {
            __result = true;
            return false;
        }

        var input = _isPastingInput ? GUIUtility.systemCopyBuffer : Input.inputString;

        if (input.Length == 0)
        {
            __result = true;
            return false;
        }

        string currentText = __instance.text ?? string.Empty;
        int caretPos = Mathf.Clamp(__instance.caretPos, 0, currentText.Length);
        string text = currentText.Insert(caretPos, input);

        _currentCharPos = Mathf.Clamp(_currentCharPos, 0, text.Length - 1);
        char currentChar = text[_currentCharPos];

        if (_currentCharPos >= text.Length - 1)
            _currentCharPos = 0;
        else
            _currentCharPos++;

        if (BlockedSymbols.Contains(currentChar))
        {
            Logger.Warn($"[{Tag}] 封鎖字元：'{currentChar}' (U+{(int)currentChar:X4})", Tag);
            __result = false;
            return false;
        }

        // 非 ASCII 字元只在第一次印一次，避免刷屏
        // （原本每次打字都印，這裡移除）

        __result = true;
        return false;
    }

    // ============================================================
    // 3. 備援：強制維持 AllowSymbols / allowAllCharacters / characterLimit
    // ============================================================
    [HarmonyPatch(typeof(FreeChatInputField), nameof(FreeChatInputField.UpdateCharCount))]
    [HarmonyPostfix]
    private static void UpdateCharCountPostfix(FreeChatInputField __instance)
    {
        if (__instance == null || __instance.textArea == null) return;
        UnlockTextBox(__instance.textArea, "UpdateCharCount");
    }

    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    private static void HudManagerUpdatePostfix()
    {
        if (!HudManager.InstanceExists) return;

        var chat = HudManager.Instance.Chat;
        if (chat == null) return;
        if (chat.freeChatField == null) return;
        if (chat.freeChatField.textArea == null) return;

        UnlockTextBox(chat.freeChatField.textArea, "HudManager.Update");
    }

    // ============================================================
    // 工具方法
    // ============================================================
    private static void UnlockTextBox(TextBoxTMP textBox, string source)
    {
        if (textBox == null) return;

        bool changed = false;

        if (!textBox.allowAllCharacters) { textBox.allowAllCharacters = true; changed = true; }
        if (!textBox.AllowSymbols) { textBox.AllowSymbols = true; changed = true; }
        if (!textBox.AllowEmail) { textBox.AllowEmail = true; changed = true; }
        if (textBox.characterLimit < 200) { textBox.characterLimit = 200; changed = true; }

        if (changed)
        {
            // 只在「第一次」印一次，之後的每幀重新鎖定不再印
            if (!_loggedFirstUnlock)
            {
                _loggedFirstUnlock = true;
                Logger.Info($"[{Tag}] {source}：首次解除聊天框限制 " +
                            $"(allowAllCharacters={textBox.allowAllCharacters}, " +
                            $"AllowSymbols={textBox.AllowSymbols}, " +
                            $"AllowEmail={textBox.AllowEmail}, " +
                            $"characterLimit={textBox.characterLimit})", Tag);
            }
            // ★ 移除 else 分支的 Logger.Info（原本每幀刷屏的來源）
        }
    }

    private static bool IsChatTextBox(TextBoxTMP textBox)
    {
        if (textBox == null) return false;
        if (!HudManager.InstanceExists) return false;

        var chat = HudManager.Instance.Chat;
        if (chat == null) return false;
        if (chat.freeChatField == null) return false;

        return chat.freeChatField.textArea == textBox;
    }
}