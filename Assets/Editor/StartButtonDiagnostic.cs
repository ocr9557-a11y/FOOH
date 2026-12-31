using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using System.IO;
[InitializeOnLoad]
public static class StartButtonDiagnostic
{
    static double runAt;
    static StartButtonDiagnostic() { EditorApplication.playModeStateChanged += Change; }
    static void Change(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode) { runAt = EditorApplication.timeSinceStartup + 3; EditorApplication.update += Inspect; }
    }
    static void Inspect()
    {
        if (EditorApplication.timeSinceStartup < runAt) return;
        EditorApplication.update -= Inspect;
        var go = GameObject.Find("StartGame");
        var lines = new List<string>();
        lines.Add("StartGame: " + (go ? go.name : "missing"));
        if (go)
        {
            var btn = go.GetComponent<Button>();
            lines.Add("Button: " + (btn ? "interactable=" + btn.IsInteractable() + " listeners=" + btn.onClick.GetPersistentEventCount() : "missing"));
            if (btn && btn.onClick.GetPersistentEventCount() > 0)
                lines.Add("Listener: " + btn.onClick.GetPersistentTarget(0) + "." + btn.onClick.GetPersistentMethodName(0) + " " + btn.onClick.GetPersistentListenerState(0));
            var rt = go.GetComponent<RectTransform>();
            var canvas = go.GetComponentInParent<Canvas>();
            var cam = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            var pos = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
            lines.Add("Position " + pos + " screen " + Screen.width + "x" + Screen.height);
            if (EventSystem.current)
            {
                lines.Add("Module " + EventSystem.current.currentInputModule);
                var data = new PointerEventData(EventSystem.current) { position = pos };
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(data, hits);
                foreach (var hit in hits) lines.Add("Hit " + hit.gameObject.name + " depth=" + hit.depth + " click=" + ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit.gameObject));
                Application.LogCallback capture = (message, stack, type) => lines.Add("LOG " + type + " " + message + " " + stack);
                Application.logMessageReceived += capture;
                try
                {
                    if (hits.Count > 0) ExecuteEvents.ExecuteHierarchy<IPointerClickHandler>(hits[0].gameObject, data, ExecuteEvents.pointerClickHandler);
                    lines.Add("After click: active=" + go.activeInHierarchy);
                }
                catch (System.Exception e) { lines.Add("EXCEPTION " + e); }
                finally { Application.logMessageReceived -= capture; }
            }
            else lines.Add("No EventSystem");
        }
        File.WriteAllLines(@"C:\Users\user\Documents\Codex\2026-12-30\computer-use\work\diagnostic.txt", lines);
    }
}

