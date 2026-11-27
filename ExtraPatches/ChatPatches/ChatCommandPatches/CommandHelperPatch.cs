using InnerNet;
using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace AmongUsRevamped;

[HarmonyPatch(typeof(TextBoxTMP), nameof(TextBoxTMP.SetText))]
internal static class CommandHelper_1
{
    private static TextMeshPro HelperText;

    public class Cmd
    {
        public string[] Name;
        public string Prompt;
        public string Description;
        public bool HasVariable;
    }

    static readonly List<Cmd> Commands = new()
    {   
        //新增指令：
        new Cmd { Name = new[] { "/aurtc" }, Prompt = "/aurtc", Description = Translator.Get("aurtcDesc"), HasVariable = false },
        
        new Cmd { Name = new[] { "/bugs" }, Prompt = "/bugs", Description = Translator.Get("bugsDesc"), HasVariable = false },

        new Cmd { Name = new[] { "/ms" }, Prompt = "/ms", Description = Translator.Get("ModuleSettingsDesc"), HasVariable = false },
        new Cmd { Name = new[] { "/modulesettings" }, Prompt = "/modulesettings", Description = Translator.Get("ModuleSettingsDesc"), HasVariable = false },

        new Cmd { Name = new[] { "/op" }, Prompt = "/op", Description = Translator.Get("onlineplayerDesc"), HasVariable = false },
        new Cmd { Name = new[] { "/onlineplayer" }, Prompt = "/onlineplayer", Description = Translator.Get("onlineplayerDesc"), HasVariable = false },

        new Cmd { Name = new[] { "/pk" }, Prompt = "/pk", Description = Translator.Get("playerkillDesc"), HasVariable = false },
        new Cmd { Name = new[] { "/playerkill" }, Prompt = "/playerkill", Description = Translator.Get("playerkillDesc"), HasVariable = false },

        new Cmd { Name = new[] { "/ck" }, Prompt = "/ck", Description = Translator.Get("colorkillDesc"), HasVariable = false },
        new Cmd { Name = new[] { "/colorkill" }, Prompt = "/colorkill", Description = Translator.Get("colorkillDesc"), HasVariable = false },

        new Cmd { Name = new[] { "/pc" }, Prompt = "/pc", Description = Translator.Get("playercolorDesc"), HasVariable = false },
        new Cmd { Name = new[] { "/playercolor" }, Prompt = "/playercolor", Description = Translator.Get("playercolorDesc"), HasVariable = false },

        new Cmd { Name = new[] { "/imp" }, Prompt = "/imp", Description = Translator.Get("impostorDesc"), HasVariable = false },
        new Cmd { Name = new[] { "/impostor" }, Prompt = "/impostor", Description = Translator.Get("impostorDesc"), HasVariable = false },

        new Cmd { Name = new[] { "/impclear" }, Prompt = "/impclear", Description = Translator.Get("impostorclearDesc"), HasVariable = false },
        new Cmd { Name = new[] { "/impostorclear" }, Prompt = "/impostorclear", Description = Translator.Get("impostorclearDesc"), HasVariable = false },

        new Cmd { Name = new[] { "/scan" }, Prompt = "/scan", Description = Translator.Get("scanDesc"), HasVariable = false },
    };

    [HarmonyPostfix]
    public static void Postfix(TextBoxTMP __instance)
    {
        if (!HudManager.InstanceExists || HudManager.Instance.Chat == null || HudManager.Instance.Chat.freeChatField == null || HudManager.Instance.Chat.freeChatField.textArea == null || __instance != HudManager.Instance.Chat.freeChatField.textArea) return;

        if (Main.DisableCommandHelper.Value || !AmongUsClient.Instance.AmHost)
        {
            if (HelperText != null) HelperText.enabled = false;
            return;
        }

        if (!HelperText)
        {
            HelperText = Object.Instantiate(__instance.outputText, __instance.outputText.transform.parent);
            HelperText.name = "HelperText";
            HelperText.color = new Color(0.7f, 0.7f, 0.7f, 0.7f);
            HelperText.transform.localPosition = __instance.outputText.transform.localPosition;
            HelperText.enabled = false;
            HelperText.fontSharedMaterial = new Material(__instance.outputText.fontSharedMaterial);
        }

        string t = __instance.text;

        if (string.IsNullOrEmpty(t) || !t.StartsWith("/"))
        {
            HelperText.enabled = false;
            return;
        }

        string textCmd = t.Split(' ')[0];

        Cmd u = null;
        Cmd v = null;

        foreach (var cmd in Commands)
        {
            foreach (var a in cmd.Name)
            {
                string aliasCmd = a;

                if (aliasCmd.Equals(textCmd))
                {
                    v = cmd;
                    u = cmd;
                    break;
                }

                if (aliasCmd.StartsWith(textCmd))
                {
                    u ??= cmd;
                }
            }

            if (v != null) break;
        }

        if (v != null && !v.HasVariable && t.Length > textCmd.Length)
        {
            HelperText.enabled = false;
            return;
        }

        __instance.outputText.enabled = true;

        if (v != null && textCmd.Equals(v.Name[0]))
        {
            HelperText.text = $"\n\n<size=80%><color=#FF0000>{v.Description}</color></size>";
        }
        else if (u != null)
        {
            HelperText.text = u.Prompt;
        }
        else
        {
            HelperText.enabled = false;
            return;
        }
        HelperText.enabled = true;
    }
}