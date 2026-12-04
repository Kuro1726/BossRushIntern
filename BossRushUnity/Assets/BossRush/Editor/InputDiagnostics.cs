using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace BossRush.Editor {
    public static class InputDiagnostics {
        [Serializable] private sealed class Report {
            public bool playing, focused;
            public string[] devices;
            public string mouse;
        }
        [MenuItem("Boss Rush/Diagnostics/Record Input Devices")]
        public static void Record() {
            var report = new Report { playing = EditorApplication.isPlaying, focused = Application.isFocused,
                devices = InputSystem.devices.Select(d => $"{d.displayName}; native={d.native}; enabled={d.enabled}").ToArray(),
                mouse = Mouse.current == null ? "NONE" : Mouse.current.name };
            File.WriteAllText("../Tools/Local/editor-input.json", JsonUtility.ToJson(report, true));
        }
        [MenuItem("Boss Rush/Diagnostics/Restart Editor For Input")]
        public static void RestartForInput() {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before restarting.");
            if (SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save scene edits before restarting.");
            EditorApplication.OpenProject(Path.GetFullPath(Application.dataPath + "/.."),
                "-executeMethod", "BossRush.Editor.InputDiagnostics.OpenGameView", "-logFile", "../Tools/Local/UnityEditor-Input.log");
        }
        [MenuItem("Boss Rush/Open Game View")]
        public static void OpenGameView() {
            var type = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            var window = EditorWindow.GetWindow(type);
            window.Show(); window.Focus();
        }
    }
}
