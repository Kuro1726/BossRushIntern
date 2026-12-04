using System.Threading.Tasks;
using UnityEditor;
using MCPForUnity.Editor.Services;
namespace BossRush.Editor {
    public static class McpBootstrap {
        [InitializeOnLoadMethod]
        private static void AutoConnect() {
            if (!UnityEngine.Application.isBatchMode) EditorApplication.delayCall += Connect;
        }
        public static async void Connect() {
            EditorPrefs.SetString("MCPForUnity.HttpUrl", "http://127.0.0.1:8087");
            EditorConfigurationCache.Instance.SetUseHttpTransport(true);
            await MCPServiceLocator.Bridge.StartAsync();
        }
    }
}
