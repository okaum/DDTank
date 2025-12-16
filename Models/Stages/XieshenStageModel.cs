using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DDTank.Models.Stages
{
	public class XieshenStageModel:BaseStageModel
	{
        public XieshenStageModel()
        {
            this.Angle = 10;
            this.Power = 55;
        }

		public override void Fire(string prop)
		{
			this.SetAngle(this.Angle);
			Shoot(prop, this.Power);
		}
	}
}
