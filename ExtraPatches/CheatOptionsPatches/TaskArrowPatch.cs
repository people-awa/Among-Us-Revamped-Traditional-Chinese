using HarmonyLib;
using System.Linq;
using UnityEngine;

namespace AmongUsRevamped;

[HarmonyPatch]
internal static class TaskArrowPatch
{
    private const string Tag = "TaskArrow";

    [HarmonyPatch(typeof(NormalPlayerTask), nameof(NormalPlayerTask.FixedUpdate))]
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    private static void NormalPlayerTaskFixedUpdatePostfix(NormalPlayerTask __instance)
    {
        if (__instance.Arrow == null) return;

        if (!Main.TaskArrowEnabled.Value)
        {
            if (__instance.TaskStep == 0)
                __instance.Arrow.gameObject.SetActive(false);
            return;
        }

        if (ArrowHandler.IsOwnedAndIncomplete(__instance))
        {
            if (ArrowHandler.NeedsSpecialTarget(__instance))
                ArrowHandler.SetArrowTargetForSpecialTasks(__instance);

            __instance.Arrow.gameObject.SetActive(true);
        }
    }

    [HarmonyPatch(typeof(NormalPlayerTask), nameof(NormalPlayerTask.Initialize))]
    [HarmonyPostfix]
    private static void NormalPlayerTaskInitializePostfix(NormalPlayerTask __instance)
    {
        if (__instance.TaskType == TaskTypes.UploadData && (MapNames)Utils.GetActiveMapId() == MapNames.Airship)
        {
            if (__instance.taskStep == 0)
            {
                var airshipTask = __instance.GetComponent<AirshipUploadTask>();
                if (airshipTask == null) return;

                var consolePositions = airshipTask.FindValidConsolesPositions();

                for (var i = 0; i < consolePositions.Count && i < airshipTask.Arrows.Length; i++)
                    airshipTask.Arrows[i].target = consolePositions[i];

                airshipTask.LocationDirty = true;
                return;
            }
        }

        ArrowHandler.EnsureArrowExists(__instance);

        if (!ArrowHandler.NeedsSpecialTarget(__instance))
            __instance.UpdateArrowAndLocation();
        else if (ArrowHandler.IsOwnedAndIncomplete(__instance))
            ArrowHandler.SetArrowTargetForSpecialTasks(__instance);
    }

    [HarmonyPatch(typeof(AirshipUploadTask), nameof(AirshipUploadTask.FixedUpdate))]
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    private static void AirshipUploadTaskFixedUpdatePostfix(AirshipUploadTask __instance)
    {
        if (__instance.Arrows == null) return;

        if (!Main.TaskArrowEnabled.Value)
        {
            if (__instance.taskStep != 0) return;
            foreach (var arrow in __instance.Arrows)
                if (arrow != null) arrow.gameObject.SetActive(false);
            return;
        }

        var consolePositions = __instance.FindValidConsolesPositions();

        for (var i = 0; i < __instance.Arrows.Length; i++)
        {
            if (__instance.Arrows[i] == null) continue;

            bool shouldShow = i < consolePositions.Count
                           && __instance.Owner != null
                           && __instance.Owner.AmOwner;

            __instance.Arrows[i].gameObject.SetActive(shouldShow);
        }
    }

    // ★ 給 ClientOptionsPatch 呼叫用（實際無需做事，每幀自動處理）
    internal static void Refresh()
    {
        Logger.Info($"[{Tag}] Refresh() 被呼叫（開關={Main.TaskArrowEnabled.Value}）", Tag);
    }
}

internal static class ArrowHandler
{
    private const string Tag = "TaskArrow";
    private static GameObject _cachedArrowTemplate;

    public static bool IsOwnedAndIncomplete(NormalPlayerTask task)
    {
        if (task.Owner == null || !task.Owner.AmOwner) return false;
        return !task.IsComplete;
    }

