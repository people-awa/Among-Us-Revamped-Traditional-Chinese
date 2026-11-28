using AmongUs.GameOptions;
using Hazel;
using InnerNet;
using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

namespace AmongUsRevamped;

[HarmonyPatch(typeof(ChatController), nameof(ChatController.Update))]
internal static class ChatControllerUpdatePatch_1
{
    public static void Postfix(ChatController __instance)
    {
        if (!__instance || !__instance.freeChatField || !__instance.freeChatField.textArea || !__instance.freeChatField.background || __instance.freeChatField.textArea.compoText == null || !__instance.freeChatField.textArea.outputText) return;
        if (!__instance.quickChatField || !__instance.quickChatField.background || __instance.quickChatField.text == null) return;

        if (Main.DarkTheme.Value)
        {
            __instance.freeChatField.background.color = new Color32(40, 40, 40, byte.MaxValue);
            __instance.freeChatField.textArea.compoText.Color(Color.white);
            __instance.freeChatField.textArea.outputText.color = Color.white;

            __instance.quickChatField.background.color = new Color32(40, 40, 40, byte.MaxValue);
            __instance.quickChatField.text.color = Color.white;
        }
        else
        {
            __instance.freeChatField.background.color = Color.white;
            __instance.freeChatField.textArea.compoText.Color(Color.black);
            __instance.freeChatField.textArea.outputText.color = Color.black;

            __instance.quickChatField.background.color = Color.white;
            __instance.quickChatField.text.color = Color.black;
        }
    }
}

[HarmonyPatch(typeof(ChatBubble), nameof(ChatBubble.SetName))]
internal static class ChatBubbleSetNamePatch_1
{
    public static void Postfix(ChatBubble __instance, [HarmonyArgument(2)] bool voted)
    {
        if (!__instance || !__instance.playerInfo || !__instance.playerInfo.Object || !__instance.playerInfo.Object.Data || !__instance.TextArea || !__instance.Background) return;

        if (Main.DarkTheme.Value)
        {
            __instance.Background.color = new(0.1f, 0.1f, 0.1f, 1f);
            __instance.TextArea.color = Color.white;

            if (__instance.playerInfo.Object.Data.IsDead && Utils.InGame) __instance.Background.color = new(0.1f, 0.1f, 0.1f, 0.7f);
        }
    }
}

[HarmonyPatch(typeof(ChatController), nameof(ChatController.SendChat))]
internal static class SendChatPatch_1
{
    internal static string ToChineseNumber(int num)
    {
        if (num < 0) return num.ToString();

        string[] digits = { "零", "一", "二", "三", "四", "五", "六", "七", "八", "九" };

        if (num == 0) return "零";
        if (num < 10) return digits[num];

        if (num < 100)
        {
            int tens = num / 10;
            int ones = num % 10;

            string result = tens == 1 ? "十" : digits[tens] + "十";
            if (ones > 0) result += digits[ones];
            return result;
        }

        if (num < 1000)
        {
            int hundreds = num / 100;
            int rest = num % 100;

            string result = digits[hundreds] + "百";
            if (rest == 0) return result;
            if (rest < 10) return result + "零" + digits[rest];

            int tens = rest / 10;
            int ones = rest % 10;

            result += tens == 1 ? "十" : digits[tens] + "十";
            if (ones > 0) result += digits[ones];
            return result;
        }

        if (num < 10000)
        {
            int thousands = num / 1000;
            int rest = num % 1000;

            string result = digits[thousands] + "千";
            if (rest == 0) return result;
            if (rest < 100) result += "零";

            int hundreds = rest / 100;
            int rest2 = rest % 100;

            if (hundreds > 0) result += digits[hundreds] + "百";

            if (rest2 == 0) return result;
            if (rest2 < 10 && hundreds > 0) result += "零" + digits[rest2];

            int tens = rest2 / 10;
            int ones = rest2 % 10;

            if (tens == 1) result += "十";
            else if (tens > 0) result += digits[tens] + "十";

            if (ones > 0) result += digits[ones];
            return result;
        }

        return num.ToString();
    }

