using CommunityToolkit.Mvvm.ComponentModel;
using DDTank.DmSoft;
using DDTank.Enums;
using DDTank.Models.Stages;
using DDTank.Utils;
using HandyControl.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Xml.Linq;
using static System.Net.Mime.MediaTypeNames;

namespace DDTank.Models
{
	public partial class GameModel : ObservableObject, IDisposable
	{
		public int HWND;
		public int Foobar;
		public Action<int, string> LogAction;

		#region 副本掉落相关
		public Action StatisticsAction;
		public delegate List<string> StatisticsListTemplateDelegate();
		public delegate void AddStatisticsTemplateDelegate(string template);
		StatisticsListTemplateDelegate GetListTemplateDelegate;
		AddStatisticsTemplateDelegate AddTemplateDelegate;
		#endregion


		#region 每日任务相关

		public bool DailyTaskMode { get; set; } = false;

        /// <summary>
        /// 小号数量
        /// </summary>
        public int SmallCount { get; set; }
		/// <summary>
		/// 进入房间的小号数量
		/// </summary>
		public int CurrentSmallCount;

		public Action GoInRoomAction { get; set; }

		public delegate string GetRoomNumDelegate();

		public GetRoomNumDelegate GetRoomNum;

		public string RoomNum { get; set; } = string.Empty;

        public Action<Stage, Difficulty> SetStageAction { get; set; }
		public Action RoundEndAction { get; set; }

        #endregion
        public Damo DmSoft { get; set; }

		private CancellationTokenSource _cts;
		private Task _mainLoopTask;
		private bool _disposed;

		// 主流程延迟
		private TimeSpan _mainLoopDelay = TimeSpan.FromMilliseconds(150);

		// FoorBar更新间隔
		private readonly TimeSpan _foobarInterval = TimeSpan.FromSeconds(200);
		// 失焦检测间隔
		private readonly TimeSpan _lostFocusInterval = TimeSpan.FromMilliseconds(200);

		private DateTime _lastFoobar = DateTime.MinValue;
		private DateTime _lastLostFocus = DateTime.MinValue;
		private DateTime _lastHandlerLostFocus = DateTime.MinValue;

		//随机数
		private readonly Random _rnd = new Random();

		[ObservableProperty] Status status;
		[ObservableProperty] int iD;
		[ObservableProperty] Stage stage;
		[ObservableProperty] Difficulty difficulty;
		[ObservableProperty] bool startBoss;
		[ObservableProperty] bool isSmall;
		[ObservableProperty] string prop;
		[ObservableProperty] int passCount;
		[ObservableProperty] BaseStageModel stageModel;

		private GameStatus _currentStatus = GameStatus.Unknown;
        public GameModel()
        {
            
        }
        public GameModel(int id)
		{
			ID = id;
			Status = Status.Default;
			Prop = "b234";
			StartBoss = true;
			Stage = Stage.魔蚁之巢;
			Difficulty = Difficulty.简单;
			PassCount = 0;
		}

		/// <summary>
		/// 大漠插件初始化
		/// </summary>
		public void Init()
		{
			DmSoft = new Damo();
			DmSoft.SetDict(0, "C:\\test_game\\魔法森林1.txt");
			DmSoft.SetDict(1, "C:\\test_game\\魔法森林2.txt");
			DmSoft.SetDict(2, "C:\\test_game\\房间.txt");
			DmSoft.BindWindowEx(HWND, "gdi", "windows", "windows", "", 2);
			DmSoft.SetShowErrorMsg(0);
			CreateFooBar();
		}
		/// <summary>
		/// 开始
		/// </summary>
		public void Start()
		{
			StartAsync();
		}
		/// <summary>
		/// 停止
		/// </summary>
		public void Stop()
		{
			StopAsync();
		}
		public void StartAsync()
		{
			if (_cts != null && !_cts.IsCancellationRequested) return;

			_cts = new CancellationTokenSource();
			_mainLoopTask = Task.Run(() => MainLoopAsync(_cts.Token));
			Log($"主流程开始");
		}
		public async Task StopAsync()
		{
			try
			{
				if (_cts == null) return;
				_cts.Cancel();

				if (_mainLoopTask != null)
				{
					var t = await Task.WhenAny(_mainLoopTask, Task.Delay(5000));
					if (t != _mainLoopTask)
						Log("主线程停止超时...");
				}
			}
			catch (Exception ex)
			{
				Log($"停止异常: {ex.Message}");
			}
		}

