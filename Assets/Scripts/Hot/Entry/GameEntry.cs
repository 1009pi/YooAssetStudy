using Cysharp.Threading.Tasks;
using Game.AOT;
using UnityEngine;
using YooAsset;
using Game.Hot.Framework;

namespace Game.Hot.GameEntry
{
    public class GameEntry : IHotAssemblyEntry
    {
        /// <summary>
        /// 用来验证代码热更，改变这个值 - 重新生成DLL - 只更新服务器资源
        /// 老安装包重启后应该打印新值
        /// </summary>
        public const string VersionTag = "hotupdate-v1.0.5";

        private const string PrefabLocation = "MainPanel";

        private const string lobbySceneLocation = "Assets/HotResources/Level_Lobby/Level_Lobby.unity";

        public void OnStart()
        {
            Debug.Log($"[HotUpdate] 启动，VersionTag = {VersionTag}");

            FrameworkDriver.Init();

            LoadMenuScene().Forget();
        }

        private async UniTaskVoid LoadMenuScene()
        {
            await UniTask.Delay(3000);
            bool loadSuccess = await ResSystem.LoadSceneAsync(lobbySceneLocation, UnityEngine.SceneManagement.LoadSceneMode.Single);
        }

    }
}