    // ★ 新增 float overload：四捨五入後轉中文數字
    internal static string ToChineseNumber(float num)
    {
        return ToChineseNumber((int)Math.Round(num));
    }

    public static string ConvertNum(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;
        int digitCount = 0;

        for (int i = 0; i < input.Length; i++)
        {
            if (char.IsDigit(input[i]) && ++digitCount > 5)
            {
                var sb = new System.Text.StringBuilder(input.Length);

                foreach (char c in input)
                {
                    if (char.IsDigit(c))
                        sb.Append(Main.CircledDigits[c - '0']);
                    else
                        sb.Append(c);
                }
                return sb.ToString();
            }
        }
        return input;
    }

    public static bool Prefix(ChatController __instance)
    {
        string msgtext = __instance.freeChatField.textArea.text.Trim();
        string text = msgtext.ToLower();

        if (!AmongUsClient.Instance.AmHost) return true;

        if (text == "/aurtc")
        {
            Utils.ChatCommand(__instance, Translator.Get("aurtc"), "", false);
            return false;
        }

        if (text == "/bugs")
        {
            HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer, $"{Translator.Get("bugs")}");
            __instance.freeChatField.textArea.Clear();
            __instance.freeChatField.textArea.SetText(string.Empty);
            return false;
        }

        if (text == "/aur")
        {
            Utils.ChatCommand(__instance, Translator.Get("socialsAll"), "", false);
            return false;
        }

        if (text == "/0kc" || text == "/0killcooldown")
        {
            Utils.ChatCommand(__instance, Translator.Get("noKcdMode"), "", false);
            return false;
        }

        if (text == "/sns" || text == "/shiftandseek")
        {
            Utils.ChatCommand(__instance, Translator.Get("SnSModeFour", Options.CrewAutoWinsGameAfter.GetInt(), Options.MisfiresToSuicide.GetInt()), "", false);
            return false;
        }

        if (text == "/sns2" || text == "/shiftandseek2")
        {
            Utils.ChatCommand(__instance, Translator.Get("modeSNSCorrectKill"), "", false);
            return false;
        }

        if (text == "/sr" || text == "/speedrun")
        {
            Utils.ChatCommand(__instance, Translator.Get("speedrunMode", Options.GameAutoEndsAfter.GetInt()), "", false);
            return false;
        }

        if (text == "/pns" || text == "/poofandseek")
        {
            Utils.ChatCommand(__instance, Translator.Get("PnSModeThree", Options.PNSCrewAutoWinsGameAfter.GetInt(), Options.BadMoveTimeToSuicide.GetInt()), "", false);
            return false;
        }

        if (text == "/op" || text == "/onlineplayer")
        {
            var lines = new List<string>();
            foreach (PlayerControl p in PlayerControl.AllPlayerControls)
            {
                if (p == null || p.Data == null || p.Data.Disconnected) continue;
                lines.Add($"玩家：{p.Data.PlayerName}\n等級：{ToChineseNumber((int)p.Data.PlayerLevel)}");
            }

            if (lines.Count == 0)
            {
                HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer, "目前沒有在線玩家。");
                __instance.freeChatField.textArea.Clear();
                __instance.freeChatField.textArea.SetText(string.Empty);
                return false;
            }

            const int MaxLength = 120;
            const int HeaderReserve = 12;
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

            var finalParts = new List<string>();
            for (int i = 0; i < total; i++)
            {
                string header = $"玩家列表（{i + 1}/{total}）:\n";
                finalParts.Add(header + rawParts[i]);
            }

            if (finalParts.Count == 1)
            {
                Utils.ChatCommand(__instance, finalParts[0], "", false);
            }
            else
            {
                Utils.ChatCommand(__instance, finalParts[0], finalParts[1], true);

                if (finalParts.Count > 2)
                {
                    float delay = 4.4f;
                    for (int i = 2; i < finalParts.Count; i++)
                    {
                        string part = finalParts[i];
                        new LateTask(() =>
                        {
                            PlayerControl.LocalPlayer.RpcSendChat(part);
                        }, delay, $"OnlinePlayerPart{i}");
                        delay += 2.2f;
                    }
                }
            }

