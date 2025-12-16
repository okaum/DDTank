using DDTank.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DDTank.Models.Stages
{
	public class RenyuStageModel : BaseStageModel
	{
        public RenyuStageModel() : base()
		{
			this.Stage = Stage.人鱼宝藏;
			this.Angle = 28;
			this.Power = 45;
		}

	}
}
