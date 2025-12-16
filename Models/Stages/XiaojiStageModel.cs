using DDTank.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DDTank.Models.Stages
{
	public class XiaojiStageModel:BaseStageModel
	{
        public XiaojiStageModel()
        {
			this.Angle = 65;
        }
        public override void Fire(string prop)
		{
			//没找到BOSS，那就是该打笼子了
			Adjust();
			if (BossPosition.PosX == -1 && BossPosition.PosY == -1)
			{
				AdjustDirction(MoveDirection.Right);
				var angle = GetAngle();
				do
				{
					Move(MoveDirection.Right, 50, false);
					SetAngle(20);
				} while (Math.Abs(angle - 20) < 3);
				Shoot(50);
			}
			else
			{
				base.Fire(prop);
			}
		}
	}
}
