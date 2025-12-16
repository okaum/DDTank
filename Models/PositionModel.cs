using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DDTank.Models
{
	public partial class PositionModel:ObservableObject
	{
		[ObservableProperty]
		public int posX;
		[ObservableProperty]
		public int posY;

        public PositionModel()
        {
			PosX = -1;
			PosY = -1;
        }
    }
}
