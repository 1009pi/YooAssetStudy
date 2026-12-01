using Cysharp.Threading.Tasks;  
using UnityEngine;

namespace Game.AOT
{
    public class Launcher : MonoBehaviour
    {
        [SerializeField] private bool _showBootUI = true;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            if (_showBootUI)
                gameObject.AddComponent<BootUI>();
        }

        private async UniTaskVoid Start()
        {
            if(await BootFlow.RunAsync() == false)
            {
                Debug.LogError("[Boot] 启动流程失败，游戏未进入");
                return;
            }

            if(HotAssemblyLoader.StartGame() == false)
            {
                Debug.LogError("[Boot] 进入游戏失败，游戏未进入");
                return;
            }

            BootFlow.MarkUsableVersion();

            Debug.Log($"[Boot] 进入游戏，版本 {YooAssetBoot.PackageVersion}，回退={BootFlow.UsedFallback}");
        }
    }
}