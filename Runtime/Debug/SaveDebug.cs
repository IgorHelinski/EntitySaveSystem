using UnityEngine;

public class SaveDebug
{
    bool allowDebugLog { get; set; } = false;

    public void SetAllowDebugLog(bool allowDebugLog) => this.allowDebugLog = allowDebugLog;
    public bool GetAllowDebugLog() => allowDebugLog;

    public void PrintLog(string message)
    {
        if (allowDebugLog)
        {
            Debug.Log(message);
        }
    }
}