            __instance.freeChatField.textArea.Clear();
            __instance.freeChatField.textArea.SetText(string.Empty);
            return false;
        }

        if (text == "/ms" || text == "/modulesettings")
        {
            string info =
                "模組設定：\n\n" +
                $"模組語言：{Translator._currentLang}\n" +
                $"遊戲模式：{Options.Gamemode.GetString()}\n" +
                $"AFK偵測：{(Options.EnableAfkDetection.GetBool() ? "開啟" : "關閉")}\n" +
                $"自動地圖投票：{(Options.AutomaticMapPoll.GetBool() ? "開啟" : "關閉")}\n" +
                $"自動模式投票：{(Options.AutomaticModePoll.GetBool() ? "開啟" : "關閉")}\n" +
                $"SNS局內聊天框：{(Options.SNSChatInGame.GetBool() ? "開啟" : "關閉")}\n" +
                $"PNS局內聊天框：{(Options.PNSChatInGame.GetBool() ? "開啟" : "關閉")}\n" +
                $"自動開始倒計時：{Options.WaitAutoStart.GetInt()} 秒\n" +
                $"等級限制：{Options.KickLowLevelPlayer.GetInt()} 級";

            Utils.ChatCommand(__instance, info, "", false);

            __instance.freeChatField.textArea.Clear();
            __instance.freeChatField.textArea.SetText(string.Empty);
            return false;
        }

        if (text == "/r" || text == "/roles")
        {
            switch (Options.Gamemode.GetValue())
            {
                case 0:
                    if (GameOptionsManager.Instance.CurrentGameOptions.GetFloat(FloatOptionNames.KillCooldown) == 0.01f)
                    {
                        Utils.ChatCommand(__instance, Translator.Get("noKcdMode"), "", false);
                    }
                    break;
                case 1:
                    Utils.ChatCommand(__instance, Translator.Get("SnSModeFour", Options.CrewAutoWinsGameAfter.GetInt(), Options.MisfiresToSuicide.GetInt()), "", false);
                    break;
                case 2:
                    Utils.ChatCommand(__instance, Translator.Get("speedrunMode", Options.GameAutoEndsAfter.GetInt()), "", false);
                    break;
                case 3:
                    Utils.ChatCommand(__instance, Translator.Get("PnSModeThree", Options.PNSCrewAutoWinsGameAfter.GetInt(), Options.BadMoveTimeToSuicide.GetInt()), "", false);
                    break;
                case 4:
                {
                    int colorId = InfectionOptions.InfectColor?.GetInt() ?? 2;
                    string colorName = InfectionOptions.GetColorName(colorId);

                    string infectionInfo =
                        "感染與搜尋：\n\n" +
                        $"母體將在遊戲開始後{(InfectionOptions.AssignDelay.GetInt())}秒出現！\n" +
                        $"倖存者需存活{(InfectionOptions.GameDuration.GetInt())}秒即可獲勝！\n" +
                        $"感染體通過感染所有玩家獲勝！\n" +
                        $"感染體顏色為 {colorName}！\n" +
                        $"感染體貼近倖存者即可感染！\n" +
                        $"緊急會議 = 關閉！感染體禁用管道！";

                    Utils.ChatCommand(__instance, infectionInfo, "", false);
                    break;
                }
            }
            __instance.timeSinceLastMessage = 0.8f;
            __instance.freeChatField.textArea.Clear();
            __instance.freeChatField.textArea.SetText(string.Empty);
            return false;
        }

        return true;
    }
}

