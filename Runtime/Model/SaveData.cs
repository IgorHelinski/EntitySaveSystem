using System.Collections.Generic;

namespace Zirael.SaveSystem
{
    /// <summary>
    /// Ramka danych z entity ID
    /// </summary>
    internal struct SaveData
    {
        public string GameEntityID { get; set; }
        public List<SaveVariableBase> SaveVariables { get; set; }

        public SaveData(string gameEntityID, List<SaveVariableBase> variables)
        {
            GameEntityID = gameEntityID;
            SaveVariables = variables;
        }
    }
}