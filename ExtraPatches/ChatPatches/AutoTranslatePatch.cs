using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;

namespace AmongUsRevamped;

/// <summary>
/// 自動翻譯聊天（實驗性）。
/// 使用 MyMemory API（官方免費，無需金鑰）。
///
/// 顯示格式：
/// 翻譯自 （玩家名） 的文本。
/// 原文為（對應語言）。
/// （翻譯的文本）
///
/// 只翻譯白名單 8 種語言：en / ja / ko / fr / vi / th / ar / ru。
/// 翻譯只顯示給自己看。
/// 顏色名、玩家名用佔位符保護，翻譯後還原，不會被誤翻。
/// 幽靈玩家的名字會標註「（靈魂）」。
///
/// ★ 本版只修改本檔案，不改 GhostChatPatch.cs。
/// 幽靈訊息的原文 bubble 由 GhostChatPatch 建立後，
/// 我們在 AddChat Postfix 中把剛建立的 bubble 隱藏，再顯示譯文。
/// ★ 可見幽靈聊天關閉時，幽靈訊息由原版正常顯示，不翻譯。
/// ★ 超出翻譯上限時，顯示「超出翻譯上限，翻譯失敗。」
/// </summary>
[HarmonyPatch]
internal static class AutoTranslatePatch
{
    private const string Tag = "AutoTranslate";

    private static readonly Dictionary<string, string> _cache = new();
    private static readonly HttpClient _http = new();
    private static readonly HashSet<string> _pending = new();

    private static int _nextSeq = 0;
    private static int _displaySeq = 0;
    private static readonly Dictionary<int, (string name, string colorHex, string sourceLang, string translated, bool isGhost)> _displayQueue = new();

    private static bool _displaying = false;
    private const float MessageInterval = 2.2f;

    private static bool _isDisplayingTranslation = false;

    // ★ 本次遊戲是否已超出翻譯上限（配額耗盡）
    private static bool _quotaExceededThisSession = false;

    private const string TargetLang = "zh-TW";

    private static readonly string[] ColorNames =
    {
        "red", "blue", "green", "pink", "orange", "yellow", "black", "white",
        "purple", "brown", "cyan", "lime", "maroon", "rose", "banana",
        "gray", "tan", "coral", "fortegreen"
    };

    private static readonly Regex PlaceholderRegex = new(@"\[\[[PC]\d+\]\]", RegexOptions.Compiled);

