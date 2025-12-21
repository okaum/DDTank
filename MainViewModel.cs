using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using DDTank.Collections;
using DDTank.DmSoft;
using DDTank.Models;
using DDTank.ViewModels;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Timers;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace DDTank
{
	public partial class MainViewModel:ObservableObject
	{
		[ObservableProperty]
		public ObservableCollection<GameModel> games;
		[ObservableProperty]
		ObservableCollection<string> logs;

		[ObservableProperty] int totalPassCount;
		[ObservableProperty] string time;
		[ObservableProperty] string efficiency;
		Damo DmSoft { get; set; }
		Stopwatch stopWatch;

		DispatcherTimer timer;

		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(StartCommand))]
		[NotifyCanExecuteChangedFor(nameof(StopCommand ))]
		private bool canAuto = true;

		[ObservableProperty]
		DailyTaskViewModel dailyTaskViewModel;

		public MainViewModel()
		{
			RegisterDamo();
			InitTimer();
			DailyTaskViewModel = new();
		}





		void InitTimer()
		{
			timer = new DispatcherTimer();
			timer.Interval = TimeSpan.FromSeconds(1);
			timer.Tick += (o, e) =>
			{
				this.TotalPassCount = 0;
				foreach (var item in Games)
				{
					TotalPassCount += item.PassCount;
				}

				if (stopWatch.IsRunning)
				{
					TimeSpan timeSpan = stopWatch.Elapsed;
					Time = string.Format("{0}时{1}分{2}秒",timeSpan.Hours,timeSpan.Minutes,timeSpan.Seconds);
					Efficiency = string.Format("{0:F2}/分",TotalPassCount / timeSpan.TotalMinutes);
				}
			};
			stopWatch = new Stopwatch();
			stopWatch.Reset();
		}

		void RegisterDamo()
		{
			DmSoft = new Damo();
			// 免注册调用大漠插件
			var registerDmSoftDllResult = RegisterDmSoft.RegisterDmSoftDll();
			if (!registerDmSoftDllResult)
			{
				MessageBox.Show("大漠插件注册失败");
				App.Current.Shutdown();
			}

		}

		[RelayCommand(CanExecute = nameof(CanStart))]
		void Start()
		{
			//开始的时候不是空的，先把里面的都释放掉
			if (Games != null)
			{
				foreach (var item in Games)
				{
					item?.Stop();
					item?.Dispose();
				}
			}
			Games?.Clear();
			Games = new ObservableCollection<GameModel>();
			Logs = new ObservableCollection<string>();

			StartTimer();

			//找到游戏的Handle
			var hwnds = DmSoft.EnumWindow(0, "", "MacromediaFlashPlayerActiveX", 2);
			if (string.IsNullOrEmpty(hwnds))
				return;
			int index = 1;
			foreach (var hwnd in hwnds.Split(","))
			{
				GameModel model = new GameModel(index)
				{
					HWND = Convert.ToInt32(hwnd)
				};

				model.LogAction = Log;

				model.Init();

				index++;

				Games.Add(model);
			}
			CanAuto = false;
		}


		public bool CanStart()
		{
			return CanAuto;
		}

		public bool CanStop()
		{
			return !CanStart();
		}

		[RelayCommand(CanExecute = nameof(CanStop))]
		void Stop() 
		{
			StopTimer();
			if (Games == null)
				return;
			foreach(var game in Games)
			{
				game?.Stop();
			}
			Games.Clear();
			CanAuto = true;
		}
		[RelayCommand]
		void Capture(object o)
		{
			if (o is GameModel game)
			{
				game.DmSoft.Capture(0, 0, 1000, 600, "D:\\ddtheian.bmp");
			}
		}

		[RelayCommand]
		void StartOrStopGame(object o)
		{
			if (o is not GameModel)
				return;
			GameModel model = (GameModel)o;
			if (model.Status == Enums.Status.Running)
			{
				model.Stop();
				model.Status = Enums.Status.Default;
			}
			else
			{
				model.Start();
				model.Status = Enums.Status.Running;
			}
		}

		void StartTimer()
		{
			stopWatch.Reset();
			timer.Start();
			stopWatch.Start();
		}

		void StopTimer()
		{
			timer.Stop();
			stopWatch.Stop();
		}

		void Log(int id,string message)
		{
			Application.Current.Dispatcher.Invoke(() =>
			{
				if (Logs.Count > 50)
				{
					Logs.RemoveAt(0);
				}
				var logText = $"ID:{id},{message}\r\n";
				Logs.Add(logText);
			});
		}
	}
}