		/// <summary>
		/// 主流程循环
		/// </summary>
		/// <param name="token"></param>
		/// <returns></returns>
		public async Task MainLoopAsync(CancellationToken token)
		{
			try
			{
				_currentStatus = GameStatus.Unknown;
				while (!token.IsCancellationRequested)
				{
					try
					{
						// 更新Foobar
						if (DateTime.UtcNow - _lastFoobar >= _foobarInterval)
						{
							SafeAction(() => DmSoft?.FoobarUpdate(Foobar), "FoobarUpdate");
							_lastFoobar = DateTime.UtcNow;
						}

						// 失焦
						if (DateTime.UtcNow - _lastLostFocus >= _lostFocusInterval)
						{
							try
							{
								var needHandler = false;
								if (DateTime.UtcNow - _lastHandlerLostFocus > TimeSpan.FromMilliseconds(30))
									needHandler = true;
								DetectAndHandleLostFocus(needHandler); 
							}
							catch (Exception ex) { Log($"{ex.Message}"); }
							_lastLostFocus = DateTime.UtcNow;
						}

						// 获取当前状态
						var detected = DetectState();

						if (detected != _currentStatus)
						{
							LogAction?.Invoke(ID, $"状态: {GetStatus(_currentStatus)} -> {GetStatus(detected)}");
							_currentStatus = detected;
						}

						// 根据状态去进行处理
						await ExecuteByStateAsync(detected, token).ConfigureAwait(false);
					}
					catch (OperationCanceledException) { break; }
					catch (Exception ex)
					{
						Log($"主流程异常: {ex.Message}");
					}

					await Task.Delay(_mainLoopDelay, token).ConfigureAwait(false);
				}
			}
			catch (OperationCanceledException) { }
			catch (Exception ex)
			{
				Log($"主流程异常: {ex.Message}");
			}
			finally
			{
				Log("主流程退出");
			}
		}

		/// <summary>
		/// 检测状态，此处好像有BUG,但是能跑
		/// </summary>
		private GameStatus DetectState()
		{
			int x = -1, y = -1;

			try
			{
				if (_currentStatus == GameStatus.SelectFubenPre || _currentStatus == GameStatus.SelectFubenPost)
					return _currentStatus;
				// 1. 主城远征码头
				if (DmSoft.FindPic(750, 450, 995, 600, "C:\\test_game\\弹弹堂2远征码头1.bmp", "000000", 0.8, 0, out x, out y) >= 0)
					return GameStatus.MainSence;

				// 2. 翻牌界面或胜利
				if(_currentStatus != GameStatus.GameEnd)
				
					if (DmSoft.FindPic(0, 0, 1000, 240, "C:\\test_game\\翻牌界面3.bmp|C:\\test_game\\翻牌界面4.bmp|C:\\test_game\\胜利.bmp", "000000", 0.8, 0, out x, out y) >= 0)
						return GameStatus.FanPaiStart;

				// 3. PASS（射击）
				if (DmSoft.FindPic(475, 156, 490, 177, "C:\\test_game\\PASS.bmp", "202020", 0.9, 0, out x, out y) >= 0)
					return GameStatus.Shoot;

				// 4. 准备 / 房间
				// 小号能检测到准备
				if(_currentStatus != GameStatus.InGame)
				if (DmSoft.FindPic(780, 20, 840, 50, "C:\\test_game\\弹弹堂2房间.bmp", "202020", 0.9, 0, out x, out y) >= 0)
				{
					return GameStatus.GameRoom;
				}

				// 5. 大厅
				if (DmSoft.FindPic(290, 20, 470, 60, "C:\\test_game\\弹弹堂2远征码头.bmp", "000000", 0.9, 0, out x, out y) >= 0)
					return GameStatus.Hall;
				if (_currentStatus == GameStatus.GameEnd || _currentStatus == GameStatus.SelectFubenPost)
					return _currentStatus;

				return GameStatus.Unknown;
			}
			catch (Exception ex)
			{
				Log($"{ex.Message}");
				return _currentStatus;
			}
		}

