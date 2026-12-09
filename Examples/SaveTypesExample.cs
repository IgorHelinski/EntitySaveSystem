using UnityEngine;
using Zirael.SaveSystem;

public class SaveTypesExample : MonoBehaviour, ISave
{
    [SaveVariable("int")] public int val_int = 2077;
    [SaveVariable("string")] public string val_string = "this is A têst œtring";
    [SaveVariable("bool")] public bool val_bool = false;
    [SaveVariable("vector")] public Vector2 val_v2 = new Vector2(16, 8);
    [SaveVariable("struct")] public TestStruct val_struct = new TestStruct(6, 7);

    [System.Serializable]
    public struct TestStruct
    {
        public int x;
        public int y;

        public TestStruct(int _x, int _y)
        {
            x = _x; 
            y = _y; 
        }
    }
}


