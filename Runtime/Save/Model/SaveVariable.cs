namespace Zirael.SaveSystem
{
    [System.Serializable]
    public abstract class SaveVariableBase
    {
        public abstract object GetValue();

        public abstract string GetName();

        public abstract void SetValue(object value);
    }

    [System.Serializable]
    public class SaveVariable<T> : SaveVariableBase
    {
        public string name;
        public T Value;

        public SaveVariable(T value, string name)
        {
            Value = value;
            this.name = name;
        }

        public override object GetValue()
        {
            return Value;
        }

        public override void SetValue(object value)
        {
            Value = (T)value;
        }

        public override string GetName()
        {
            return name;
        }
    }
}