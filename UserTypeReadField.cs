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

		private Dictionary<string, Field> _fields = [ ];
		public Dictionary<string, Field> Fields => _fields;

		public Func<IMemoryApi, int, string> Read => ReadWithFormat;

		public required string format;

		private UserType _parentType;
		public UserTypeReadField(UserType parent)
		{
			_parentType = parent;
		}

		private string ReadWithFormat(IMemoryApi memory, int address)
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
							StructReader reader = new(address, _parentType);
							result.Append(reader.Read(fieldName));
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
	}
}
