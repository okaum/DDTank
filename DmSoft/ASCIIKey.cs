using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DDTank.DmSoft
{
	public static class ASCIIKey
	{
		public static Dictionary<char, int> CharDic = new Dictionary<char, int>()
			{
				{'Z', 90},
				{'X', 88},
				{'C', 67},
				{'B', 66},
				{'1', 49},
				{'2', 50},
				{'3', 51},
				{'4', 52},
				{'5', 53},
				{'6', 54},
				{'7', 55},
				{'8', 56},
				{'9', 57},
				{'0', 48},
			};

		public static Dictionary<string, int> SpecialDic = new Dictionary<string, int>()
			{
				{"Enter",13 }
			};
	}
}
