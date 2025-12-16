using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DDTank.Models
{
	public partial class BoxModel:ObservableObject
	{
		[ObservableProperty]
		PositionModel leftTopPos;
		[ObservableProperty]
		PositionModel leftBottomPos;
		[ObservableProperty]
		PositionModel rightTopPos;
		[ObservableProperty]
		PositionModel rightBottomPos;

        public int Width { get; set; }
        public int Height { get; set; }
        public BoxModel()
        {
            leftTopPos = new PositionModel();
			leftBottomPos = new PositionModel();
			rightTopPos = new PositionModel();
			rightBottomPos = new PositionModel();
        }

		public void CaculateRange()
		{
			this.Width = Math.Abs(RightBottomPos.PosX - LeftBottomPos.PosX);
			this.Height = Math.Abs(RightBottomPos.PosY - RightTopPos.PosY);
		}
    }
}