    // ============================================================
    // 1. AddChat Prefix：攔截「非幽靈」的原文
    //    （幽靈訊息的原文攔截由 GhostChatPatch 負責，我們改用 Postfix 隱藏）
    // ============================================================
    [HarmonyPatch(typeof(ChatController), nameof(ChatController.AddChat))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First + 10)]
    private static bool AddChatPrefix(ChatController __instance, PlayerControl sourcePlayer, ref string chatText)
    {
        if (_isDisplayingTranslation) return true;

        if (!Main.AutoTranslateEnabled.Value) return true;
        if (string.IsNullOrWhiteSpace(chatText)) return true;
        if (sourcePlayer == null) return true;
        if (sourcePlayer == PlayerControl.LocalPlayer) return true;
        if (chatText.TrimStart().StartsWith("/")) return true;

        // 幽靈訊息：不在 Prefix 處理（讓 GhostChatPatch 建 bubble，我們在 Postfix 隱藏）
        bool isGhostMessage = sourcePlayer.Data != null
            && sourcePlayer.Data.IsDead
            && PlayerControl.LocalPlayer?.Data != null
            && !PlayerControl.LocalPlayer.Data.IsDead;

        if (isGhostMessage) return true;

        var (protectedText, termMap) = ProtectTerms(chatText);
        string detectText = PlaceholderRegex.Replace(protectedText, "").Trim();
        string sourceLang = DetectSourceLang(detectText);
        if (sourceLang == null) return true;

        if (_cache.TryGetValue(chatText, out string cached))
        {
            ShowTranslationToLocal(sourcePlayer, chatText, sourceLang, cached, false);
            return false;
        }

        if (_pending.Contains(chatText)) return false;

        _pending.Add(chatText);
        _ = TranslateAsync(chatText, sourcePlayer, sourceLang, protectedText, termMap, false);

        return false;
    }

    // ============================================================
    // 2. AddChat Postfix：處理幽靈訊息
    //    ★ 只有「可見幽靈聊天」開啟時才處理
    // ============================================================
    [HarmonyPatch(typeof(ChatController), nameof(ChatController.AddChat))]
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    private static void AddChatPostfix(ChatController __instance, PlayerControl sourcePlayer, string chatText)
    {
        if (_isDisplayingTranslation) return;

        if (!Main.AutoTranslateEnabled.Value) return;
        if (string.IsNullOrWhiteSpace(chatText)) return;
        if (sourcePlayer == null) return;
        if (sourcePlayer == PlayerControl.LocalPlayer) return;
        if (chatText.TrimStart().StartsWith("/")) return;

        // ★ 關鍵：可見幽靈聊天關閉時，幽靈訊息由原版正常顯示，不翻譯
        if (!Main.canseeghostchat.Value) return;

        // 只處理幽靈訊息
        bool isGhostMessage = sourcePlayer.Data != null
            && sourcePlayer.Data.IsDead
            && PlayerControl.LocalPlayer?.Data != null
            && !PlayerControl.LocalPlayer.Data.IsDead;

        if (!isGhostMessage) return;

        var (protectedText, termMap) = ProtectTerms(chatText);
        string detectText = PlaceholderRegex.Replace(protectedText, "").Trim();
        string sourceLang = DetectSourceLang(detectText);
        if (sourceLang == null) return;   // 不會被翻譯 → 保留 GhostChat 建好的原文 bubble

        // ★ 隱藏剛被 GhostChat 建立的原文 bubble
        HideLastBubble(__instance);

        if (_cache.TryGetValue(chatText, out string cached))
        {
            ShowTranslationToLocal(sourcePlayer, chatText, sourceLang, cached, true);
            return;
        }

        if (_pending.Contains(chatText)) return;

        _pending.Add(chatText);
        _ = TranslateAsync(chatText, sourcePlayer, sourceLang, protectedText, termMap, true);
    }

    // ============================================================
    // 2-1. 隱藏 scroller.Inner 的最後一個子物件（剛建立的原文 bubble）
    // ============================================================
    private static void HideLastBubble(ChatController __instance)
    {
        try
        {
            if (__instance?.scroller?.Inner == null) return;

            int count = __instance.scroller.Inner.childCount;
            if (count <= 0) return;

            var last = __instance.scroller.Inner.GetChild(count - 1);
            if (last == null) return;

            new LateTask(() =>
            {
                try
                {
                    if (last == null) return;
                    var go = last.gameObject;
                    if (go == null) return;
                    go.SetActive(false);
                    Logger.Info($"[{Tag}] 已隱藏幽靈原文 bubble（{go.name}）", Tag);
                }
                catch { }
            }, 0f, "AutoTranslateHideBubble");
        }
        catch (Exception e)
        {
            Logger.Warn($"[{Tag}] 隱藏 bubble 失敗：{e.Message}", Tag);
        }
    }

    // ============================================================
    // 3. 异步翻译
    // ============================================================
    private static async Task TranslateAsync(
        string original,
        PlayerControl sourcePlayer,
        string sourceLang,
        string protectedText,
        Dictionary<string, string> termMap,
        bool isGhost)
    {
        try
        {
            string trimmed = original.Trim();

            // ★ 本次遊戲已超出翻譯上限 → 顯示失敗提示，不再呼叫 API
            if (_quotaExceededThisSession)
            {
                Logger.Warn($"[{Tag}] 已超出翻譯上限，跳過翻譯：{trimmed}", Tag);
                new LateTask(() =>
                {
                    DisplayQuotaExceededNotice(sourcePlayer, isGhost);
                }, 0f, "AutoTranslateQuotaNotice");
                return;
            }

            string withoutPlaceholders = PlaceholderRegex.Replace(protectedText, "").Trim();
            if (withoutPlaceholders.Length < 2 || IsOnlyEmoji(withoutPlaceholders))
            {
                Logger.Info($"[{Tag}] 整句為顏色/玩家名，跳過翻譯：{trimmed}", Tag);
                _pending.Remove(original);
                return;
            }

            var rawResult = await CallMyMemory(protectedText, sourceLang, TargetLang);

            // ★ 呼叫後若發現配額耗盡，顯示失敗提示
            if (_quotaExceededThisSession)
            {
                new LateTask(() =>
                {
                    DisplayQuotaExceededNotice(sourcePlayer, isGhost);
                }, 0f, "AutoTranslateQuotaNotice");
                return;
            }

            if (!string.IsNullOrEmpty(rawResult))
            {
                string result = RestoreTerms(rawResult, termMap);

                if (result != trimmed)
                {
                    _cache[original] = result;

                    new LateTask(() =>
                    {
                        ShowTranslationToLocal(sourcePlayer, original, sourceLang, result, isGhost);
                        Logger.Info($"[{Tag}] 翻譯：{trimmed} → {result}（{sourceLang} → {TargetLang}）" + (isGhost ? " [幽靈]" : ""), Tag);
                    }, 0f, "AutoTranslateDisplay");
                }
            }
        }
        catch (Exception e)
        {
            Logger.Warn($"[{Tag}] 翻譯失敗：{e.Message}", Tag);
        }
        finally
        {
            _pending.Remove(original);
        }
    }

    // ============================================================
    // 4. 加入顯示佇列
    // ============================================================
    private static void ShowTranslationToLocal(PlayerControl originalSource, string originalText, string sourceLang, string translated, bool isGhost)
    {
        try
        {
            if (PlayerControl.LocalPlayer?.Data == null) return;

            string playerName = originalSource?.Data?.PlayerName ?? "未知玩家";
            string colorHex = "#FFFFFF";
            try
            {
                Color c = originalSource.Data.Color;
                colorHex = $"#{ColorUtility.ToHtmlStringRGB(c)}";
            }
            catch { }

            int seq = _nextSeq++;
            _displayQueue[seq] = (playerName, colorHex, sourceLang, translated, isGhost);

            Logger.Info($"[{Tag}] 排入顯示佇列 seq={seq}，語言={sourceLang}，幽靈={isGhost}，佇列大小={_displayQueue.Count}", Tag);

            if (!_displaying)
            {
                _displaying = true;
                TryDisplayNext(0f);
            }
        }
        catch (Exception e)
        {
            Logger.Warn($"[{Tag}] 加入顯示佇列失敗：{e.Message}", Tag);
        }
    }

    // ============================================================
    // 5. 依序顯示
    // ============================================================
    private static void TryDisplayNext(float delay)
    {
        new LateTask(() => DoDisplayNext(), delay, "AutoTranslateDisplayNext");
    }

    private static void DoDisplayNext()
    {
        try
        {
            if (!_displayQueue.TryGetValue(_displaySeq, out var entry))
            {
                if (_displayQueue.Count == 0)
                {
                    _displaying = false;
                    return;
                }

                _displaySeq = _displayQueue.Keys.Min();
                if (!_displayQueue.TryGetValue(_displaySeq, out entry))
                {
                    _displaying = false;
                    return;
                }
            }

            _displayQueue.Remove(_displaySeq);
            _displaySeq++;

            Logger.Info($"[{Tag}] 顯示 seq={_displaySeq - 1}，剩餘佇列={_displayQueue.Count}", Tag);

            DisplayEntry(entry.name, entry.colorHex, entry.sourceLang, entry.translated, entry.isGhost);

            if (_displayQueue.Count > 0)
                TryDisplayNext(MessageInterval);
            else
                _displaying = false;
        }
        catch (Exception e)
        {
            Logger.Warn($"[{Tag}] 顯示翻譯失敗：{e.Message}", Tag);
            _displaying = false;
        }
    }

    // ============================================================
    // 6. 實際顯示
    // ============================================================
    private static void DisplayEntry(string playerName, string colorHex, string sourceLang, string translated, bool isGhost)
    {
        try
        {
            if (PlayerControl.LocalPlayer?.Data == null) return;

            string langName = GetLanguageDisplayName(sourceLang);
            string displayName = isGhost ? $"{playerName}（靈魂）" : playerName;

            string displayText =
                $"<color=#AAAAAA>翻譯自 <b><color={colorHex}>{displayName}</color></b> 的文本。</color>\n" +
                $"<color=#AAAAAA>原文為（<color=#FFD700>{langName}</color>）。</color>\n" +
                $"<color=#00FFFF>{translated}</color>";

            Logger.Info($"[{Tag}] DisplayEntry 顯示：{displayText}", Tag);

            _isDisplayingTranslation = true;
            try
            {
                HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer, displayText);
            }
            finally
            {
                _isDisplayingTranslation = false;
            }
        }
        catch (Exception e)
        {
            Logger.Warn($"[{Tag}] 顯示翻譯失敗：{e.Message}", Tag);
            _isDisplayingTranslation = false;
        }
    }

    // ============================================================
    // 6-1. 配額耗盡提示（只顯示給自己）
    // ============================================================
    private static void DisplayQuotaExceededNotice(PlayerControl originalSource, bool isGhost)
    {
        try
        {
            if (PlayerControl.LocalPlayer?.Data == null) return;

            string playerName = originalSource?.Data?.PlayerName ?? "未知玩家";
            string colorHex = "#FFFFFF";
            try
            {
                Color c = originalSource.Data.Color;
                colorHex = $"#{ColorUtility.ToHtmlStringRGB(c)}";
            }
            catch { }

            string displayName = isGhost ? $"{playerName}（靈魂）" : playerName;

            string displayText =
                $"<color=#AAAAAA>翻譯自 <b><color={colorHex}>{displayName}</color></b> 的文本。</color>\n" +
                $"<color=#FF4500>超出翻譯上限，翻譯失敗。</color>";

            _isDisplayingTranslation = true;
            try
            {
                HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer, displayText);
            }
            finally
            {
                _isDisplayingTranslation = false;
            }
        }
        catch (Exception e)
        {
            Logger.Warn($"[{Tag}] 顯示配額耗盡提示失敗：{e.Message}", Tag);
            _isDisplayingTranslation = false;
        }
    }

    private static string GetLanguageDisplayName(string langCode)
    {
        return langCode switch
        {
            "en" => "英語",
            "ja" => "日語",
            "ko" => "韓語",
            "fr" => "法語",
            "vi" => "越南語",
            "th" => "泰語",
            "ar" => "阿拉伯語",
            "ru" => "俄語",
            _    => "未知語言"
        };
    }

    // ============================================================
    // 7. 快速顯示（供外部調用）
    // ============================================================
    internal static void ShowQuickNotice(string name, string colorHex, string message)
    {
        try
        {
            if (PlayerControl.LocalPlayer?.Data == null) return;

            string displayText =
                $"<color=#AAAAAA><b><color={colorHex}>{name}</color></b>：</color>" +
                $"<color=#00FFFF>{message}</color>";

            _isDisplayingTranslation = true;
            try
            {
                HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer, displayText);
            }
            finally
            {
                _isDisplayingTranslation = false;
            }
        }
        catch { }
    }

    // ============================================================
    // 8. 保護 / 還原
    // ============================================================
    private static (string protectedText, Dictionary<string, string> map) ProtectTerms(string text)
    {
        var map = new Dictionary<string, string>();
        string result = text;

        var playerNames = new List<string>();
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (p == null || p.Data == null) continue;
            string n = p.Data.PlayerName;
            if (string.IsNullOrEmpty(n)) continue;
            playerNames.Add(n);
        }
        playerNames.Sort((a, b) => b.Length.CompareTo(a.Length));

        int pIdx = 0;
        foreach (var name in playerNames)
        {
            int start = 0;
            while (true)
            {
                int idx = result.IndexOf(name, start, StringComparison.OrdinalIgnoreCase);
                if (idx < 0) break;

                string ph = $"[[P{pIdx}]]";
                map[ph] = result.Substring(idx, name.Length);
                result = result.Remove(idx, name.Length).Insert(idx, ph);
                start = idx + ph.Length;
                pIdx++;
            }
        }

        int cIdx = 0;
        foreach (var color in ColorNames)
        {
            int start = 0;
            while (true)
            {
                int idx = result.IndexOf(color, start, StringComparison.OrdinalIgnoreCase);
                if (idx < 0) break;

                bool prevOk = idx == 0 || !char.IsLetter(result[idx - 1]);
                int end = idx + color.Length;
                bool nextOk = end >= result.Length || !char.IsLetter(result[end]);

                if (!prevOk || !nextOk)
                {
                    start = idx + color.Length;
                    continue;
                }

                int numEnd = end;
                while (numEnd < result.Length && char.IsDigit(result[numEnd])) numEnd++;

                string matched = result.Substring(idx, numEnd - idx);
                string ph = $"[[C{cIdx}]]";
                map[ph] = matched;
                result = result.Remove(idx, matched.Length).Insert(idx, ph);
                start = idx + ph.Length;
                cIdx++;
            }
        }

        return (result, map);
    }

    private static string RestoreTerms(string translated, Dictionary<string, string> map)
    {
        if (map == null || map.Count == 0) return translated;

        string result = translated;
        foreach (var kv in map)
            result = result.Replace(kv.Key, kv.Value);

        return result;
    }

    // ============================================================
    // 9. 語言偵測
    // ============================================================
    private static string DetectSourceLang(string text)
    {
        if (string.IsNullOrEmpty(text)) return null;

        if (ContainsChinese(text)) return null;

        if (text.Any(c => c >= 0x3040 && c <= 0x30FF)) return "ja";
        if (text.Any(c => c >= 0xAC00 && c <= 0xD7AF)) return "ko";
        if (text.Any(c => c >= 0x0E00 && c <= 0x0E7F)) return "th";
        if (text.Any(c => c >= 0x0600 && c <= 0x06FF)) return "ar";
        if (text.Any(c => c >= 0x0400 && c <= 0x04FF)) return "ru";
        if (ContainsVietnameseChars(text)) return "vi";
        if (ContainsFrenchChars(text)) return "fr";

        if (text.Any(c => (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z')))
            return "en";

        return null;
    }

    private static bool ContainsChinese(string text)
    {
        if (string.IsNullOrEmpty(text)) return false;

        foreach (char c in text)
        {
            if (c >= 0x4E00 && c <= 0x9FFF) return true;
            if (c >= 0x3400 && c <= 0x4DBF) return true;
            if (c >= 0xF900 && c <= 0xFAFF) return true;
        }
        return false;
    }

    private static bool ContainsVietnameseChars(string text)
    {
        const string viChars = "ăâđơưĂÂĐƠƯ";
        if (text.IndexOfAny(viChars.ToCharArray()) >= 0) return true;
        if (text.Any(c => c >= 0x1EA0 && c <= 0x1EF9)) return true;
        return false;
    }

    private static bool ContainsFrenchChars(string text)
    {
        const string frChars = "éèêàâçùûïëüÿœæÉÈÊÀÂÇÙÛÏËÜŸŒÆ";
        return text.IndexOfAny(frChars.ToCharArray()) >= 0;
    }

    // ============================================================
    // 10. MyMemory API
    // ============================================================
    private static async Task<string> CallMyMemory(string text, string sourceLang, string targetLang)
    {
        try
        {
            if (Encoding.UTF8.GetByteCount(text) > 450)
            {
                while (Encoding.UTF8.GetByteCount(text) > 400)
                    text = text[..^1];
            }

            string langPair = $"{sourceLang}|{targetLang}";
            string url = $"https://api.mymemory.translated.net/get?q={Uri.EscapeDataString(text)}&langpair={langPair}";

            var response = await _http.GetAsync(url);

            // ★ 先檢查 HTTP 狀態碼：403 / 429 通常代表配額耗盡或限流
            int httpCode = (int)response.StatusCode;
            if (httpCode == 403 || httpCode == 429)
            {
                Logger.Warn($"[{Tag}] MyMemory 配額耗盡或限流（HTTP {httpCode}）", Tag);
                _quotaExceededThisSession = true;
                return null;
            }

            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);

            if (doc.RootElement.TryGetProperty("responseStatus", out var status))
            {
                int statusCode = status.GetInt32();
                if (statusCode != 200)
                {
                    // ★ 403 / 429 通常代表配額耗盡或限流
                    if (statusCode == 403 || statusCode == 429)
                    {
                        Logger.Warn($"[{Tag}] MyMemory 配額耗盡或限流（status={statusCode}）", Tag);
                        _quotaExceededThisSession = true;
                    }
                    else
                    {
                        Logger.Warn($"[{Tag}] MyMemory 返回錯誤狀態：{statusCode}", Tag);
                    }
                    return null;
                }
            }

            if (doc.RootElement.TryGetProperty("responseData", out var data)
                && data.TryGetProperty("translatedText", out var translated))
            {
                string result = translated.GetString();

                if (!string.IsNullOrEmpty(result))
                {
                    // ★ MyMemory 配額耗盡時會在 translatedText 塞警告字串
                    if (result.Contains("MYMEMORY WARNING", StringComparison.OrdinalIgnoreCase)
                        || result.Contains("QUERY LENGTH LIMIT", StringComparison.OrdinalIgnoreCase)
                        || result.Contains("You used all the allowed usage", StringComparison.OrdinalIgnoreCase)
                        || result.Contains("ALL AVAILABLE FREE TRANSLATIONS FOR TODAY", StringComparison.OrdinalIgnoreCase))
                    {
                        Logger.Warn($"[{Tag}] MyMemory 配額耗盡（translatedText 含警告）", Tag);
                        _quotaExceededThisSession = true;
                        return null;
                    }

                    if (result != text)
                        return result;
                }
            }

            return null;
        }
        catch (Exception e)
        {
            Logger.Warn($"[{Tag}] MyMemory 請求失敗：{e.Message}", Tag);
            return null;
        }
    }

    // ============================================================
    // 11. 工具
    // ============================================================
    private static bool IsOnlyEmoji(string text)
    {
        foreach (char c in text)
        {
            if (char.IsLetterOrDigit(c)) return false;
        }
        return true;
    }

    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameJoined))]
    [HarmonyPostfix]
    private static void OnGameJoinedPostfix()
    {
        _cache.Clear();
        _pending.Clear();
        _displayQueue.Clear();
        _nextSeq = 0;
        _displaySeq = 0;
        _displaying = false;
        _isDisplayingTranslation = false;
        _quotaExceededThisSession = false;   // ★ 重置配額狀態
        Logger.Info($"[{Tag}] 已清理翻譯緩存與顯示佇列", Tag);
    }
}