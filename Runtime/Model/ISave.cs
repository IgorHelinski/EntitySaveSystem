namespace Zirael.SaveSystem
{
    /// <summary>
    /// Class that inherites this interface will be marked for save/load gather
    /// Any variable marked with the [SaveVariable("id")] attribute will be saved
    /// </summary>
    public interface ISave
    {
        // callbacks
        void OnLoad() { }
        void OnSave() { }
    }
}