		private async Task ExecuteByStateAsync(GameStatus status, CancellationToken token)
		{
			token.ThrowIfCancellationRequested();

			switch (status)
			{
				case GameStatus.Unknown:
					await HandlerUnknown(token).ConfigureAwait(false);
					break;
				case GameStatus.MainSence:
					await GotoYuanZhengAsync(token).ConfigureAwait(false);
					break;
				case GameStatus.Hall:
					await CreateGameRoomAsync(token).ConfigureAwait(false);
					break;
				case GameStatus.GameRoom:
					await ReadyAsync(token).ConfigureAwait(false);
					break;
				case GameStatus.SelectFubenPre:
					await SelectFubenAsync(token).ConfigureAwait(false);
					break;
				case GameStatus.SelectFubenPost:
					await GoInGameAsync(token).ConfigureAwait (false);
					break;
				case GameStatus.Shoot:
					await ShootAsync(token).ConfigureAwait(false);
					break;
				case GameStatus.FanPaiStart:
					await DoFanPaiAsync(token).ConfigureAwait(false);
					break;
				case GameStatus.InGame:
				case GameStatus.GameEnd:
				default:
					await Task.Delay(50, token).ConfigureAwait(false);
					break;
			}
		}
		bool kongwei=false;

		private async Task ReadyAsync(CancellationToken token)
		{
			int x = -1, y = -1;

			if (!IsSmall && DailyTaskMode)
			{
				DmSoft.UseDict(2);
				var roomNum = DmSoft.Ocr(835, 10, 920, 50, "000000", 0.9);
				if(!kongwei)
				{
					kongwei = true;
					await ClickAsync(120, 320, token).ConfigureAwait(false);
					await ClickAsync(320, 320, token).ConfigureAwait(false);
				}
				RoomNum = roomNum;
				if (string.IsNullOrEmpty(roomNum))
				{
					return;
				}
			}

			if (IsSmall)
			{
				//小号直接准备
				if (DmSoft.FindPic(890, 500, 990, 550, "C:\\test_game\\准备.bmp|C:\\test_game\\弹弹堂2准备.bmp|C:\\test_game\\弹弹堂2准备1.bmp|C:\\test_game\\弹弹堂2准备2.bmp|C:\\test_game\\弹弹堂2准备3.bmp", "202020", 0.9, 0, out x, out y) >= 0)
				{
					await ClickAsync(x, y, token).ConfigureAwait(false);
				}
			}

			_currentStatus = GameStatus.SelectFubenPre;
		}
		private async Task HandlerUnknown(CancellationToken token)
		{
			int x = -1, y = -1;
			SafeAction(() => DmSoft.FindPic(500, 0, 1000, 300,
				"C:\\test_game\\X.bmp|C:\\test_game\\X1.bmp|C:\\test_game\\X2.bmp|" +
				"C:\\test_game\\X3.bmp|C:\\test_game\\X4.bmp|C:\\test_game\\X5.bmp|" +
				"C:\\test_game\\X6.bmp|C:\\test_game\\X7.bmp|C:\\test_game\\XX.bmp|C:\\test_game\\XXX.bmp", "000000", 0.8, 0, out x, out y), "GotoYuanZheng FindPic");
			if (x >= 0 && y >= 0)
			{
				LogAction?.Invoke(ID, "状态未知,可能是有打开了别的功能,先关闭");
				await ClickAsync(x, y, token).ConfigureAwait(false);
			}
		}

		private async Task GotoYuanZhengAsync(CancellationToken token)
		{
			LogAction?.Invoke(ID, "查找远征码头");
			int x = -1, y = -1;
			SafeAction(() => DmSoft.FindPic(750, 450, 995, 600, "C:\\test_game\\弹弹堂2远征码头1.bmp", "000000", 0.8, 0, out x, out y), "GotoYuanZheng FindPic");
			if (x >= 0 && y >= 0)
			{
				LogAction?.Invoke(ID, "进入远征码头");
				await ClickAsync(x, y, token).ConfigureAwait(false);
				_currentStatus = GameStatus.Hall;
			}
			await Task.Delay(200, token).ConfigureAwait(false);
		}

		private async Task CreateGameRoomAsync(CancellationToken token)
		{
			//然后等待小号加入房间，之后再开始
			if (IsSmall && DailyTaskMode)
			{
				//等待大号创建房间
				var roomNum = GetRoomNum();
				if (!string.IsNullOrEmpty(roomNum))
				{
					await GoInRoomByRoomNum(roomNum,token);
					return;
				}
				else
				{
					return;
				}
			}
			Log("创建房间");
			await ClickAsync(700, 500, token).ConfigureAwait(false);
			_currentStatus = GameStatus.GameRoom;
		}

