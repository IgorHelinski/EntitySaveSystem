using Newtonsoft.Json;
using System;
using UnityEngine;

namespace Zirael.SaveSystem
{
    public class Vector4Converter : JsonConverter<Vector4>
    {
        public override void WriteJson(JsonWriter writer, Vector4 value, JsonSerializer serializer)
        {
            writer.WriteStartObject();
            writer.WritePropertyName("x"); writer.WriteValue(value.x);
            writer.WritePropertyName("y"); writer.WriteValue(value.y);
            writer.WritePropertyName("z"); writer.WriteValue(value.z);
            writer.WritePropertyName("w"); writer.WriteValue(value.w);
            writer.WriteEndObject();
        }

        public override Vector4 ReadJson(JsonReader reader, Type objectType, Vector4 existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            float x = 0, y = 0, z = 0, w = 0;
            while (reader.Read())
            {
                if (reader.TokenType == JsonToken.PropertyName)
                {
                    var prop = reader.Value.ToString();
                    reader.Read();
                    if (prop == "x") x = Convert.ToSingle(reader.Value);
                    if (prop == "y") y = Convert.ToSingle(reader.Value);
                    if (prop == "z") z = Convert.ToSingle(reader.Value);
                    if (prop == "w") w = Convert.ToSingle(reader.Value);
                }
                if (reader.TokenType == JsonToken.EndObject) break;
            }
            return new Vector4(x, y, z, w);
        }
    }
}
