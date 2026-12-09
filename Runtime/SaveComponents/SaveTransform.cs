using UnityEngine;

namespace Zirael.SaveSystem
{
    public class SaveTransform : MonoBehaviour, ISave
    {
        [SaveVariable("position")] public Vector3 position { get; set; }
        [SaveVariable("rotation")] public Vector3 rotation { get; set; }
        [SaveVariable("scale")] public Vector3 scale { get; set; }

        public void OnSave()
        {
            position = transform.position;
            rotation = transform.rotation.eulerAngles;
            scale = transform.localScale;
        }

        public void OnLoad()
        {
            transform.position = position;
            transform.rotation = Quaternion.Euler(rotation);
            transform.localScale = scale;
        }

    }
}
