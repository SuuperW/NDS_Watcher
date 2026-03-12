using System.Collections.Generic;
using System.IO;
using System.Linq;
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

		public static bool GetBool(this JsonObject json, string path, bool? defaultValue = null)
		{
			JsonNode? val = json[path];
			if (val == null) return defaultValue ?? throw new InvalidDataException($"Json value for {json.GetPath()}.{path} is missing.");
			if (val.GetValueKind() != JsonValueKind.True && val.GetValueKind() != JsonValueKind.False) throw new InvalidDataException($"Json value for {json.GetPath()}.{path} has wrong type.");
			return (bool)val!;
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

		public static IEnumerable<T> GetArray<T>(this JsonObject json, string path, bool useDefault = false)
		{
			JsonNode? val = json[path];
			if (val == null)
			{
				if (useDefault)
					return [];
				throw new InvalidDataException($"Json value for {json.GetPath()}.{path} is missing.");
			}
			if (val.GetValueKind() != JsonValueKind.Array) throw new InvalidDataException($"Json value for {json.GetPath()}.{path} has wrong type.");
			return val.AsArray()!.GetValues<T>();
		}

		public static string GetString(this JsonObject json, string path, string? defaultValue = null)
		{
			JsonNode? val = json[path];
			if (val == null) return defaultValue ?? throw new InvalidDataException($"Json value for {json.GetPath()}.{path} is missing.");
			if (val.GetValueKind() != JsonValueKind.String) throw new InvalidDataException($"Json value for {json.GetPath()}.{path} has wrong type.");
			return (string)val!;
		}


		public static void SetArray(this JsonObject json, string path, IEnumerable<string> values)
		{
			// one would think `JsonValue.Create<string[]>(values)` would work, but https://github.com/dotnet/aspnetcore/issues/55692 ... and I don't want to be using reflection!
			JsonArray array = new();
			foreach (string value in values)
			{
				array.Add(value);
			}
			json[path] = array;
		}
	}
}
