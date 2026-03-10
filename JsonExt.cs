using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace NDS_Watcher
{
	internal static class JsonExt
	{
		public static JsonObject EnsureObject(this JsonNode json)
		{
			if (json.GetValueKind() != JsonValueKind.Object) throw new InvalidDataException($"Json value for {json.GetPath()} has wrong type.");
			return json.AsObject()!;
		}

		public static int GetInt(this JsonObject json, string path, int? defaultValue = null)
		{
			JsonNode? val = json[path];
			if (val == null) return defaultValue ?? throw new InvalidDataException($"Json value for {json.GetPath()}.{path} is missing.");
			if (val.GetValueKind() != JsonValueKind.Number) throw new InvalidDataException($"Json value for {json.GetPath()}.{path} has wrong type.");
			return (int)val!;
		}

		public static uint GetUInt(this JsonObject json, string path, uint? defaultValue = null)
		{
			JsonNode? val = json[path];
			if (val == null) return defaultValue ?? throw new InvalidDataException($"Json value for {json.GetPath()}.{path} is missing.");
			if (val.GetValueKind() != JsonValueKind.Number) throw new InvalidDataException($"Json value for {json.GetPath()}.{path} has wrong type.");
			return (uint)val!;
		}

		public static JsonObject GetObject(this JsonObject json, string path, bool useDefault = false)
		{
			JsonNode? val = json[path];
			if (val == null)
			{
				if (useDefault)
					return new JsonObject();
				throw new InvalidDataException($"Json value for {json.GetPath()}.{path} is missing.");
			}
			return val.EnsureObject();
		}

		public static JsonArray GetArray(this JsonObject json, string path, bool useDefault = false)
		{
			JsonNode? val = json[path];
			if (val == null)
			{
				if (useDefault)
					return new JsonArray();
				throw new InvalidDataException($"Json value for {json.GetPath()}.{path} is missing.");
			}
			if (val.GetValueKind() != JsonValueKind.Array) throw new InvalidDataException($"Json value for {json.GetPath()}.{path} has wrong type.");
			return val.AsArray()!;
		}

		public static string GetString(this JsonObject json, string path, string? defaultValue = null)
		{
			JsonNode? val = json[path];
			if (val == null) return defaultValue ?? throw new InvalidDataException($"Json value for {json.GetPath()}.{path} is missing.");
			if (val.GetValueKind() != JsonValueKind.String) throw new InvalidDataException($"Json value for {json.GetPath()}.{path} has wrong type.");
			return (string)val!;
		}
	}
}
