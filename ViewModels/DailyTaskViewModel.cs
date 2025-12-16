using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DDTank.Entity;
using DDTank.Models;
using MiniExcelLibs;
using Quartz.Impl;
using Quartz;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DDTank.Jobs;
using System.IO;
using DDTank.Drivers;

namespace DDTank.ViewModels
{
    public partial class DailyTaskViewModel:ObservableObject
    {
        [ObservableProperty]
        UserModel mainUser;
        //小号
        [ObservableProperty]
        ObservableCollection<UserModel> users;

        public DailyTaskViewModel()
        {

        }
        [RelayCommand]
        void LoadUser()
        {
			var filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Info", "Users.xlsx");
			var Users = MiniExcel.Query<User>("Info\\Users.xlsx").ToList();
		}

		[RelayCommand]
		void StartManual()
		{
			DailyTaskProcess dailyTaskProcess = new();
			dailyTaskProcess.Execute();
		}

		IScheduler scheduler;
		/// <summary>
		/// 启动定时人物
		/// </summary>
		[RelayCommand]
        public async Task StartQuartz()
		{ 
			StdSchedulerFactory factory = new StdSchedulerFactory();
			scheduler = await factory.GetScheduler();

			await scheduler.Start();
			await Task.Delay(TimeSpan.FromSeconds(10));

			IJobDetail job = JobBuilder.Create<DailyTaskJob>()
			 .WithIdentity("DailyTaskJob", "GroupFirst")
			 .Build();

			ITrigger trigger = TriggerBuilder.Create()
			 .WithIdentity("DailyTaskTrigger", "GroupFirst")
			 .WithCronSchedule("0 22 1 * * ?")
			 //.WithCronSchedule("0 0 12 * * ?")
			 .StartNow()
			 .Build();

			await scheduler?.ScheduleJob(job, trigger);
		}

        [RelayCommand]
        public async Task StopQuartz()
        {
			await scheduler?.Shutdown();
        }


	}
}
