using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Zirael.SaveSystem;

public class Dummy : MonoBehaviour, ISave
{
    public SaveVariable<int> clicks = new SaveVariable<int>(0, "dummy_clicks");

    public List<SaveVariableBase> GetSaveVariables()
    {
        return new List<SaveVariableBase> { clicks };
    }

    public void OnLoad() {  }
    public void OnSave() {  }

    [ContextMenu("Interact")]
    public void Interact()
    {
        clicks.Value++;
    }
}

