using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using HarmonyLib;
using UnityEngine;

namespace AmongUsRevamped
{
    [HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.Start))]
    public static class OptionsMenuBehaviourStartPatch_1
    {
        private static ClientOptionItem canseeghostchat;
        private static ClientOptionItem ShowTeamOnMap;
        private static ClientOptionItem UnlockAllCosmetics;
        private static ClientOptionItem TaskArrow;
        private static ClientOptionItem AutoTranslate;
        private static ClientOptionItem PlayerESP;

        public static void Postfix(OptionsMenuBehaviour __instance)
        {
            if (__instance.DisableMouseMovement == null) return;

            if (canseeghostchat == null || canseeghostchat.ToggleButton == null)
            {
                canseeghostchat = ClientOptionItem.Create(Translator.Get("canseeghostchat"), Main.canseeghostchat, __instance, GMButtonToggle);

                static void GMButtonToggle()
                {
                    if (Main.canseeghostchat.Value && Utils.IsLobby) HudManager.Instance.ShowPopUp(Translator.Get("canseeghostchatWarning"));
                }
            }

            if (ShowTeamOnMap == null || ShowTeamOnMap.ToggleButton == null)
            {
                ShowTeamOnMap = ClientOptionItem.Create(Translator.Get("showTeamOnMap"), Main.ShowTeamOnMap, __instance, ShowTeamOnMapToggle);

                static void ShowTeamOnMapToggle()
                {
                    if (Main.ShowTeamOnMap.Value && Utils.IsLobby)
                        HudManager.Instance.ShowPopUp(Translator.Get("showTeamOnMapWarning"));

                    var map = MapBehaviour.Instance;
                    if (map != null && map.IsOpen)
                    {
                        if (Main.ShowTeamOnMap.Value)
                            TeamTracker.RefreshPublic(map);
                        else
                            TeamTracker.ClearMarkersPublic();
                    }
                }
            }

            if (UnlockAllCosmetics == null || UnlockAllCosmetics.ToggleButton == null)
            {
                UnlockAllCosmetics = ClientOptionItem.Create(Translator.Get("UnlockAllCosmetics"), Main.UnlockAllCosmetics, __instance, UnlockCosmeticsToggle);

                static void UnlockCosmeticsToggle()
                {
                    if (Main.UnlockAllCosmetics.Value && Utils.IsLobby)
                        HudManager.Instance.ShowPopUp(Translator.Get("UnlockAllCosmeticsWarning"));
                }
            }

            if (TaskArrow == null || TaskArrow.ToggleButton == null)
            {
                TaskArrow = ClientOptionItem.Create(
                    Translator.Get("TaskArrow"), Main.TaskArrowEnabled, __instance, TaskArrowToggle);

                static void TaskArrowToggle()
                {
                    TaskArrowPatch.Refresh();
                    if (Main.TaskArrowEnabled.Value && Utils.IsLobby)
                        HudManager.Instance.ShowPopUp(Translator.Get("TaskArrowWarning"));
                }
            }

            if (AutoTranslate == null || AutoTranslate.ToggleButton == null)
            {
                AutoTranslate = ClientOptionItem.Create(
                    Translator.Get("AutoTranslate"), Main.AutoTranslateEnabled, __instance, AutoTranslateToggle);

                static void AutoTranslateToggle()
                {
                    if (Main.AutoTranslateEnabled.Value && Utils.IsLobby)
                        HudManager.Instance.ShowPopUp(Translator.Get("AutoTranslateWarning"));
                }
            }

            if (PlayerESP == null || PlayerESP.ToggleButton == null)
            {
                PlayerESP = ClientOptionItem.Create(
                    Translator.Get("PlayerESP"), Main.PlayerESPEnabled, __instance, PlayerESPToggle);

                static void PlayerESPToggle()
                {
                    if (Main.PlayerESPEnabled.Value && Utils.IsLobby)
                        HudManager.Instance.ShowPopUp(Translator.Get("PlayerESPWarning"));
                }
            }
        }

        [HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.Update))]
        [HarmonyPostfix]
        public static void UpdatePostfix(OptionsMenuBehaviour __instance)
        {
            if (canseeghostchat != null && canseeghostchat.ToggleButton != null && canseeghostchat.ToggleButton.Background != null)
            {
                Color32 customColor = Main.canseeghostchat.Value
                    ? new Color32(139, 69, 19, byte.MaxValue)
                    : new Color32(77, 77, 77, byte.MaxValue);

                canseeghostchat.ToggleButton.Background.color = customColor;
                canseeghostchat.ToggleButton.Rollover?.ChangeOutColor(customColor);
            }

            if (ShowTeamOnMap != null && ShowTeamOnMap.ToggleButton != null && ShowTeamOnMap.ToggleButton.Background != null)
            {
                Color32 customColor = Main.ShowTeamOnMap.Value
                    ? new Color32(139, 69, 19, byte.MaxValue)
                    : new Color32(77, 77, 77, byte.MaxValue);

                ShowTeamOnMap.ToggleButton.Background.color = customColor;
                ShowTeamOnMap.ToggleButton.Rollover?.ChangeOutColor(customColor);
            }

            if (UnlockAllCosmetics != null && UnlockAllCosmetics.ToggleButton != null && UnlockAllCosmetics.ToggleButton.Background != null)
            {
                Color32 customColor = Main.UnlockAllCosmetics.Value
                    ? new Color32(139, 69, 19, byte.MaxValue)
                    : new Color32(77, 77, 77, byte.MaxValue);

                UnlockAllCosmetics.ToggleButton.Background.color = customColor;
                UnlockAllCosmetics.ToggleButton.Rollover?.ChangeOutColor(customColor);
            }

            if (TaskArrow != null && TaskArrow.ToggleButton != null && TaskArrow.ToggleButton.Background != null)
            {
                Color32 customColor = Main.TaskArrowEnabled.Value
                    ? new Color32(139, 69, 19, byte.MaxValue)
                    : new Color32(77, 77, 77, byte.MaxValue);

                TaskArrow.ToggleButton.Background.color = customColor;
                TaskArrow.ToggleButton.Rollover?.ChangeOutColor(customColor);
            }

            if (AutoTranslate != null && AutoTranslate.ToggleButton != null && AutoTranslate.ToggleButton.Background != null)
            {
                Color32 customColor = Main.AutoTranslateEnabled.Value
                    ? new Color32(139, 69, 19, byte.MaxValue)
                    : new Color32(77, 77, 77, byte.MaxValue);

                AutoTranslate.ToggleButton.Background.color = customColor;
                AutoTranslate.ToggleButton.Rollover?.ChangeOutColor(customColor);
            }

            if (PlayerESP != null && PlayerESP.ToggleButton != null && PlayerESP.ToggleButton.Background != null)
            {
                Color32 customColor = Main.PlayerESPEnabled.Value
                    ? new Color32(139, 69, 19, byte.MaxValue)
                    : new Color32(77, 77, 77, byte.MaxValue);

                PlayerESP.ToggleButton.Background.color = customColor;
                PlayerESP.ToggleButton.Rollover?.ChangeOutColor(customColor);
            }
        }
    }

    [HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.Close))]
    public static class OptionsMenuBehaviourClosePatch_1
    {
        public static void Postfix()
        {
            ClientOptionItem.CustomBackground?.gameObject.SetActive(false);
        }
    }

    [HarmonyPatch(typeof(SplashManager), nameof(SplashManager.Update))]
    internal class SplashLogoAnimatorPatch_1
    {
        public static void Prefix(SplashManager __instance)
        {
            ModManager.Instance.ShowModStamp();
            __instance.sceneChanger.AllowFinishLoadingScene();
            __instance.startedSceneLoad = true;
        }
    }

    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static class HudManager_Update_1
    {
        public static void Postfix(HudManager __instance)
        {
            if (Main.GM.Value && AmongUsClient.Instance.AmHost)
            {
                __instance.Chat.gameObject.SetActive(true);
                __instance.MapButton.gameObject.SetActive(true);
            }
        }
    }
}