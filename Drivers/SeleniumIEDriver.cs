using DDTank.Models;
using OpenQA.Selenium;
using OpenQA.Selenium.IE;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace DDTank.Drivers
{
	/// <summary>
	/// 需要添加Selenium包得引用，用来控制自动登录和掉线处理
	/// </summary>
	public class SeleniumIEDriver
	{
		private IWebDriver driver;
		private string targetUrl = "file:///C:/Users/%E8%90%BD%E9%9B%AA%E6%9C%89%E5%A3%B0/Desktop/DDT.html";
		public List<int> list;
		public void Initialize(string targetUrl)
		{
			InternetExplorerOptions options = new();
			options.IgnoreZoomLevel = true;
			options.IntroduceInstabilityByIgnoringProtectedModeSettings = true;
			options.InitialBrowserUrl = targetUrl;

			string driverPath = @"Driver\IEDriverServer.exe";

			//var service = InternetExplorerDriverService.CreateDefaultService(driverPath);
			//service.HideCommandPromptWindow = true;

			driver = new InternetExplorerDriver(driverPath, options);
			driver.Manage().Window.Maximize();

			Thread.Sleep(1500);

		}


		public void Login(string username, string password) 
		{
			try
			{
				var js = (IJavaScriptExecutor)driver;

				js.ExecuteScript(
					"document.getElementById('username').value = arguments[0];",
					username
				);

				js.ExecuteScript(
					"document.getElementById('password').value = arguments[0];",
					password
				);
				js.ExecuteScript(
					"document.getElementsByName('Ib_Reg')[0].click();"
				);
			}
			catch { }
		}

		public void Close()
		{
			driver?.Close();
			driver?.Dispose();
		}


	}
}
