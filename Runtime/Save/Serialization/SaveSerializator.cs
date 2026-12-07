using Newtonsoft.Json;
using System.Collections.Generic;

namespace Zirael.SaveSystem
{
    public class SaveSerializator
    {
        public JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            TypeNameHandling = TypeNameHandling.Auto,
            Converters = new List<JsonConverter>
        {
            new Vector3Converter(),
            new Vector2Converter(),
            new Vector4Converter()
        }
        };
    }
}