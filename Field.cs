using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using BizHawk.Client.Common;

namespace NDS_Watcher
{
	public interface FieldType
	{
		string Name { get; }
		int Size { get; }
		int Align { get; }

		Dictionary<string, Field> Fields { get; }

		Func<IMemoryApi, int, string> Read { get; }
	}

	public class Field
	{
		public required int offset;
		public required string name;
		
		public required FieldType type;

		public static bool IsPointerOrArray(FieldType type)
		{
			return type is Pointer;
		}
	}

}
