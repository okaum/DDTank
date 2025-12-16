using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DDTank.Utils
{
	/// <summary>
	/// 计算力度
	/// </summary>
	public static class BallisticsCalculator
	{
		public static double OperateCalculateStrength(double angle, double wind, double dx, double dy)
		{
			if (dx == 0) return 0;

			if (angle > 90) angle = 180 - angle;

			// 常量
			//double r = 0.90289815;
			double r = 0.89927083;
			//double w = 6.33592869;
			double w = 5.8709153;
			//double g = -184.11666458;
			double g = -172.06527992;

			double shotAngle = angle;
			double positionAngle = Math.Atan2(dy, dx) * 180.0 / Math.PI;

			double xAngle = (shotAngle - positionAngle) * Math.PI / 180.0;
			double yAngle = (90 - shotAngle + positionAngle) * Math.PI / 180.0;
			double positionAngleRad = positionAngle * Math.PI / 180.0;

			// 内部函数：计算位置
			double ComputePosition(double v0, double f, double r_, double t)
			{
				double temp = f - r_ * v0;
				double ert = Math.Exp(-r_ * t);
				double right = temp * ert + f * r_ * t - temp;
				return right / (r_ * r_);
			}

			// 内层求 t，使 ComputePosition(vy, fy, r, t) = 0
			double GetTime(double v0, double fy_)
			{
				double t = 2.0; // 初值
				double tol = 1e-8;
				int maxIter = 100;
				for (int i = 0; i < maxIter; i++)
				{
					double f = ComputePosition(v0, fy_, r, t);
					if (Math.Abs(f) < tol) break;
					// 数值求导
					double df = (ComputePosition(v0, fy_, r, t + 1e-6) - f) / 1e-6;
					if (Math.Abs(df) < 1e-12) break;
					t = t - f / df;
				}
				return t;
			}

			// 外层求 F，使最终水平距离等于目标
			double SolveF(double F)
			{
				double vx = Math.Cos(xAngle) * F;
				double vy = Math.Cos(yAngle) * F;

				double fx_ = Math.Cos(positionAngleRad) * w * wind + Math.Sin(positionAngleRad) * g;
				double fy_ = -Math.Sin(positionAngleRad) * w * wind + Math.Cos(positionAngleRad) * g;

				double t = GetTime(vy, fy_);
				double pos = ComputePosition(vx, fx_, r, t);
				double dist = Math.Sqrt(dx * dx + dy * dy);

				return pos - dist;
			}

			// Newton-Raphson 求 F
			double Fsol = 100.0; // 默认值
			try
			{
				double F = 100.0; // 初值
				double tol = 1e-6;
				int maxIter = 50;
				for (int i = 0; i < maxIter; i++)
				{
					double f = SolveF(F);
					if (Math.Abs(f) < tol) break;
					double df = (SolveF(F + 1e-6) - f) / 1e-6;
					if (Math.Abs(df) < 1e-12) break;
					F = F - f / df;
				}
				Fsol = F;
			}
			catch
			{
				Fsol = 100;
			}

			if (Fsol > 100) return 100.0;
			if (Fsol < 0) return 0.0;
			return Fsol;
		}

		// 计算所需的力度F
		public static double OperateCalculateStrength2(double angleDeg, double wind, double dx, double dy)
		{
			double R = 0.89927083;
			double W = 5.8709153;
			double g = -172.06527992;
			double angle = angleDeg * Math.PI / 180.0;

			// solve函数: 给定力度F，计算水平位移误差
			double Solve(double F)
			{
				double vx = Math.Cos(angle) * F;
				double vy = Math.Sin(angle) * F;

				double ComputePosition(double v0, double f, double R, double t)
				{
					double temp = f - R * v0;
					double ert = Math.Exp(-R * t);
					double right = temp * ert + f * R * t - temp;
					return right / (R * R);
				}

				double GetTime(double v0)
				{
					// 我们使用简单的牛顿迭代法逼近时间
					double t = 100000; // 初始猜测
					for (int i = 0; i < 50; i++)
					{
						double y = ComputePosition(v0, g, R, t) - dy;
						double dy_dt = (ComputePosition(v0, g, R, t + 1e-3) - ComputePosition(v0, g, R, t)) / 1e-3;
						if (Math.Abs(dy_dt) < 1e-6) break;
						double delta = y / dy_dt;
						t -= delta;
						if (Math.Abs(delta) < 1e-6) break;
					}
					if (t <= 0)
					{
						return 0;
						//throw new Exception("Invalid time solution");
					}
					return t;
				}

				double time = GetTime(vy);
				return ComputePosition(vx, W * wind, R, time) - dx;
			}

			// 用牛顿法解 f(F) = 0
			double F0 = 100; // 初始猜测
			for (int i = 0; i < 50; i++)
			{
				double y = Solve(F0);
				double dy_dF = (Solve(F0 + 1e-3) - y) / 1e-3;
				if (Math.Abs(dy_dF) < 1e-6) break;
				double delta = y / dy_dF;
				F0 -= delta;
				if (Math.Abs(delta) < 1e-5) break;
			}

			if (F0 > 100)
				return 100;

			return F0;
		}
	}
}
