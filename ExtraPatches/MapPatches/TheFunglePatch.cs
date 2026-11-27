using System;
using UnityEngine;
using HarmonyLib;

namespace AmongUsRevamped;

[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
public class MapStartPatch_TheFungle_Knife_0
{
    private static GameObject MapPaintObject;
    private static Sprite MapPaintSprite;

    public static void Prefix()
    {
        MapPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.Knife_2.png", 350f);
    }

    public static void Postfix(ShipStatus __instance)
    {
        if (GameManager.Instance.LogicOptions.currentGameOptions.MapId != 5) return;

        _ = new LateTask(() =>
        {
            MapPaintObject = new GameObject("Map Paint MapStartPatch_TheFungle_Knife_0");
            MapPaintObject.transform.parent = __instance.transform;
            
            MapPaintObject.transform.localPosition = new Vector3(7.6f, 21.0f, -2.0f);

            var renderer = MapPaintObject.AddComponent<SpriteRenderer>();
            renderer.sprite = MapPaintSprite;
            
        }, 0.5f, "Load Map MapStartPatch_TheFungle_Knife_0");
    }
}

[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
public class MapStartPatch_TheFungle_body_0
{
    private static GameObject MapPaintObject;
    private static Sprite MapPaintSprite;

    public static void Prefix()
    {
        MapPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.body_1.png", 280f);
    }

    public static void Postfix(ShipStatus __instance)
    {
        if (GameManager.Instance.LogicOptions.currentGameOptions.MapId != 5) return;

        _ = new LateTask(() =>
        {
            MapPaintObject = new GameObject("Map Paint MapStartPatch_TheFungle_body_1");
            MapPaintObject.transform.parent = __instance.transform;
            
            MapPaintObject.transform.localPosition = new Vector3(7.2f, 21.0f, -2.0f);

            var renderer = MapPaintObject.AddComponent<SpriteRenderer>();
            renderer.sprite = MapPaintSprite;
            
        }, 0.5f, "Load Map MapStartPatch_TheFungle_body_1");
    }
}

[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
public class MapStartPatch_TheFungle_Sit_0
{
    private static GameObject MapPaintObject;
    private static Sprite MapPaintSprite;

    public static void Prefix()
    {
        MapPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.sit_0.png", 320f);
    }

    public static void Postfix(ShipStatus __instance)
    {
        if (GameManager.Instance.LogicOptions.currentGameOptions.MapId != 5) return;

        _ = new LateTask(() =>
        {
            MapPaintObject = new GameObject("Map Paint MapStartPatch_TheFungle_sit_0");
            MapPaintObject.transform.parent = __instance.transform;
            
            MapPaintObject.transform.localPosition = new Vector3(7.5f, 21.0f, -3.0f);

            var renderer = MapPaintObject.AddComponent<SpriteRenderer>();
            renderer.sprite = MapPaintSprite;
            
        }, 0.5f, "Load Map MapStartPatch_TheFungle_sit_0");
    }
}

[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
public class MapStartPatch_TheFungle_Poster_0
{
    private static GameObject MapPaintObject;
    private static Sprite MapPaintSprite;

    public static void Prefix()
    {
        MapPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.Poster_0.png", 1200f);
    }

    public static void Postfix(ShipStatus __instance)
    {
        if (GameManager.Instance.LogicOptions.currentGameOptions.MapId != 5) return;

        _ = new LateTask(() =>
        {
            MapPaintObject = new GameObject("Map Paint MapStartPatch_TheFungle_Poster_0");
            MapPaintObject.transform.parent = __instance.transform;
            
            MapPaintObject.transform.localPosition = new Vector3(2.2f, 7.7f, -0.1f);

            var renderer = MapPaintObject.AddComponent<SpriteRenderer>();
            renderer.sprite = MapPaintSprite;
            
        }, 0.5f, "Load Map MapStartPatch_TheFungle_Poster_0");
    }
}

[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
public class MapStartPatch_TheFungle_Poster_1
{
    private static GameObject MapPaintObject;
    private static Sprite MapPaintSprite;

    public static void Prefix()
    {
        MapPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.Poster_1.png", 1200f);
    }

    public static void Postfix(ShipStatus __instance)
    {
        if (GameManager.Instance.LogicOptions.currentGameOptions.MapId != 5) return;

        _ = new LateTask(() =>
        {
            MapPaintObject = new GameObject("Map Paint MapStartPatch_TheFungle_Poster_1");
            MapPaintObject.transform.parent = __instance.transform;
            
            MapPaintObject.transform.localPosition = new Vector3(22.3f, 9.2f, -0.1f);

            var renderer = MapPaintObject.AddComponent<SpriteRenderer>();
            renderer.sprite = MapPaintSprite;
            
        }, 0.5f, "Load Map MapStartPatch_TheFungle_Poster_1");
    }
}
