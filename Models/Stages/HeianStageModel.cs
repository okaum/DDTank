using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DDTank.Models.Stages
{
	public class HeianStageModel:BaseStageModel
	{
        public int FireCount { get; set; }
        public HeianStageModel()
        {
			this.Angle = 25;
			this.Power = 60;
            FireCount = 0;
        }
		public override void Adjust()
		{
			base.Adjust();
			int outX = -1, outY = -1;
			var offsets = "-3|0|FF0000,3|0|FF0000,0|-3|FF0000,0|3|FF0000";
			var colorString = DmSoft.FindMultiColorEx(760, 25, 1000, 125, "FF0000", offsets, 0.8, 0);
			var colorCount = DmSoft.GetResultCount(colorString);
			LogAcition($"找到{colorCount}个敌人");
			if (colorCount > 1)
			{
				Thread.Sleep(50);
				this.Move(Enums.MoveDirection.Left, 2000, true);
				
				LogAcition($">1个，开始移动");
				base.Adjust();
			}
		}
		/// <summary>
		/// 变角打，有的还是够不到，可能要带个引导
		/// </summary>
		/// <param name="prop"></param>
		public override void Fire(string prop)
		{
			if (FireCount > 10)
			{
				ExitFuben();
				return;
			}


			// VBS语法示例
			int outX = -1, outY = -1;
			Adjust();
			var offsets = "-3|0|FF0000,3|0|FF0000,0|-3|FF0000,0|3|FF0000";
			var colorString = DmSoft.FindMultiColorEx(760, 25, 1000, 125, "FF0000",offsets, 0.8, 0);
			var colorCount = DmSoft.GetResultCount(colorString);
			int index = 0;
			int lastX = -1;
			int lastY = -1;
			bool shoot = false;
			bool reverseShoot = false;
			if (colorCount > 1)
			{
				while (index < colorCount)
				{
					DmSoft.GetResultPos(colorString, index, out outX, out outY);
					LogAcition($"敌人位置 x:{outX} y:{outY}");
					LogAcition($"玩家位置 x:{PlayerPosition.posX} y:{PlayerPosition.posY}");
					var x = Convert.ToInt32(outX);
					var y = Convert.ToInt32(outY);
					var dx = x - (PlayerPosition.PosX + 6);
					var dy = (PlayerPosition.PosY + 6) - y;
					index++;
					if (Math.Abs(lastX - x) < 3 && Math.Abs(lastY - y) < 3)
					{
						LogAcition($"打过了，下一个");
						lastX = x;
						lastY = y;
						continue;
					}

					if (dy < 0)
					{
						LogAcition($"不是火，下一个");
						lastX = x;
						lastY = y;
						continue;
					}
					// 使用Math.Atan2计算弧度
					double radians = Math.Atan2(dy, dx);
					// 转换为角度
					double degrees = radians * (180.0 / Math.PI);

					var angle = degrees + 5;

					if ((double)dx / (BoxModel.Width / 10.0) >= 5)
					{
						angle += 3;
					}
					if ((double)dy / (BoxModel.Height / 10.0) >= 5)
					{
						angle += 3;
					}

					if (reverseShoot)
						angle = 180 - angle;

					LostFocus();
					if (!shoot)
					{
						shoot = true;
						this.SetAngle((int)angle);
						if (angle > 65)
						{
							angle = 180 - angle;
							do
							{
								Move(Enums.MoveDirection.Right, 200, true);
								SetAngle((int)angle);
							} while (Math.Abs(GetAngle() - angle) > 3);
							reverseShoot = true;
						}
						this.Shoot("2114", 99);
						LogAcition($"发射");
					}
					Thread.Sleep(200);
					this.SetAngle((int)angle);
					LogAcition($"设置角度{angle}");
					lastX = x;
				}
			}
			else if(colorCount == 0)
			{
				this.Shoot("b234",0);
			}
			else
			{
				base.Fire(prop);
			}

			FireCount++;
		}
	}
}
