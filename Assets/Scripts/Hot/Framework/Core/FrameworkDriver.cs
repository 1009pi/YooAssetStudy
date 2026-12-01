namespace Game.Hot.Framework
{
    public static class FrameworkDriver
    {
        public static void Init()
        {
            EventSystem.Init();
            ResSystem.Init();
            TimerSystem.Init();
            GameObjectPoolSystem.Init();
            ModuleCenter.Init();
            UISystem.Init();
        }

        public static void Update(float deltaTime, float unscaleDeltaTime)
        {
            TimerSystem.Update(deltaTime, unscaleDeltaTime);
            ModuleCenter.Update(deltaTime);
            UISystem.Update(deltaTime);
        }

        public static void Shutdown()
        {
            UISystem.Shutdown();
            ModuleCenter.Shutdown();
            TimerSystem.Shutdown();
            GameObjectPoolSystem.Shutdown();
            ClassPool.ClearAll();
            ResSystem.Shutdown();
            EventSystem.Shutdown();
        }
    }
}