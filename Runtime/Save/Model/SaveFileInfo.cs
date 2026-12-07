using System;

namespace Zirael.SaveSystem
{
    /// <summary>
    /// Info about save file
    /// </summary>
    public struct SaveFileInfo
    {
        public string Name;
        public DateTime DateTime;

        public SaveFileInfo(string name, DateTime dateTime)
        {
            Name = name;
            DateTime = dateTime;
        }
    }
}

