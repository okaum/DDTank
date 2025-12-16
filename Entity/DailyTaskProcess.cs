using DDTank.Drivers;
using DDTank.Enums;
using DDTank.Models;
using MiniExcelLibs;
using Quartz;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace DDTank.Entity
{
	public class DailyTaskProcess
	{
		public List<Stage> StageList { get; set; } = new()
		{
			Stage.魔蚁之巢,
			Stage.魔蚁之巢,
			Stage.魔蚁之巢,
			Stage.魔蚁之巢,
			Stage.魔蚁之巢,
			Stage.啵咕王城,
			Stage.啵咕王城,
			Stage.啵咕王城,
			Stage.啵咕王城,
			Stage.啵咕王城,
			Stage.邪神部落,
			Stage.邪神部落,
			Stage.邪神部落,
			Stage.邪神部落,
			Stage.邪神部落
		};

		public List<Difficulty> DifficultyList { get; set; } = new()
		{
			Difficulty.普通,
			Difficulty.普通,
			Difficulty.普通,
			Difficulty.普通,
			Difficulty.普通,
			Difficulty.英雄,
			Difficulty.英雄,
			Difficulty.英雄,
			Difficulty.英雄,
			Difficulty.英雄,
			Difficulty.普通,
			Difficulty.普通,
			Difficulty.普通,
			Difficulty.普通,
			Difficulty.普通,
		};

        private string userListPath = "Info\\Users.xlsx";
		public List<User> Users { get; set; }
		public User MainUser { get; set; }

		public int CurrentStageIndex { get; set; }
        public CancellationTokenSource _cts { get; set; }

		Damo DmSoft { get; set; }
		public DailyTaskProcess() 
		{
			DmSoft = new();
		}

		public async Task Execute()
		{
			try
			{
				await GetUsers();
			}
			catch { return; }

			int maxCount = 3;



			// 获取小号列表（排除大号）
			var subUsers = Users
				.Where(u => u != MainUser)
				.ToList();

			// 按每批最多3个小号分组
			var batchSize = 3;
			var subUserBatches = subUsers
				.Select((user, index) => new { user, index })
				.GroupBy(x => x.index / batchSize)
				.Select(g => g.Select(x => x.user).ToList())
				.ToList();
			_cts = new();
			if (subUserBatches.Count == 0)
			{
				_cts = new();
				var list = new List<User>() { MainUser };
				// 每个批次：大号 + 当前批次的小号
				await MainTask(list, _cts.Token);
				// 批次间等待（避免频繁操作）
				await Task.Delay(5000).ConfigureAwait(false);
			}
			else
			{
				// 分批处理
				foreach (var batch in subUserBatches)
				{
					_cts = new();
					var list = new List<User>() { MainUser };
					list.AddRange(batch);
					// 每个批次：大号 + 当前批次的小号
					await MainTask(list, _cts.Token);
					// 批次间等待（避免频繁操作）
					await Task.Delay(5000).ConfigureAwait(false);
				}
			}
		}

		public async Task GetUsers()
		{
			Users = new();
			//读取账号
			if (File.Exists(userListPath))
			{
				var results = MiniExcel.QueryAsync<User>("Info\\Users.xlsx");
				await foreach (var row in results)
				{
					// 处理每一行
					Users.Add(row);
				}
			}
			else
			{
				throw new Exception();
			}

			MainUser = Users.FirstOrDefault(x=>!x.IsSmall);
		}


		public async Task MainTask(List<User> Users, CancellationToken token)
		{
			Dictionary<User, SeleniumIEDriver> driverDic = new();
			foreach (var item in Users)
			{
				string targetUrl = "http://202.189.14.26:25526";
				SeleniumIEDriver seleniumIEDriver = new();
				seleniumIEDriver.Initialize(targetUrl);
				seleniumIEDriver.Login(item.UserName, item.Password);
				driverDic.Add(item, seleniumIEDriver);
				await Task.Delay(5000).ConfigureAwait(false);
				CreateGameModel(item, seleniumIEDriver);
			}
			CurrentHwnds = new();
			//上号
			await Task.Run(async () =>
			{
				MainUser.Game.SmallCount = Users.Count - 1;

				//每次刷完一组就下一关
				//翻牌完进行触发
				CurrentStageIndex = -1;
				MainUser.Game.RoundEndAction += () =>
				{
					CurrentStageIndex++;
					//当前索引小于关卡数量，说明还在刷
					if (CurrentStageIndex < StageList.Count)
					{
						MainUser.Game.Stage = StageList[CurrentStageIndex];
						MainUser.Game.Difficulty = DifficultyList[CurrentStageIndex];
					}
				};
				List<Task> tasks = new List<Task>();
				foreach (var user in Users)
				{
					if (user.IsSmall)
					{
						user.Game.GoInRoomAction += () =>
						{
							MainUser.Game.CurrentSmallCount++;
						};
						user.Game.GetRoomNum += () =>
						{
							return MainUser.Game.RoomNum;
						};
					}
					if (user == MainUser)
					{
						MainUser.Game.RoundEndAction?.Invoke();
					}
					//开始刷副本
					var task =Task.Run(() => user.Game.MainLoopAsync(_cts.Token));
					tasks.Add(task);
				}

				while (!_cts.IsCancellationRequested)
				{
					try
					{
						//说明刷完了
						if (CurrentStageIndex == StageList.Count)
						{
							//Cancel之后所有流程结束
							_cts.Cancel();
						}
					}
					catch (OperationCanceledException) { break; }
					catch (Exception ex)
					{
					}

					await Task.Delay(10).ConfigureAwait(false);
				}
				//循环结束之后

				//领取每日任务的奖励
				//还没写

				//关闭所有Driver
				foreach (var kv in driverDic)
				{
					var keyUser = kv.Key;
					var valueDriver = kv.Value;

					keyUser.Game?.Dispose();
					valueDriver?.Close();
				}

			},token);
		}

		List<string> CurrentHwnds = new();
		public GameModel CreateGameModel(User user,SeleniumIEDriver driver)
		{
			var hwnds = DmSoft.EnumWindow(0, "", "MacromediaFlashPlayerActiveX", 2);
			var hwndList = hwnds.Split(",").ToList();
			foreach (var hwnd in hwnds.Split(","))
			{
				if (CurrentHwnds.Contains(hwnd))
				{
					hwndList.Remove(hwnd);
				}
			}

			var newHwnd = hwndList.First();
			CurrentHwnds.Add(newHwnd);

			GameModel gameModel = new GameModel()
			{
				HWND = Convert.ToInt32(newHwnd),
				DailyTaskMode = true,
				ID = -1,
				Status = Status.Default,
				Prop = "b234",
				StartBoss = true,
				Stage = Stage.魔蚁之巢,
				Difficulty = Difficulty.简单,
				PassCount = 0,
			};

			user.Game = gameModel;
			gameModel.IsSmall = user.IsSmall;
			user.Game.DailyTaskMode = true;
			gameModel.Init();

			return gameModel;
		}
	}
}
