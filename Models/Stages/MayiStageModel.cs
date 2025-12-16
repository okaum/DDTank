using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DDTank.Models.Stages
{
	public class MayiStageModel:BaseStageModel
	{
        public MayiStageModel():base()
        {
            this.Angle = 30;
            this.Power = 70;
        }
    }
}
