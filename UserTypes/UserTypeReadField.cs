using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BizHawk.Client.Common;

namespace NDS_Watcher
{
	internal class UserTypeReadField : FieldType
	{
		public required string Name { get; init; }

		public int Size => 0;
		public int Align => 1;
		public bool SupportsWrite => false;

		private Dictionary<string, Field> _fields = [ ];
		public Dictionary<string, Field> Fields => _fields;

		public required string format;

		private UserType _parentType;
		public UserTypeReadField(UserType parent)
		{
			_parentType = parent;
		}

		public string Read(IMemoryApi memoryApi, int address)
		{
			if (format == "")
				return $"{Name} at {address:X8}";

			string[] formatParts = format.Split('{');

			StringBuilder result = new();
			bool isFieldPart = false;
			foreach (string part in formatParts)
			{
				if (isFieldPart)
				{
					if (part[0] == '{')
					{
						result.Append('{');
						result.Append(part);
					}
					else
					{
						// true field
						int index = part.IndexOf('}');
						if (index == -1)
						{
							// well, not really a field I guess
							result.Append('{');
							result.Append(part);
						}
						else
						{
							string fieldName = part.Substring(0, index);
							string remainingPart = part.Substring(index + 1);
							result.Append(StructReader.Read(fieldName, memoryApi, address, _parentType));
							result.Append(remainingPart);
						}
					}
				}
				else
				{
					result.Append(part);
					isFieldPart = true;
				}
			}

			return result.ToString();
		}

		public void Write(IMemoryApi memory, int address, string value) => throw new NotSupportedException();
	}
}
