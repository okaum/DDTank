using CommunityToolkit.Mvvm.ComponentModel;
using DDTank.Models;
using MiniExcelLibs.Attributes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DDTank.Entity
{
	/// <summary>
	/// 自动登录
	/// </summary>
	public class User
	{
		/// <summary>
		/// 用户名
		/// </summary>
		[ExcelColumnIndex(0)]
		public string UserName { get; set; }
		/// <summary>
		/// 密码
		/// </summary>
		[ExcelColumnIndex(1)]
		public string Password { get; set; }
		/// <summary>
		/// 等会儿游戏中要用到的神奇妙妙工具
		/// </summary>
		[ExcelIgnore]
		public GameModel Game { get; set; }
		/// <summary>
		/// 是不是小号-  1个大号带3个小号
		/// </summary>
		[ExcelColumnIndex(2)]
		public bool IsSmall { get; set; }
	}
}
