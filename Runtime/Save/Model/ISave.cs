using NUnit.Framework;
using System.Collections.Generic;

namespace Zirael.SaveSystem
{
    public interface ISave
    {
        List<SaveVariableBase> GetSaveVariables();

        void OnLoad() { }
        void OnSave() { }
    }
}