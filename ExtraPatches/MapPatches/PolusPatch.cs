using System;
using UnityEngine;
using HarmonyLib;

namespace AmongUsRevamped;

[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
public class MapStartPatch_Polus_AURTC_Slogan_0
{
    private static GameObject MapPaintObject;
    private static Sprite MapPaintSprite;

    public static void Prefix()
    {
        MapPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.AURTC-Slogan.png", 870f);
    }

    public static void Postfix(ShipStatus __instance)
    {
        if (GameManager.Instance.LogicOptions.currentGameOptions.MapId != 2) return;

        _ = new LateTask(() =>
        {
            MapPaintObject = new GameObject("Map Paint MapStartPatch_Polus_AURTC-Slogan_0");
            MapPaintObject.transform.parent = __instance.transform;
            
            MapPaintObject.transform.localPosition = new Vector3(16.67f, 0.9f, -4.0f);

            var renderer = MapPaintObject.AddComponent<SpriteRenderer>();
            renderer.sprite = MapPaintSprite;
            
        }, 0.5f, "Load Map MapStartPatch_Polus_AURTC-Slogan_0");
    }
}

[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
public class MapStartPatch_Polus_body_0
{
    private static GameObject MapPaintObject;
    private static Sprite MapPaintSprite;

    public static void Prefix()
    {
        MapPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.body_0.png", 280f);
    }

    public static void Postfix(ShipStatus __instance)
    {
        if (GameManager.Instance.LogicOptions.currentGameOptions.MapId != 2) return;

        _ = new LateTask(() =>
        {
            MapPaintObject = new GameObject("Map Paint MapStartPatch_Polus_body_0");
            MapPaintObject.transform.parent = __instance.transform;
            
            MapPaintObject.transform.localPosition = new Vector3(33.0f, -24.0f, -4.0f);

            var renderer = MapPaintObject.AddComponent<SpriteRenderer>();
            renderer.sprite = MapPaintSprite;
            
        }, 0.5f, "Load Map MapStartPatch_Polus_body_0");
    }
}

[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
public class MapStartPatch_Polus_Knife_0
{
    private static GameObject MapPaintObject;
    private static Sprite MapPaintSprite;

    public static void Prefix()
    {
        MapPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.Knife_0.png", 300f);
    }

    public static void Postfix(ShipStatus __instance)
    {
        if (GameManager.Instance.LogicOptions.currentGameOptions.MapId != 2) return;

        _ = new LateTask(() =>
        {
            MapPaintObject = new GameObject("Map Paint MapStartPatch_Polus_Knife_0");
            MapPaintObject.transform.parent = __instance.transform;
            
            MapPaintObject.transform.localPosition = new Vector3(33.5f, -23.5f, -4.0f);

            var renderer = MapPaintObject.AddComponent<SpriteRenderer>();
            renderer.sprite = MapPaintSprite;
            
        }, 0.5f, "Load Map MapStartPatch_Polus_Knife_0");
    }
}

[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
public class MapStartPatch_Polus_Snowman_0
{
    private static GameObject MapPaintObject;
    private static Sprite MapPaintSprite;

    public static void Prefix()
    {
        MapPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.Snowman_0.png", 120f);
    }

    public static void Postfix(ShipStatus __instance)
    {
        if (GameManager.Instance.LogicOptions.currentGameOptions.MapId != 2) return;

        _ = new LateTask(() =>
        {
            MapPaintObject = new GameObject("Map Paint MapStartPatch_Polus_Snowman_0");
            MapPaintObject.transform.parent = __instance.transform;
            
            MapPaintObject.transform.localPosition = new Vector3(31.68f, -23.1f, -2.0f);

            var renderer = MapPaintObject.AddComponent<SpriteRenderer>();
            renderer.sprite = MapPaintSprite;

        }, 0.5f, "Load Map MapStartPatch_Polus_Snowman_0");
    }
}

[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
public class MapStartPatch_Polus_Snowman_1
{
    private static GameObject MapPaintObject;
    private static Sprite MapPaintSprite;

    public static void Prefix()
    {
        MapPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.Snowman_0.png", 120f);
    }

    public static void Postfix(ShipStatus __instance)
    {
        if (GameManager.Instance.LogicOptions.currentGameOptions.MapId != 2) return;

        _ = new LateTask(() =>
        {
            MapPaintObject = new GameObject("Map Paint MapStartPatch_Polus_Snowman_1");
            MapPaintObject.transform.parent = __instance.transform;
            
            MapPaintObject.transform.localPosition = new Vector3(31.99f, -23.3f, -3.0f);

            var renderer = MapPaintObject.AddComponent<SpriteRenderer>();
            renderer.sprite = MapPaintSprite;

        }, 0.5f, "Load Map MapStartPatch_Polus_Snowman_1");
    }
}

[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
public class MapStartPatch_Polus_Snowman_2
{
    private static GameObject MapPaintObject;
    private static Sprite MapPaintSprite;

    public static void Prefix()
    {
        MapPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.Snowman_0.png", 120f);
    }

    public static void Postfix(ShipStatus __instance)
    {
        if (GameManager.Instance.LogicOptions.currentGameOptions.MapId != 2) return;

        _ = new LateTask(() =>
        {
            MapPaintObject = new GameObject("Map Paint MapStartPatch_Polus_Snowman_2");
            MapPaintObject.transform.parent = __instance.transform;
            
            MapPaintObject.transform.localPosition = new Vector3(31.72f, -23.58f, -4.0f);

            var renderer = MapPaintObject.AddComponent<SpriteRenderer>();
            renderer.sprite = MapPaintSprite;

        }, 0.5f, "Load Map MapStartPatch_Polus_Snowman_2");
    }
}