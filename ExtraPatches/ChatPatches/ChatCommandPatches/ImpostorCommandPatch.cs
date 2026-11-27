using AmongUs.GameOptions;
using Hazel;
using InnerNet;
using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

namespace AmongUsRevamped;

[HarmonyPatch]
internal static class ImpCommand
{
    private static TextMeshPro HelperText;

    private static readonly HashSet<byte> ForcedImpostors = new();

    private static readonly string[] ColorNames =
    {
        "red", "blue", "green", "pink", "orange", "yellow", "black", "white",
        "purple", "brown", "cyan", "lime", "maroon", "rose", "banana",
        "gray", "tan", "coral", "fortegreen"
    };

    private static readonly string[] CommandPrefixes = { "/imp ", "/impostor ", "/impclear", "/impostorclear" };

    private static bool IsOurCommand(string text, out string arg, out bool isClear)
    {
        arg = null;
        isClear = false;

        if (text == "/impclear" || text == "/impostorclear")
        {
            isClear = true;
            return true;
        }

        foreach (var prefix in new[] { "/imp ", "/impostor " })
        {
            if (text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                arg = text.Substring(prefix.Length).Trim();
                return true;
            }
        }
        return false;
    }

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

    private static string DescribeForHelper(PlayerControl p, string color, int index)
    {
        if (p == null || p.Data == null) return $"玩家：{color}{index}";
        return $"玩家：{p.Data.PlayerName} ID：{color}{index}";
    }

    // ============================================================
    // 依房間設定挑選優先的偽裝者陣營角色
    // 優先順序：Shapeshifter > Phantom > Viper > Impostor
    // 只挑「有啟用且有機率」的角色
    // ============================================================
    private static RoleTypes PickPreferredImpostorRole()
    {
        try
        {
            var roleOptions = GameOptionsManager.Instance.CurrentGameOptions.RoleOptions;
            if (roleOptions == null) return RoleTypes.Impostor;

            bool IsEnabled(RoleTypes role)
            {
                try
                {
                    return roleOptions.GetNumPerGame(role) > 0
                        && roleOptions.GetChancePerGame(role) > 0;
                }
                catch { return false; }
            }

            if (IsEnabled(RoleTypes.Shapeshifter)) return RoleTypes.Shapeshifter;
            if (IsEnabled(RoleTypes.Phantom)) return RoleTypes.Phantom;
            if (IsEnabled(RoleTypes.Viper)) return RoleTypes.Viper;
        }
        catch { }

        return RoleTypes.Impostor;
    }

    // ============================================================
    // 1. 聊天指令處理
    // ============================================================
    [HarmonyPatch(typeof(ChatController), nameof(ChatController.SendChat))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static bool SendChatPrefix(ChatController __instance)
    {
        string msgtext = __instance.freeChatField.textArea.text.Trim();
        string text = msgtext.ToLower();

        if (!IsOurCommand(text, out string arg, out bool isClear)) return true;

        if (!AmongUsClient.Instance.AmHost)
        {
            HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer, "非主機端不可使用此指令。");
            __instance.freeChatField.textArea.Clear();
            __instance.freeChatField.textArea.SetText(string.Empty);
            return false;
        }

        if (Utils.InGame)
        {
            HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer, "遊戲已開始，無法使用此指令。請在大廳使用。");
            __instance.freeChatField.textArea.Clear();
            __instance.freeChatField.textArea.SetText(string.Empty);
            return false;
        }

