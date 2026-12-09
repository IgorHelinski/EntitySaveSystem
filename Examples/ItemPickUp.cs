using UnityEngine;
using Zirael.SaveSystem;

public class ItemPickUp : MonoBehaviour, ISave
{
    [SerializeField] private MeshRenderer meshRenderer;
    [SaveVariable("isPickedUp")] public bool IsPickedUp { get; set; } = false;
    

    [ContextMenu("Pickup")]
    public void PickUp()
    {
        IsPickedUp = true;
        UpdateState();
    }

    public void OnLoad()
    {
        UpdateState();
    }

    void UpdateState()
    {
        if (IsPickedUp)
        {
            meshRenderer.enabled = false;
        }
        else
        {
            meshRenderer.enabled = true;
        }
    }
}
