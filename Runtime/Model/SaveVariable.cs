using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Reflection;
using UnityEngine;

namespace Zirael.SaveSystem
{
    [System.Serializable]
    public abstract class SaveVariableBase
    {
        public abstract string GetName();

        public abstract void SetPath(string path);
        public abstract string GetPath();

        public abstract object GetValue();
        public abstract void SetValue(object value);

        public abstract bool GetDirty();
        public abstract void SetDirty(bool dirty);
    }

    /// <summary>
    /// Plain value container that goes into SaveData and gets serialized
    /// </summary>
    [System.Serializable]
    public class SaveVariable<T> : SaveVariableBase
    {
        [JsonProperty] readonly string Name;

        public string Path;

        public bool IsDirty { get; private set; } = false;

        T _value;
        public T Value
        {
            get => _value;
            set
            {
                SetDirty(true);
                _value = value;
            }
        }

        public SaveVariable(T value, string name)
        {
            _value = value;
            Name = name;
        }

        public override string GetPath() => Path;
        public override void SetPath(string path) => Path = path;

        public override object GetValue() => Value;
        public override void SetValue(object value) => Value = (T)value;

        public override bool GetDirty() => IsDirty;
        public override void SetDirty(bool dirty) => IsDirty = dirty;

        public override string GetName() => Name;
    }

    /// <summary>
    /// Marks a field or property to be saved: [SaveVariable("id")]
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public class SaveVariableAttribute : PropertyAttribute
    {
        public string Name { get; private set; }

        public SaveVariableAttribute(string name)
        {
            Name = name;
        }
    }

    /// <summary>
    /// Wrapper for the [SaveVariable("id")] attribute
    /// </summary>
    internal sealed class MemberAccessor
    {
        readonly object target;
        readonly FieldInfo field;
        readonly PropertyInfo property;

        public string Name { get; }

        public MemberAccessor(object target, MemberInfo member, string name)
        {
            this.target = target;
            Name = name;
            field = member as FieldInfo;
            property = member as PropertyInfo;
        }

        Type MemberType => field != null ? field.FieldType : property.PropertyType;

        public object Get()
            => field != null ? field.GetValue(target) : property.GetValue(target);

        public void Set(object value)
        {
            object converted = Convert(value);
            if (field != null) field.SetValue(target, converted);
            else if (property.CanWrite) property.SetValue(target, converted);
        }

        /// <summary>
        /// Creates a SaveVariable&lt;T&gt; holding the current live value
        /// </summary>
        public SaveVariableBase ToSaveVariable()
        {
            Type type = typeof(SaveVariable<>).MakeGenericType(MemberType);
            return (SaveVariableBase)Activator.CreateInstance(type, Get(), Name);
        }

        object Convert(object value)
        {
            Type t = MemberType;
            if (value == null) return t.IsValueType && Nullable.GetUnderlyingType(t) == null
                ? Activator.CreateInstance(t)
                : null;
            if (t.IsInstanceOfType(value)) return value;
            if (value is JToken token) return token.ToObject(t);

            t = Nullable.GetUnderlyingType(t) ?? t;
            if (t.IsEnum) return Enum.ToObject(t, value);
            return System.Convert.ChangeType(value, t);
        }
    }
}