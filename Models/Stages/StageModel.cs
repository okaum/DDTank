using DDTank.DmSoft;
using DDTank.Enums;
using DDTank.Utils;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace DDTank.Models.Stages
{
    /// <summary>
    /// 关卡，所有的关卡继承这个，然后简单的给力度和角度就行
    /// 复杂的关再自己写逻辑
    /// </summary>
    public class BaseStageModel
    {
        //键盘对应的ASCII
        public static Dictionary<char, int> KeyDic = new Dictionary<char, int>()
            {
                {'Z', 90},
                {'X', 88},
                {'C', 67},
                {'B', 66},
                {'1', 49},
                {'2', 50},
                {'3', 51},
                {'4', 52},
            };

        public Damo DmSoft { get; set; }
        public Stage Stage { get; set; }
        public BoxModel BoxModel { get; set; }
        public PositionModel PlayerPosition { get; set; }
        public PositionModel BossPosition { get; set; }
        public MoveDirection CurrentDirection { get; set; }
        public int Angle { get; set; }
        public int Power { get; set; }

        public Action<string> LogAcition { get; set; }

        public BaseStageModel()
        {
            BoxModel = new BoxModel();
            BossPosition = new PositionModel();
            PlayerPosition = new PositionModel();
            this.Angle = 25;
            this.Power = 55;
        }

        /// <summary>
        /// 调整方向并获取位置
        /// </summary>
        public virtual void Adjust()
        {
            Thread.Sleep(10);
            //获取位置，屏距
            GetBoxModel();
            BoxModel.CaculateRange();
			GetBossPosition();
			GetPlayerPosition();

			//调整方向
			if (PlayerPosition.PosX < BossPosition.PosX)
			{
				AdjustDirction(MoveDirection.Right);
			}
			else
			{
				AdjustDirction(MoveDirection.Left);
			}

            //调整完再获取一次
			GetBossPosition();
			GetPlayerPosition();
		}

        /// <summary>
        /// 获取白框的高度和长度
        /// </summary>
        public virtual void GetBoxModel()
        {
            BoxModel = new BoxModel();
            int outX = -1, outY = -1;
            DmSoft.FindColor(760, 25, 1000, 125, "999999", 0.9, 0, out outX, out outY);
            BoxModel.LeftTopPos.PosX = outX;
            BoxModel.LeftTopPos.PosY = outY;
            DmSoft.FindColor(760, 25, 1000, 125, "999999", 0.9, 1, out outX, out outY);
            BoxModel.LeftBottomPos.PosX = outX;
            BoxModel.LeftBottomPos.PosY = outY;
            DmSoft.FindColor(760, 25, 1000, 125, "999999", 0.9, 2, out outX, out outY);
            BoxModel.RightTopPos.PosX = outX;
            BoxModel.RightTopPos.PosY = outY;
            DmSoft.FindColor(760, 25, 1000, 125, "999999", 0.9, 3, out outX, out outY);
            BoxModel.RightBottomPos.PosX = outX;
            BoxModel.RightBottomPos.PosY = outY;
        }

        /// <summary>
        /// 获取玩家位置
        /// </summary>
        public virtual void GetPlayerPosition()
        {
            Thread.Sleep(50);
            int outX = -1, outY = -1;
            DmSoft.FindColor(760, 25, 1000, 125, "0033cc", 0.8, 0, out outX, out outY);
            PlayerPosition.PosX = outX; PlayerPosition.PosY = outY;
        }
        /// <summary>
        /// 获取BOSS位置
        /// </summary>
        public virtual void GetBossPosition()
        {
            Thread.Sleep(50);
            int outX = -1, outY = -1;
            DmSoft.FindColor(760, 25, 1000, 125, "ff0000", 0.8, 0, out outX, out outY);
            BossPosition.PosX = outX; BossPosition.PosY = outY;
        }

        /// <summary>
        /// 识别角度
        /// </summary>
        /// <returns></returns>
        public virtual int GetAngle()
        {
			DmSoft.UseDict(0);
			var angle = DmSoft.Ocr(24, 556, 73, 575, "9a4684-503F5B|4f9b9f-564C60|b76929-3C663A|85bf2c-8A5F2C", 0.9);
            if (string.IsNullOrEmpty(angle))
                angle = "0";
            return Convert.ToInt32(angle);
		}

        /// <summary>
        /// 识别风力，不准确，大部分时候为0
        /// </summary>
        /// <returns></returns>
		public virtual double GetWind()
        {
            //DmSoft.Capture(0,0,1000,600,"D:\\DDT.bmp");

            DmSoft.UseDict(1);
            Thread.Sleep(50);

            var wind = DmSoft.Ocr(473, 19, 496, 45, "4949e7-909090|ffc863-808080|52afaf-808080|ffff9e-404040", 0.8);
            DmSoft.UseDict(1);
            Thread.Sleep(50);
            var windsmall = DmSoft.Ocr(504, 21, 530, 44, "4949e7-909090|ffc863-808080|52afaf-808080|ffff9e-404040", 0.8);

            if (string.IsNullOrEmpty(wind))
                wind = "0";
            if (string.IsNullOrEmpty(windsmall))
                windsmall = "0";
            int left = 0;
            int right = 0;
            for (int i = 0; i < 3; i++)
            {
                int outX = -1,outY = -1;
                DmSoft.FindPic(459, 25, 475, 38, "C:\\test_game\\左风向.bmp|C:\\test_game\\左风向1.bmp|C:\\test_game\\左风向2.bmp|C:\\test_game\\左风向3.bmp|C:\\test_game\\左风向4.bmp", "303030", 0.9, 0, out outX, out outY);
                if (outX >= 0 && outY >= 0)
                {
                    left++;
                }
            }
            var totalWind = Convert.ToDouble(wind) + Convert.ToDouble(windsmall) * 0.1;

            if (left > right)
            {
                if (PlayerPosition.PosX - BossPosition.PosX <= 0)
                    totalWind *= -1;
            }
            else
            {
                if (PlayerPosition.PosX - BossPosition.PosX >= 0)
                    totalWind *= -1;
            }
            return totalWind;
        }

        /// <summary>
        /// 设置角度
        /// </summary>
        public virtual void SetAngle()
        {
            this.SetAngle(this.Angle);
        }

        public virtual int SetAngle(int angle)
        {
            var currentAngle = GetAngle();
			if (angle - currentAngle > 0)
			{
				for (int i = 0; i < angle - currentAngle; i++)
				{
					DmSoft.KeyDown(38);
					DmSoft.KeyUp(38);
				}
			}
			else
			{
				for (int i = 0; i < currentAngle - angle; i++)
				{
					DmSoft.KeyDown(40);
					DmSoft.KeyUp(40);
				}
			}
            Thread.Sleep(10);
            //获取角度，有时候设置不到目标角度
			return GetAngle();
        }

        /// <summary>
        /// 攻击
        /// </summary>
        /// <param name="prop"></param>
        /// <param name="power"></param>
        public virtual void Shoot(string prop,double power)
        {
            foreach (var item in prop.ToUpper())
            {
                DmSoft.KeyPress(ASCIIKey.CharDic[item]);
				Thread.Sleep(20);
			}

			Shoot(power);
		}

        /// <summary>
        /// 攻击
        /// </summary>
        /// <param name="power"></param>
        public virtual void Shoot(double power)
        {
            //力度小于10
            if (power < 10)
            {
                DmSoft.KeyDown(32);
                Thread.Sleep(100);
                DmSoft.KeyUp(32);
                return;
            }
            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();
            //5s后放手
            while (stopwatch.ElapsedMilliseconds <5000)
            {
                //var x = (496.0 / 100 * power) + 151 - 4;
                if(power == 100)
                {
                    power = 90;
                }
                //这里给识别位置往后移动了点，力气会比计算的大一点
                //如果力度是100就停不了
                var x = (496.0 / 100 * power) + 175;
                var xx = x + 5;
                if (power > 90)
                {
                    x -= 25;
                }

                int outX = -1, outY = -1;
                DmSoft.FindPic(101, 567, 145, 594, "C:\\test_game\\力度.bmp", "000000", 0.9, 0, out outX, out outY);
                if (outX < -1 && outY < -1)
                    break;
                DmSoft.FindColor(348, 278, 353, 284, "fffa78", 1.0, 0, out outX, out outY);
                if (outX >= 0 && outY >= 0)
                    break;
                DmSoft.FindColor((int)x, 581, (int)xx, 584, "dfa451-202020|efaa58-202020", 0.9, 0, out outX, out outY);
                if (outX >= 0 && outY >= 0)
                {
                    LostFocus();
                    DmSoft.KeyUp(32);
                    break;
                }
                else
                {
                    DmSoft.KeyDown(32);
                }
                Thread.Sleep(10);
            }


        }
        /// <summary>
        /// 调整朝向
        /// </summary>
        /// <param name="direction"></param>

        public virtual void AdjustDirction(MoveDirection direction)
        {

            if (direction == MoveDirection.Left)
            {
                DmSoft.KeyPress(37);
            }
            else
                DmSoft.KeyPress(39);

            CurrentDirection = direction;
		}
        /// <summary>
        /// 移动
        /// </summary>
        /// <param name="direction">方向</param>
        /// <param name="time">时间</param>
        /// <param name="needReverse">移动完要不要回头</param>

        public virtual void Move(MoveDirection direction,int time,bool needReverse = false)
        {
            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();
            while (stopwatch.ElapsedMilliseconds < time)
            {

                if (direction == MoveDirection.Left)
                {
                    DmSoft.KeyDown(37);
                }
                else
                {
                    DmSoft.KeyDown(39);
                }
                Thread.Sleep(10);
            }
			if (direction == MoveDirection.Left)
			{
				DmSoft.KeyUp(37);
				if (needReverse)
					DmSoft.KeyPress(39);
			}
			else
			{
				DmSoft.KeyUp(39);
				if (needReverse)
					DmSoft.KeyPress(37);
			}
		}
        /// <summary>
        /// 跳过
        /// </summary>
        public virtual void Pass()
        {
            int intX =-1,intY =-1;
			DmSoft.FindPic(475, 156, 490, 177, "C:\\test_game\\PASS.bmp", "202020", 0.9, 0, out intX, out intY);
			if (intX >= 0 && intY >= 0)
			{
                Click(intX, intY);
			}
		}
        /// <summary>
        /// 攻击
        /// </summary>
        /// <param name="prop"></param>
        public virtual void Fire(string prop)
        {
            double strength = 0;
            do
            {
                this.Adjust();
                var angle = this.SetAngle(this.Angle);
                var distanceX = Math.Abs(PlayerPosition.PosX - BossPosition.PosX) / (BoxModel.Width / 10.0);
                var distanceY = (PlayerPosition.PosY - BossPosition.PosY) / (BoxModel.Height / 10.0);
                var wind = this.GetWind();
                strength = BallisticsCalculator.OperateCalculateStrength(Convert.ToDouble(angle), wind, distanceX, distanceY);

                LogAcition($"角度:{angle},屏距:{distanceX},高差:{distanceY},风:{wind},力度{strength}");
                if (PlayerPosition.PosX == -1 || PlayerPosition.PosY == -1 || BossPosition.PosX == -1 || BossPosition.PosX == -1
                    || BoxModel.Width <= 0 || BoxModel.Height <= 0)
                    strength = this.Power;
            } while (strength > 100  || strength == double.NaN);
			this.Shoot(prop, strength);
		}

        /// <summary>
        /// 退出
        /// </summary>
        public virtual void ExitFuben()
        {
            Click(986, 13);
            Task.Delay(50).Wait();
            Click(435, 335);
        }

		public void LostFocus()
		{
			int intX = -1, intY = -1;

			var dm_ret = DmSoft.FindPic(467, 351, 478, 359, "C:\\test_game\\继续操作.bmp", "101010", 0.8, 0, out intX, out intY);

			if (intX >= 0 && intY >= 0)
			{
				Click(0, 0);
			}
		}


		public void Click(int x, int y)
		{
			Task.Delay(10).Wait();
			DmSoft.MoveTo(x, y);

			Random random = new Random();
			var value = random.Next(10, 99);
			//Task.Delay(value * 2).Wait();

			DmSoft.LeftClick();

		}
	}
}
