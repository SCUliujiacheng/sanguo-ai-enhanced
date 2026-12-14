using System;
using UnityEngine;
using UnityEngine.Rendering;

[Serializable]
public class Resolution : MonoBehaviour
{
    public int screenWidth = 640;
    public int screenHeight = 480;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
    private static void InitializeAndroid()
    {
        if (Application.platform != RuntimePlatform.Android)
            return;

        if (!SplashScreen.isFinished)
            SplashScreen.Stop(SplashScreen.StopBehavior.StopImmediate);

        Application.targetFrameRate = 60;
    }

    public virtual void Start()
    {
        if (Application.platform != RuntimePlatform.Android)
            return;

        GetComponent<Camera>().orthographicSize = screenHeight / 2f;
        if (Screen.width != screenWidth || Screen.height != screenHeight || !Screen.fullScreen)
            Screen.SetResolution(screenWidth, screenHeight, fullscreen: true);
    }
}
