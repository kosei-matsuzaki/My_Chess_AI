using UnityEngine;

public static class Logger 
{
    public static void Log(string message) 
    {
        Debug.Log(message);
    }

    public static void Warn(string message) 
    {
        Debug.LogWarning(message);
    }
}