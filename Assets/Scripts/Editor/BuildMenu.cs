using System.Linq;
using UnityEditor;
using UnityEditor.Build;

namespace Pokupka.Editor
{
    // Menu items that build the client and the dedicated server.
    public static class BuildMenu
    {
        [MenuItem("Multiplayer/Builds/Server_StandaloneLinux")]
        static void BuildLinuxServer()
        {
            Build(NamedBuildTarget.Server, BuildTarget.StandaloneLinux64, StandaloneBuildSubtarget.Server, "Builds/Server/Game.x86_64");
        }

        [MenuItem("Multiplayer/Builds/Client_StandaloneWindows64")]
        static void BuildWindowsClient()
        {
            Build(NamedBuildTarget.Standalone, BuildTarget.StandaloneWindows64, StandaloneBuildSubtarget.Player, "Builds/Client/Game.exe");
        }

        static void Build(NamedBuildTarget namedTarget, BuildTarget target, StandaloneBuildSubtarget subtarget, string path)
        {
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(namedTarget, target))
            {
                UnityEngine.Debug.LogError($"{target} build module is missing");
                return;
            }
            BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = path,
                target = target,
                subtarget = (int)subtarget,
            });
        }
    }
}
