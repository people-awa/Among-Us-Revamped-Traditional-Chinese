using HarmonyLib;
using UnityEngine;

namespace AmongUsRevamped;

/// <summary>
/// 讓活著的玩家也能看到幽靈聊天訊息，並讓聊天按鈕保持可見。
/// </summary>
[HarmonyPatch]
internal static class GhostChatPatch
{
    [HarmonyPatch(typeof(ChatController), nameof(ChatController.AddChat))]
    [HarmonyPrefix]
    private static bool AddChatPrefix(ChatController __instance, PlayerControl sourcePlayer, string chatText)
    {
        Logger.Info($"[GhostChat] AddChat called: source={sourcePlayer?.Data?.PlayerName}, dead={sourcePlayer?.Data?.IsDead}, cansee={Main.canseeghostchat.Value}, text='{chatText}'", "GhostChat");

        if (!Main.canseeghostchat.Value) return true;
        if (sourcePlayer == null || sourcePlayer.Data == null) return true;

        if (sourcePlayer.Data.IsDead && PlayerControl.LocalPlayer != null && PlayerControl.LocalPlayer.Data != null && !PlayerControl.LocalPlayer.Data.IsDead)
        {
            Logger.Info($"[GhostChat] Creating bubble for ghost message from {sourcePlayer.Data.PlayerName}, text='{chatText}'", "GhostChat");

            try
            {
                ChatBubble bubble = __instance.GetPooledBubble();
                bubble.transform.SetParent(__instance.scroller.Inner);
                bubble.transform.localScale = Vector3.one;

                if (sourcePlayer == PlayerControl.LocalPlayer)
                    bubble.SetRight();
                else
                    bubble.SetLeft();

                bubble.SetCosmetics(sourcePlayer.Data);
                __instance.SetChatBubbleName(bubble, sourcePlayer.Data, sourcePlayer.Data.IsDead, false, Color.white, null);
                bubble.SetText(chatText);
                bubble.AlignChildren();
                __instance.AlignAllBubbles();
                __instance.chatNotification.SetUp(sourcePlayer, chatText);

                if (!__instance.IsOpenOrOpening && __instance.notificationRoutine == null)
                    __instance.notificationRoutine = __instance.StartCoroutine(__instance.BounceDot());

                if (sourcePlayer != PlayerControl.LocalPlayer && !__instance.IsOpenOrOpening)
                {
                    SoundManager.Instance.PlaySound(__instance.messageSound, false, 1f, null).pitch = 0.5f + sourcePlayer.PlayerId / 15f;
                    __instance.chatNotification.SetUp(sourcePlayer, chatText);
                }

                Logger.Info($"[GhostChat] Bubble created: active={bubble.gameObject.activeSelf}, pos={bubble.transform.position}, parent={bubble.transform.parent?.name}", "GhostChat");
            }
            catch (System.Exception ex)
            {
                Logger.Error($"[GhostChat] Failed to create bubble: {ex.Message}\n{ex.StackTrace}", "GhostChat");
            }

            return false;
        }

        return true;
    }

    [HarmonyPatch(typeof(ChatController), nameof(ChatController.SetVisible))]
    [HarmonyPrefix]
    private static void SetVisiblePrefix(ChatController __instance, ref bool visible)
    {
        if (!Main.canseeghostchat.Value) return;
        if (PlayerControl.LocalPlayer == null || PlayerControl.LocalPlayer.Data == null) return;

        if (!PlayerControl.LocalPlayer.Data.IsDead)
        {
            visible = true;
        }
    }
}