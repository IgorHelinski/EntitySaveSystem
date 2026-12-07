using System.Collections.Generic;

namespace Zirael.SaveSystem
{
    /// <summary>
    /// Ramka danych z entity ID
    /// </summary>
    public struct SaveData
    {
        public string UniqueID;
        public List<SaveVariableBase> SaveVariables;
    }
}