        if (isClear)
        {
            ForcedImpostors.Clear();
            Logger.Info("[ImpCommand] Cleared ForcedImpostors list.", "ImpCommand");
            HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer, "已清空偽裝者指定清單。");
            __instance.freeChatField.textArea.Clear();
            __instance.freeChatField.textArea.SetText(string.Empty);
            return false;
        }

        if (!Utils.InGame && !GameStartManager.InstanceExists)
        {
            HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer, "請在遊戲開始後使用此指令。");
            __instance.freeChatField.textArea.Clear();
            __instance.freeChatField.textArea.SetText(string.Empty);
            return false;
        }

        if (string.IsNullOrEmpty(arg))
        {
            HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer, "請輸入顏色，例如 /imp brown0 或 /imp brown1。");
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
            if (p == null || p.Data == null || p.Data.Disconnected) continue;
            if (IsColorMatch(p, color)) colorMatches.Add(p);
        }

        if (colorMatches.Count == 0)
        {
            HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer, $"找不到顏色為 {color} 的玩家。");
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
                HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer, $"你不是顏色為 {color} 的玩家，無法用 {color}0 指定自己。");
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

        if (ForcedImpostors.Contains(target.PlayerId))
        {
            HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer, $"{target.Data.PlayerName} 已經是指定偽裝者了。");
            __instance.freeChatField.textArea.Clear();
            __instance.freeChatField.textArea.SetText(string.Empty);
            return false;
        }

        ForcedImpostors.Add(target.PlayerId);
        Logger.Info($"[ImpCommand] Added {target.Data.PlayerName} (PlayerId={target.PlayerId}) to ForcedImpostors. Total: {ForcedImpostors.Count}", "ImpCommand");

        try
        {
            string announce = $"偽裝者指定：\n\n{target.Data.PlayerName} 已被指定為偽裝者！\n（共 {ForcedImpostors.Count} 位）";
            Utils.ChatCommand(HudManager.Instance.Chat, announce, "", false);
        }
        catch (Exception ex)
        {
            Logger.Error($"[ImpCommand] Failed to announce: {ex.Message}", "ImpCommand");
        }

        if (Utils.InGame)
        {
            try
            {
                target.RpcSetRole(RoleTypes.Impostor, true);
                Logger.Info($"[ImpCommand] RpcSetRole(Impostor) sent for {target.Data.PlayerName}.", "ImpCommand");
            }
            catch (Exception ex)
            {
                Logger.Error($"[ImpCommand] RpcSetRole failed: {ex.Message}", "ImpCommand");
            }
        }

        __instance.freeChatField.textArea.Clear();
        __instance.freeChatField.textArea.SetText(string.Empty);
        return false;
    }

    // ============================================================
    // 2. 補全提示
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
            HelperText.name = "ImpHelperText";
            HelperText.color = new Color(0.7f, 0.7f, 0.7f, 0.7f);
            HelperText.transform.localPosition = __instance.outputText.transform.localPosition;
            HelperText.enabled = false;
            HelperText.fontSharedMaterial = new Material(__instance.outputText.fontSharedMaterial);
        }

        string t = __instance.text;

        if (string.IsNullOrEmpty(t) || !IsOurCommand(t.ToLower(), out string arg, out _))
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
            if (p == null || p.Data == null || p.Data.Disconnected) continue;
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

    // ============================================================
    // 3. 遊戲開始分配角色時：
    //    - 被指定的玩家 → 強制偽裝者（優先變體職業）
    //    - 未被指定但遊戲想分配偽裝者的玩家 → 改成船員
    //    - 幽靈角色（ImpostorGhost / CrewmateGhost）一律放行，
    //      避免攔截 SNS / PNS 自殺、GM 旁觀等機制
    // ============================================================
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.RpcSetRole))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static void RpcSetRolePrefix(PlayerControl __instance, ref RoleTypes roleType)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        if (__instance == null || __instance.Data == null) return;

        // 幽靈角色直接放行，不干預
        if (roleType == RoleTypes.ImpostorGhost || roleType == RoleTypes.CrewmateGhost)
            return;

        bool isForced = ForcedImpostors.Contains(__instance.PlayerId);
        bool isImpRole = roleType == RoleTypes.Impostor || roleType == RoleTypes.Shapeshifter ||
                         roleType == RoleTypes.Phantom || roleType == RoleTypes.Viper;

        if (isForced)
        {
            if (!isImpRole)
            {
                RoleTypes preferred = PickPreferredImpostorRole();
                roleType = preferred;
                Logger.Info($"[ImpCommand] Forced {__instance.Data.PlayerName} to {preferred} via RpcSetRole patch.", "ImpCommand");
            }
        }
        else
        {
            if (ForcedImpostors.Count > 0 && isImpRole)
            {
                roleType = RoleTypes.Crewmate;
                Logger.Info($"[ImpCommand] Prevented {__instance.Data.PlayerName} from becoming impostor (forced list exists).", "ImpCommand");
            }
        }
    }

    // ============================================================
    // 4. 遊戲結束時清空記錄
    // ============================================================
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameJoined))]
    [HarmonyPostfix]
    private static void OnGameJoinedPostfix()
    {
        Logger.Info($"[ImpCommand] OnGameJoined, clearing ForcedImpostors (was {ForcedImpostors.Count}).", "ImpCommand");
        ForcedImpostors.Clear();
    }
}