    private static void CacheArrowFromShipStatus()
    {
        if (_cachedArrowTemplate != null) return;

        var ship = ShipStatus.Instance;
        if (ship == null) return;

        NormalPlayerTask[][] allTasksArrays = new NormalPlayerTask[][]
        {
            ship.CommonTasks,
            ship.LongTasks,
            ship.ShortTasks
        };

        foreach (var tasks in allTasksArrays)
        {
            if (tasks == null) continue;
            foreach (var task in tasks)
            {
                if (task?.Arrow != null)
                {
                    _cachedArrowTemplate = task.Arrow.gameObject;
                    Logger.Info($"[{Tag}] 快取 Arrow.gameObject，來源任務：{task.TaskType}", Tag);
                    return;
                }
            }
        }
    }

    public static ArrowBehaviour CreateArrowForTask(NormalPlayerTask task)
    {
        CacheArrowFromShipStatus();

        if (_cachedArrowTemplate == null)
        {
            Logger.Warn($"[{Tag}] 找不到箭頭模板，無法為 {task.TaskType} 建立箭頭", Tag);
            return null;
        }

        var arrowObj = Object.Instantiate(_cachedArrowTemplate, task.transform, false);
        return arrowObj.GetComponent<ArrowBehaviour>();
    }

    public static void EnsureArrowExists(NormalPlayerTask task)
    {
        if (!IsOwnedAndIncomplete(task) || task.Arrow != null) return;
        task.Arrow = CreateArrowForTask(task);
    }

    public static bool NeedsSpecialTarget(NormalPlayerTask task)
    {
        return task.TaskType is TaskTypes.AlignEngineOutput
            or TaskTypes.ReplaceParts
            or TaskTypes.RoastMarshmallow
            or TaskTypes.StartFans
            or TaskTypes.PickUpTowels;
    }

    private static void SetArrowTarget(NormalPlayerTask task, Console targetConsole)
    {
        if (targetConsole == null) return;
        task.Arrow.target = targetConsole.transform.position;
        task.StartAt = targetConsole.Room;
    }

    public static void SetArrowTargetForSpecialTasks(NormalPlayerTask task)
    {
        if (task.Arrow == null) return;

        switch (task.TaskType)
        {
            case TaskTypes.AlignEngineOutput when task.TaskStep == 0:
            {
                Il2CppSystem.Collections.Generic.List<Console> consoles = task.FindConsoles();
                if (consoles is { Count: > 0 })
                    SetArrowTarget(task, consoles[0]);
                break;
            }
            case TaskTypes.ReplaceParts when task.taskStep == 0:
            {
                Il2CppSystem.Collections.Generic.List<Console> consoles =
                    NormalPlayerTask.PickRandomConsoles(0, TaskTypes.ReplaceParts);
                if (consoles is { Count: > 0 })
                {
                    var first = consoles.ToArray().FirstOrDefault(c => c.ConsoleId == task.Data[0]);
                    SetArrowTarget(task, first);
                }
                break;
            }
            case TaskTypes.RoastMarshmallow when task.taskStep == 0:
            {
                Il2CppSystem.Collections.Generic.List<Console> consoles =
                    NormalPlayerTask.PickRandomConsoles(0, TaskTypes.RoastMarshmallow);
                if (consoles is { Count: > 0 })
                {
                    var stick = consoles.ToArray().FirstOrDefault(c => c.ConsoleId == task.Data[0]);
                    SetArrowTarget(task, stick);
                }
                break;
            }
            case TaskTypes.StartFans when task.taskStep == 0:
            {
                var targetConsole = task.FindSpecialConsole(
                    (Il2CppSystem.Func<Console, bool>)((Console c) => task.ValidConsole(c) && c.ConsoleId == 0));
                SetArrowTarget(task, targetConsole);
                break;
            }
            case TaskTypes.PickUpTowels when task.TaskStep == 0:
            {
                var targetConsole = task.FindSpecialConsole(
                    (Il2CppSystem.Func<Console, bool>)((Console c) => task.ValidConsole(c)));
                SetArrowTarget(task, targetConsole);
                break;
            }
        }
    }
}