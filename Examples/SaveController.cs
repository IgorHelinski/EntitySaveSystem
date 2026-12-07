using UnityEngine;
using Zirael.SaveSystem;

public class SaveController : MonoBehaviour
{
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F5))
        {
            SaveSystem.Save("quicksave");
        }

        if (Input.GetKeyDown(KeyCode.F6))
        {
            SaveSystem.Load("quicksave");
        }
    }
}