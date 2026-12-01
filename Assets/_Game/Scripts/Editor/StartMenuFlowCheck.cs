using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using S.Battle;
using S.Battle.UI;
using S.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class StartMenuFlowCheck
{
    const string Pending = "StartMenuFlowCheck.Pending";
    const string Menu = "Assets/_Game/Res/Scene/Arena/Arena_Scene_StartMenu.unity";
    const string Arena = "Assets/_Game/Res/Scene/Arena/Arena_Scene_Map01.unity";
    static IEnumerator steps;
    static double deadline;
    static string waitingFor;

    public static void Run()
    {
        Check(Application.isBatchMode, "Run workspace/tools/test.ps1 -Suite StartMenu");
        var enabled = EditorBuildSettings.scenes.Where(scene => scene.enabled).ToArray();
        Check(enabled.Length >= 2 && enabled[0].path == Menu && enabled.Any(scene => scene.path == Arena), "Build scene order");
        EditorSceneManager.OpenScene(Menu);
        SessionState.SetBool(Pending, true);
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Register() => EditorApplication.update += Tick;

    static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    static void Tick()
    {
        if (!SessionState.GetBool(Pending, false) || !Application.isPlaying) return;
        try
        {
            if (steps == null)
            {
                deadline = EditorApplication.timeSinceStartup + 90;
                steps = Exercise();
            }
            Check(EditorApplication.timeSinceStartup < deadline, "Timed out waiting for " + waitingFor);
            if (steps.MoveNext()) return;
            Debug.Log("START MENU FLOW PASS");
            SessionState.SetBool(Pending, false);
            EditorApplication.Exit(0);
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            SessionState.SetBool(Pending, false);
            EditorApplication.Exit(1);
        }
    }

    static IEnumerator Exercise()
    {
        for (int pass = 0; pass < 2; pass++)
        {
            var control = Object.FindFirstObjectByType<StartMenuPlay>();
            Check(control && SceneManager.GetActiveScene().buildIndex == 0, "Start scene missing");
            var button = control.GetComponent<Button>();
            var events = EventSystem.current;
            waitingFor = "initial button focus";
            while (!events || events.currentSelectedGameObject != control.gameObject)
            {
                yield return null;
                events = EventSystem.current;
            }
            Check(Cursor.visible && Cursor.lockState == CursorLockMode.None, "Menu cursor");
            if (pass == 0)
            {
                Canvas.ForceUpdateCanvases();
                var rt = (RectTransform)button.transform;
                var pointer = new PointerEventData(events) {
                    position = RectTransformUtility.WorldToScreenPoint(button.GetComponentInParent<Canvas>().worldCamera, rt.TransformPoint(rt.rect.center)),
                    button = PointerEventData.InputButton.Left
                };
                var hits = new List<RaycastResult>();
                events.RaycastAll(pointer, hits);
                Check(hits.Count > 0 && hits[0].gameObject == control.gameObject, "Button does not receive pointer hits");
                ExecuteEvents.Execute(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
            }
            else
            {
                ExecuteEvents.Execute(events.currentSelectedGameObject, new BaseEventData(events), ExecuteEvents.submitHandler);
            }
            Check(!button.interactable, "Repeated activation is still possible");
            waitingFor = "Map01";
            while (SceneManager.GetActiveScene().path != Arena) yield return null;
            var battle = Object.FindFirstObjectByType<BattleSession>();
            Check(battle && battle.Playing && battle.Run != null && battle.Hp > 0 && Object.FindFirstObjectByType<BattleHudView>(), "Map01 failed to start");
            Check(!Object.FindFirstObjectByType<StartMenuPlay>() && Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length == 1, "Menu objects survived load");
            if (pass == 0)
            {
                battle.Restart();
                waitingFor = "restarted battle";
                while (battle) yield return null;
                Check(SceneManager.GetActiveScene().path == Arena && Object.FindFirstObjectByType<BattleSession>().Playing, "Restart target");
                var back = SceneManager.LoadSceneAsync(0);
                waitingFor = "return to menu for submit check";
                while (!back.isDone) yield return null;
            }
        }
    }
}