		private async Task GoInRoomByRoomNum(string roomNum,CancellationToken token)
		{
			int x = -1, y = -1;
			if (DmSoft.FindPic(615, 450, 660, 510, "C:\\test_game\\弹弹堂2输入房间号.bmp", "202020", 0.7, 0, out x, out y) >= 0)
			{
				await ClickAsync(x, y, token).ConfigureAwait(false);
				//输入房间号
				foreach (var item in roomNum)
				{
					DmSoft.KeyPress(ASCIIKey.CharDic[item]);
					await Task.Delay(20).ConfigureAwait(false);
				}
				//输完进入房间
				DmSoft.KeyPress(ASCIIKey.SpecialDic["Enter"]);
				await Task.Delay(20).ConfigureAwait(false);
				GoInRoomAction?.Invoke();
				Log("进入副本!");
				_currentStatus = GameStatus.GameRoom;
			}
		}

		private async Task SelectFubenAsync(CancellationToken token)
		{
			if (!IsSmall && _currentStatus != GameStatus.SelectFubenPost) 
			{
				await Task.Delay(500, token).ConfigureAwait(false);
				// 直接点中间选副本
				// TODO:此处应有检测
				await ClickAsync(600, 100, token).ConfigureAwait(false);

				//获取StageModel
				GetStage();
				//获取副本所在的位置
				var pos = GetStagePos(stage);

				SafeAction(() =>
				{
					//右侧的滚轮往下滑
					DmSoft.MoveTo(770, 355);
					DmSoft.LeftDown();
					DmSoft.EnableRealMouse(1, 20, 20);
					DmSoft.MoveTo(770, 355 + 11 * (pos.Item3 - 1));
					DmSoft.LeftUp();
				}, "副本选择界面，选择对应副本");

				await ClickAsync(pos.Item1, pos.Item2, token).ConfigureAwait(false);

				await Task.Delay(100, token).ConfigureAwait(false);
				SafeAction(() => SelectDifficulty(), "选择难度");
				if (this.StartBoss)
				{
					SafeAction(() => CheckBoss(), "勾选BOSS");
				}
				await Task.Delay(100, token).ConfigureAwait(false);

				await ClickAsync(495, 562, token).ConfigureAwait(false);

				if (this.StartBoss)
				{
					Click(450, 340);
				}
				Log("选择副本完成!");
			}

			_currentStatus = GameStatus.SelectFubenPost;
		}

		private async Task GoInGameAsync(CancellationToken token)
		{
			if (DailyTaskMode && SmallCount != CurrentSmallCount)
				return;

			int x = -1, y = -1;
			if (DmSoft.FindPic(880, 440, 1000, 550, "C:\\test_game\\弹弹堂2亮色开始1.bmp|C:\\test_game\\弹弹堂2亮色开始2.bmp", "202020", 0.7, 0, out x, out y) >= 0)
			{
				await ClickAsync(x,y,token).ConfigureAwait(false);
				if (!IsSmall)
				{
					await Task.Delay(200).ConfigureAwait(false);
					DetectAndHandleLostFocus();
					MultiPeopleTip();
					return;
				}
				Log("进入副本!");
			}
			_currentStatus = GameStatus.InGame;
		}

		private async Task ShootAsync(CancellationToken token)
		{
			if (StageModel == null) GetStage();

			if (IsSmall)
			{
				SafeAction(() => StageModel?.Pass(), "StageModel.Pass");
				Log("出手回合，跳过!");
			}
			else
			{
				SafeAction(() => StageModel?.Fire(Prop), "StageModel.Fire");
				Log("出手回合，攻击!");
			}

			// set state to in-game to avoid immediate repeat
			_currentStatus = GameStatus.InGame;
			await Task.Delay(120, token).ConfigureAwait(false);
		}

		private async Task DoFanPaiAsync(CancellationToken token)
		{
			LogAction?.Invoke(ID, "开始翻牌");
			// click all cards sequentially with delays
			await Task.Delay(1000, token).ConfigureAwait(false);
			for (int y = 160; y <= 520; y += 180)
			{
				for (int x = 100; x <= 940; x += 140)
				{
					await ClickAsync(x, y, token).ConfigureAwait(false);
					//await Task.Delay(120, token).ConfigureAwait(false);
				}
			}

			//await GetFanPaiResultAsync(token).ConfigureAwait(false);
			PassCount++;
			RoundEndAction?.Invoke();
			_currentStatus = GameStatus.GameEnd;
			LogAction?.Invoke(ID, "翻牌完成,副本结束");
		}

