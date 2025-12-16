using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DDTank.Enums
{
	public enum GameStatus
	{
		Unknown = 0,//未知
		MainSence,//主界面
		Hall,//大厅
		GameRoom,//房间中
		SelectFubenPre,
		SelectFubenPost,
		InGame,//游戏中
		Shoot,//攻击
		FanPaiStart,
		GameEnd,//翻牌或直接结束
	}
}
