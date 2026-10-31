using Yarn.Unity;

public static class BlinkYarnCommands
{
    [YarnCommand("RequestBlinkInScene")]
    public static void RequestBlinkInScene(string sceneName, string objectName)
    {
        BlinkRequestRegistry.Request(sceneName, objectName);
    }
}