		private async Task GetFanPaiResultAsync(CancellationToken token)
		{
			if (!IsSmall)
			{
				await Task.Delay(2000).ConfigureAwait(false);
				for (int i = 0; i < 3; i++)
				{
					for (int j = 0; j < 7; j++)
					{
						var topLeftX = 83 + 132 * j;
						var topLeftY = 133 + 178 * i;
						var bottomRightX = topLeftX + 42;
						var bottomRightY = topLeftY + 42;

						var path = $"Temp\\{DateTime.Now.ToString()}.bmp";

						var imageList = GetListTemplateDelegate();
						if (imageList.Count == 0)
						{
							DmSoft.Capture(topLeftX, topLeftY, bottomRightX, bottomRightY, path);
							imageList.Add(path);
						}
						int outX = -1,outY = -1;
						bool isSearch = false;
						foreach(var image in imageList)
						{
							DmSoft.FindPic(topLeftX,topLeftY,bottomRightX,bottomRightY,image,"000000",0.8,0,out outX,out outY);
							if (outX >= 0 && outY >= 0)
							{
								//对应的Count + 1;
								isSearch = true;
								break; 
							}
						}
						if (!isSearch)
						{
							//循环完了都没有，放入Dic中，+1
						}


					}
				}
			}
		}


		private void DetectAndHandleLostFocus(bool needHandler=false)
		{
			int x = -1, y = -1;
			SafeAction(() => DmSoft.FindPic(467, 351, 478, 359, "C:\\test_game\\继续操作.bmp", "101010", 0.8, 0, out x, out y), "LostFocus FindPic");
			if ((x >= 0 && y >= 0) || needHandler)
			{
				// schedule the click immediately (we are on worker thread so call synchronous Click)
				SafeAction(() => { DmSoft.MoveTo(0, 0); DmSoft.LeftClick(); }, "LostFocus Click");
				_lastHandlerLostFocus = DateTime.UtcNow;
			}
		}

		public async Task ClickAsync(int x, int y, CancellationToken token)
		{
			// random delays but reuse single Random instance
			int d1, d2;
			lock (_rnd)
			{
				d1 = _rnd.Next(8, 26);
				d2 = _rnd.Next(12, 40);
			}

			await Task.Delay(d1, token).ConfigureAwait(false);
			SafeAction(() => DmSoft.MoveTo(x, y), "MoveTo");
			await Task.Delay(d2, token).ConfigureAwait(false);
			SafeAction(() => DmSoft.LeftClick(), "LeftClick");
		}

		// synchronous Click kept for compatibility (but avoid calling from UI thread)
		public void Click(int x, int y)
		{
			SafeAction(() => DmSoft.MoveTo(x, y), "MoveTo");
			Thread.Sleep(20);
			SafeAction(() => DmSoft.LeftClick(), "LeftClick");
		}

		public void GetStage()
		{
			this.StartBoss = true;
			try
			{
				switch (Stage)
				{
					case Stage.魔蚁之巢:
						this.StageModel = new MayiStageModel();
						this.StartBoss = false;
						break;
					case Stage.啵咕王城:
						this.StageModel = new BoguStageModel();
						break;
					case Stage.人鱼宝藏:
						this.StageModel = new RenyuStageModel();
						this.StartBoss = false;
						break;
					case Stage.黑暗堡垒:
						this.StageModel = new HeianStageModel();
						break;
					case Stage.小鸡快跑:
						this.StageModel = new XiaojiStageModel();
						break;
					case Stage.邪神部落:
						this.StageModel = new XieshenStageModel();
						break;
					default:
						this.StageModel = new BaseStageModel();
						break;
				}
				this.StageModel.LogAcition += (message) => { LogAction?.Invoke(this.ID, message); };
				this.StageModel.DmSoft = DmSoft;
			}
			catch (Exception ex)
			{
				Log($"GetStage error: {ex.Message}");
			}
		}