[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.HandleRpc))]
public static class RPCHandlerPatch_1
{
    public static void Prefix(PlayerControl __instance, [HarmonyArgument(0)] byte callId, [HarmonyArgument(1)] MessageReader reader)
    {
        if (!AmongUsClient.Instance.AmHost) return;

        var rpcType = (RpcCalls)callId;
        MessageReader subReader = MessageReader.Get(reader);

        switch (rpcType)
        {
            case RpcCalls.SendChat:
            {
                string msgtext = subReader.ReadString();
                string text = msgtext.ToLower();

                Logger.Info($" {__instance.Data.PlayerName}: {msgtext}", "SendChat");

                BanManager.IsStartWord(__instance, text);
                BanManager.IsWordBanned(__instance, text);

                if (text == "/aurtc")
                {
                    if (Utils.CheckAccessLevel(__instance.Data.FriendCode) < Options.SlashLastGameCmd.GetValue()) return;
                    Utils.ModeratorChatCommand(Translator.Get("aurtc"), "", false);
                }

                if (text == "/aur")
                {
                    if (Utils.CheckAccessLevel(__instance.Data.FriendCode) < Options.SlashLastGameCmd.GetValue()) return;
                    Utils.ModeratorChatCommand(Translator.Get("socialsAll"), "", false);
                }

                if (text == "/0kc" || text == "/0killcooldown")
                {
                    if (Utils.CheckAccessLevel(__instance.Data.FriendCode) < Options.SlashRolesAndGamemodeCmd.GetValue()) return;
                    Utils.ModeratorChatCommand(Translator.Get("noKcdMode"), "", false);
                }

                if (text == "/sns" || text == "/shiftandseek")
                {
                    if (Utils.CheckAccessLevel(__instance.Data.FriendCode) < Options.SlashRolesAndGamemodeCmd.GetValue()) return;
                    Utils.ModeratorChatCommand(Translator.Get("SnSModeFour", Options.CrewAutoWinsGameAfter.GetInt(), Options.MisfiresToSuicide.GetInt()), "", false);
                }

                if (text == "/sns2" || text == "/shiftandseek2")
                {
                    if (Utils.CheckAccessLevel(__instance.Data.FriendCode) < Options.SlashRolesAndGamemodeCmd.GetValue()) return;
                    Utils.ModeratorChatCommand(Translator.Get("modeSNSCorrectKill"), "", false);
                }

                if (text == "/sr" || text == "/speedrun")
                {
                    if (Utils.CheckAccessLevel(__instance.Data.FriendCode) < Options.SlashRolesAndGamemodeCmd.GetValue()) return;
                    Utils.ModeratorChatCommand(Translator.Get("speedrunMode", Options.GameAutoEndsAfter.GetInt()), "", false);
                }

                if (text == "/pns" || text == "/poofandseek")
                {
                    if (Utils.CheckAccessLevel(__instance.Data.FriendCode) < Options.SlashRolesAndGamemodeCmd.GetValue()) return;
                    Utils.ModeratorChatCommand(Translator.Get("PnSModeThree", Options.PNSCrewAutoWinsGameAfter.GetInt(), Options.BadMoveTimeToSuicide.GetInt()), "", false);
                }

                if (text == "/op" || text == "/onlineplayer")
                {
                    var lines = new List<string>();
                    foreach (PlayerControl p in PlayerControl.AllPlayerControls)
                    {
                        if (p == null || p.Data == null || p.Data.Disconnected) continue;
                        lines.Add($"玩家：{p.Data.PlayerName}\n等級：{SendChatPatch_1.ToChineseNumber((int)p.Data.PlayerLevel)}");
                    }

                    if (lines.Count == 0)
                    {
                        Utils.ModeratorChatCommand("目前沒有在線玩家。", "", false);
                        return;
                    }

                    const int MaxLength = 120;
                    const int HeaderReserve = 12;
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

                    var finalParts = new List<string>();
                    for (int i = 0; i < total; i++)
                    {
                        string header = $"玩家列表（{i + 1}/{total}）:\n";
                        finalParts.Add(header + rawParts[i]);
                    }

                    if (finalParts.Count == 1)
                    {
                        Utils.ModeratorChatCommand(finalParts[0], "", false);
                    }
                    else
                    {
                        Utils.ModeratorChatCommand(finalParts[0], finalParts[1], true);

                        if (finalParts.Count > 2)
                        {
                            float delay = 6.6f;
                            for (int i = 2; i < finalParts.Count; i++)
                            {
                                string part = finalParts[i];
                                new LateTask(() =>
                                {
                                    PlayerControl.LocalPlayer.RpcSendChat(part);
                                }, delay, $"OnlinePlayerPart{i}");
                                delay += 2.2f;
                            }
                        }
                    }
                    return;
                }

                if (text == "/ms" || text == "/modulesettings")
                {
                    if (Utils.CheckAccessLevel(__instance.Data.FriendCode) < Options.SlashLastGameCmd.GetValue()) return;

                    string info =
                        "模組設定：\n\n" +
                        $"模組語言：{Translator._currentLang}\n" +
                        $"遊戲模式：{Options.Gamemode.GetString()}\n" +
                        $"AFK偵測：{(Options.EnableAfkDetection.GetBool() ? "開啟" : "關閉")}\n" +
                        $"自動地圖投票：{(Options.AutomaticMapPoll.GetBool() ? "開啟" : "關閉")}\n" +
                        $"自動模式投票：{(Options.AutomaticModePoll.GetBool() ? "開啟" : "關閉")}\n" +
                        $"SNS局內聊天框：{(Options.SNSChatInGame.GetBool() ? "開啟" : "關閉")}\n" +
                        $"PNS局內聊天框：{(Options.PNSChatInGame.GetBool() ? "開啟" : "關閉")}\n" +
                        $"自動開始倒計時：{Options.WaitAutoStart.GetInt()} 秒\n" +
                        $"等級限制：{Options.KickLowLevelPlayer.GetInt()} 級";

                    Utils.ModeratorChatCommand(info, "", false);
                    return;
                }

                if (text == "/r" || text == "/roles")
                {
                    if (Utils.CheckAccessLevel(__instance.Data.FriendCode) < Options.SlashRolesAndGamemodeCmd.GetValue()) return;
                    switch (Options.Gamemode.GetValue())
                    {
                        case 0:
                            if (GameOptionsManager.Instance.CurrentGameOptions.GetFloat(FloatOptionNames.KillCooldown) == 0.01f)
                            {
                                Utils.ModeratorChatCommand(Translator.Get("noKcdMode"), "", false);
                            }
                            break;
                        case 1:
                            Utils.ModeratorChatCommand(Translator.Get("SnSModeFour", Options.CrewAutoWinsGameAfter.GetInt(), Options.MisfiresToSuicide.GetInt()), "", false);
                            break;
                        case 2:
                            Utils.ModeratorChatCommand(Translator.Get("speedrunMode", Options.GameAutoEndsAfter.GetInt()), "", false);
                            break;
                        case 3:
                            Utils.ModeratorChatCommand(Translator.Get("PnSModeThree", Options.PNSCrewAutoWinsGameAfter.GetInt(), Options.BadMoveTimeToSuicide.GetInt()), "", false);
                            break;
                        case 4:
                        {
                            int colorId = InfectionOptions.InfectColor?.GetInt() ?? 2;
                            string colorName = InfectionOptions.GetColorName(colorId);

                            string infectionInfo =
                                "感染與搜尋：\n\n" +
                                $"母體將在遊戲開始後{(InfectionOptions.AssignDelay.GetInt())}秒出現！\n" +
                                $"倖存者需存活{(InfectionOptions.GameDuration.GetInt())}秒即可獲勝！\n" +
                                $"感染體通過感染所有玩家獲勝！\n" +
                                $"感染體顏色為 {colorName}！\n" +
                                $"感染體貼近倖存者即可感染！\n" +
                                $"緊急會議 = 關閉！感染體禁用管道！";

                            Utils.ModeratorChatCommand(infectionInfo, "", false);
                            break;
                        }
                    }
                }

                break;
            }
        }
    }
}