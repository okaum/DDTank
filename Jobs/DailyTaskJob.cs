using DDTank.Drivers;
using DDTank.Entity;
using DDTank.Models;
using MiniExcelLibs;
using Quartz;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Shapes;

namespace DDTank.Jobs
{
	/// <summary>
	/// 做的事情全部在这个Job里面了
	/// </summary>
	public class DailyTaskJob : IJob
	{

		public async Task Execute(IJobExecutionContext context)
		{
			
		}
	}
}
