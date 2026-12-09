using System;

namespace Zirael.SaveSystem
{
    /// <summary>
    /// Info about save file
    /// </summary>
    public struct SaveFileData
    {
        public string Name; // Display name of the save file
        public DateTime DateTime;

        public string FileName; // File name on disk

        public SaveFileData(string name, DateTime dateTime, string fileName)
        {
            Name = name;
            DateTime = dateTime;
            FileName = fileName;
        }
    }
}

