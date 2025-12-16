using CommunityToolkit.Mvvm.ComponentModel;
using MiniExcelLibs.Attributes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DDTank.Models
{
    public partial class UserModel:ObservableObject
    {
        /// <summary>
        /// 用户名
        /// </summary>
        [ObservableProperty]
        [ExcelColumnName("用户名")]
        string userName;
        /// <summary>
        /// 密码
        /// </summary>
        [ObservableProperty]
		[ExcelColumnName("密码")]
		string password;
        /// <summary>
        /// 等会儿游戏中要用到的神奇妙妙工具
        /// </summary>
        [ObservableProperty]
        [ExcelIgnore]
        GameModel game;
        /// <summary>
        /// 是不是小号-  1个大号带3个小号
        /// </summary>
        [ExcelColumnName("是否小号")]
        [ObservableProperty] bool isSmall;
    }
}