		public string GetStatus(GameStatus gameStatus) =>
			gameStatus switch
			{
				GameStatus.Unknown => "未知",
				GameStatus.MainSence => "主界面",
				GameStatus.Hall => "副本大厅",
				GameStatus.GameRoom => "房间中",
				GameStatus.SelectFubenPre => "开始选择副本",
				GameStatus.SelectFubenPost => "选择完成,进入游戏",
				GameStatus.InGame => "副本中",
				GameStatus.Shoot => "出手回合",
				GameStatus.FanPaiStart => "开始翻牌",
				GameStatus.GameEnd => "副本结束",
			};

		void SelectDifficulty()
		{
			int intX = -1, intY = -1;
			try
			{
				switch (Difficulty)
				{
					case Difficulty.简单:
						DmSoft.FindPic(210, 437, 791, 587, "C:\\test_game\\弹弹堂2简单.bmp|C:\\test_game\\弹弹堂2简单2.bmp", "000000", 0.9, 0, out intX, out intY);
						break;
					case Difficulty.普通:
						DmSoft.FindPic(210, 437, 791, 587, "C:\\test_game\\弹弹堂2普通.bmp", "000000", 0.9, 0, out intX, out intY);
						break;
					case Difficulty.困难:
						DmSoft.FindPic(210, 437, 791, 587, "C:\\test_game\\弹弹堂2困难.bmp", "000000", 0.9, 0, out intX, out intY);
						break;
					case Difficulty.英雄:
						DmSoft.FindPic(210, 437, 791, 587, "C:\\test_game\\弹弹堂2英雄.bmp", "000000", 0.9, 0, out intX, out intY);
						break;
				}
				if (intX >= 0 && intY >= 0)
					SafeAction(() => Click(intX, intY), "选择难度");
			}
			catch (Exception ex)
			{
				Log($"选择难度异常: {ex.Message}");
			}
		}

		void CheckBoss()
		{
			Thread.Sleep(200);
			SafeAction(() => Click(320, 570), "勾选BOSS");

		}

		async void MultiPeopleTip()
		{
			int intX = -1, intY = -1;
			try
			{
				SafeAction(() => DmSoft.FindPic(420, 260, 660, 360, "C:\\test_game\\弹弹堂22人以上提示.bmp", "000000", 0.8, 0, out intX, out intY), "MultiPeopleTip FindPic");
				if (intX >= 0 && intY >= 0)
				{
					SafeAction(() => Click(410, 340), "单人打副本，提示确定");
					await Task.Delay(100).ConfigureAwait(false);
					_currentStatus = GameStatus.InGame;
				}
			}
			catch (Exception ex)
			{
				Log($"MultiPeopleTip error: {ex.Message}");
			}
		}

		(int, int, int) GetStagePos(Stage stage)
		{
			var stageNum = (int)stage;
			var page = stageNum / 8 + 1;
			var row = (stageNum - 8 * (page - 1)) / 4 + 1;
			var colunm = (stageNum % 4) + 1;
			var posx = 280 + (colunm - 1) * 140;
			var posy = 360 + (row - 1) * 60;
			return (posx, posy, page);
		}

		/// <summary>
		/// 创建Foobar，左上角那个
		/// </summary>
		void CreateFooBar()
		{
			try
			{
				Foobar = DmSoft.CreateFoobarRect(HWND, 0, 60, 44, 20);
				DmSoft.FoobarFillRect(Foobar, 0, 0, 64, 20, "000000");
				DmSoft.FoobarDrawText(Foobar, 2, 2, 44, 20, $" ID: {ID}", "0a8ed8", 1);
				DmSoft.FoobarUpdate(Foobar);
			}
			catch (Exception ex)
			{
				Log($"CreateFooBar error: {ex.Message}");
			}
		}

		private void Log(string msg)
		{
			LogAction?.Invoke(ID, msg);
		}

		private void SafeAction(Action action, string tag = null)
		{
			try
			{
				action?.Invoke();
			}
			catch (Exception ex)
			{
				Log($"{tag ?? "SafeAction"} 异常: {ex.Message}");
			}
		}

		public void Dispose()
		{
			if (_disposed) return;
			try
			{
				_cts?.Cancel();
				try { _mainLoopTask?.Wait(2000); } catch { }
				SafeAction(() => DmSoft?.UnBindWindow(), "UnBindWindow");
				_cts?.Dispose();
			}
			catch { }
			finally
			{
				_disposed = true;
				GC.SuppressFinalize(this);
			}
		}
	}
}
