using DDTank.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DDTank.Models.Stages
{
	public class BoguStageModel:BaseStageModel
	{
        public BoguStageModel():base()
        {
            this.Angle = 25;
            this.Power = 50;
        }

		public override void Adjust()
		{
			GetBossPosition();
			GetPlayerPosition();

			//左侧
			if (PlayerPosition.PosX < BossPosition.PosX)
			{
				AdjustDirction(MoveDirection.Right);
			}
			else
			{
				AdjustDirction(MoveDirection.Left);
			}

			GetBossPosition();
			GetPlayerPosition();
			this.BoxModel.Width = 96;
			this.BoxModel.Height = 58;
		}

	}
}
