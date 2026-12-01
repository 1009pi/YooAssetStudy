using System.IO;
using HybridCLR;
using HybridCLR.Commands;
using UnityEditor;
using UnityEngine;

namespace Game.AOT.Editor
{
    /// <summary>
    /// 按 Assets/HotAssemblies/hotupdate_manifest.json 的配置，
    /// 把本地最新的热更程序集 / AOT 元数据程序集复制为 .dll.bytes 替换进 Assets/HotAssemblies，
    /// 两个独立入口：只替换热更（会先 CompileDll）、只替换 AOT
    /// </summary>
    public static class UpdateDllFiles
    {
        private const string ManifestPath = "Assets/HotAssemblies/hotupdate_manifest.json";
        private const string OutputDir = "Assets/HotAssemblies";

        [MenuItem("Tools/HotUpdate/Update HotUpdate Dll Files")]
        public static void UpdateHotUpdateDlls()
        {
            HotAssemblyManifest manifest = LoadManifest();
            if (manifest == null)
                return;

            BuildTarget target = EditorUserBuildSettings.activeBuildTarget;

            //先重新编译热更 dll，保证取到的是本地最新代码
            CompileDllCommand.CompileDll(target);

            int failed = CopyGroup("热更程序集", manifest.assemblies, SettingsUtil.GetHotUpdateDllsOutputDirByTarget(target));
            Finish(failed);
        }

        [MenuItem("Tools/HotUpdate/Update AOT Dll Files")]
        public static void UpdateAOTDlls()
        {
            HotAssemblyManifest manifest = LoadManifest();
            if (manifest == null)
                return;

            BuildTarget target = EditorUserBuildSettings.activeBuildTarget;

            int failed = CopyGroup("AOT元数据", manifest.aotMetadata, GetStrippedAOTDllDir(target));
            Finish(failed);
        }

        private static HotAssemblyManifest LoadManifest()
        {
            HotAssemblyManifest manifest = JsonUtility.FromJson<HotAssemblyManifest>(File.ReadAllText(ManifestPath));
            if (manifest == null)
                Debug.LogError($"[UpdateDllFiles] 清单解析失败：{ManifestPath}");
            return manifest;
        }

        private static void Finish(int failed)
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            if (failed > 0)
                Debug.LogError($"[UpdateDllFiles] 完成，{failed} 个文件替换失败");
            else
                Debug.Log("[UpdateDllFiles] 全部替换完成");
        }

        /// <summary>
        /// 裁剪后的 AOT dll：优先 HybridCLR 的 AssembliesPostIl2CppStrip（出包时拷贝），
        /// 没有则直接取 Bee 构建产物 ManagedStripped，两者内容相同
        /// </summary>
        private static string GetStrippedAOTDllDir(BuildTarget target)
        {
            string hybridclrDir = SettingsUtil.GetAssembliesPostIl2CppStripDir(target);
            if (Directory.Exists(hybridclrDir) && Directory.GetFiles(hybridclrDir, "*.dll").Length > 0)
                return hybridclrDir;

            string beeDir = target == BuildTarget.StandaloneWindows64
                ? "Library/Bee/artifacts/WinPlayerBuildProgram/ManagedStripped"
                : null;
            return beeDir;
        }

        private static int CopyGroup(string title, HotAssembly[] entries, string srcDir)
        {
            if (entries == null)
                return 0;

            int failed = 0;
            foreach (HotAssembly entry in entries)
            {
                if (string.IsNullOrEmpty(srcDir))
                {
                    Debug.LogError($"[UpdateDllFiles] {title} {entry.name}：当前平台 {EditorUserBuildSettings.activeBuildTarget} 没有可用的裁剪后 AOT dll 目录");
                    failed++;
                    continue;
                }

                string src = Path.Combine(srcDir, entry.location);
                string dst = Path.Combine(OutputDir, entry.location + ".bytes");

                if (!File.Exists(src))
                {
                    Debug.LogError($"[UpdateDllFiles] {title} 源文件不存在：{src}（请先构建一次对应平台的安装包）");
                    failed++;
                    continue;
                }

                File.Copy(src, dst, true);
                Debug.Log($"[UpdateDllFiles] {title} {entry.name}：{src} -> {dst}");
            }
            return failed;
        }
    }
}
