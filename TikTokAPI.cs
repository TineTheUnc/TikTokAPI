using Microsoft.CodeAnalysis.CSharp.Scripting;
using Microsoft.CodeAnalysis.Scripting;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Threading;
using System.Threading.Tasks;
using Terraria;
using Terraria.Chat;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using TikTokAPI.Contens.Configs;
using TikTokLiveSharp.Client;
using TikTokLiveSharp.Events;

namespace TikTokAPI
{
	public class TikTokAPI : Mod
	{
		public TikTokLiveClient client;
		public static readonly string MainDir = Path.Combine(Main.SavePath, nameof(TikTokAPI));
		public static readonly string Asset = Path.Combine(MainDir, "Asset");
		public static readonly string AssetCode = Path.Combine(Asset, "Code");
		public static readonly string AssetLib = Path.Combine(Asset, "Lib");
		public bool Starus = false;
		public static List<string> EventBlock = [];

		public override void Load()
		{
			Directory.CreateDirectory(AssetCode);
			Directory.CreateDirectory(AssetLib);
		}

		public async Task StartClient(string username, CancellationToken? cancellationToken = null, Action<Exception> onConnectException = null, bool retryConnection = false)
		{
			client = new (hostId: username);
			var Config = ModContent.GetInstance<RunnerConfig>();
			if (Config.EnableCodeRunner) {
				ResiterDefaultHandler();
			}
			Console.WriteLine("Test");
			Starus = true;
			await client.RunAsync(cancellationToken, onConnectException, retryConnection);
		}

		private void ResiterDefaultHandler() {
			EventInfo[] ev = client.GetType().GetEvents(BindingFlags.Public | BindingFlags.Instance);
			foreach (EventInfo e in ev)
			{
				if (e.Name == "OnException") continue;
				var eventType = e.EventHandlerType!;
				var invoke = eventType.GetMethod("Invoke")!;
				var parameters = invoke.GetParameters();
				Type senderType = parameters[0].ParameterType; 
				Type argType = parameters[1].ParameterType;

				var dm = new DynamicMethod(
					$"Dynamic_{e.Name}",
					invoke.ReturnType,
					[senderType, argType],
					typeof(TikTokAPI).Module,
					true
				);

				ILGenerator il = dm.GetILGenerator();

				il.Emit(OpCodes.Ldarg_0); 
				il.Emit(OpCodes.Ldarg_1); 
				il.Emit(OpCodes.Ldstr, e.Name); 

				var method = typeof(TikTokAPI).GetMethod(
					nameof(DefaultEventHandler),
					BindingFlags.NonPublic | BindingFlags.Static
				)!;
				var genericMethod = method.MakeGenericMethod(argType);
				il.Emit(OpCodes.Call, genericMethod);
				il.Emit(OpCodes.Ret);

				var handler = dm.CreateDelegate(eventType);
				Console.WriteLine(e.Name);
				e.AddEventHandler(client, handler);
			}
		}

		private static async void DefaultEventHandler<T>(object sender, T args, string EventName)
		{
			if (TikTokAPI.EventBlock.Contains(EventName))  return;
			var codePath = Path.Combine(AssetCode, $"{EventName}.csx");
			if (File.Exists(codePath))
			{
				var configPath = Path.Combine(AssetCode, $"{EventName}.json");
				if (File.Exists(configPath))
				{
					var configText = File.ReadAllText(configPath);
					var configdata = JsonConvert.DeserializeObject<ConfigData>(configText);
					var options = ScriptOptions.Default;
					options = options.AddReferences(
						typeof(Terraria.Main).Assembly
					);
					foreach (var reference in configdata.References)
					{
						var referencePath = Path.Combine(AssetLib, reference);
						if (File.Exists(referencePath))
						{
							options.AddReferences(referencePath);
						}
						else
						{
							ChatHelper.SendChatMessageToClient(NetworkText.FromLiteral($"Reference file {reference} not found in {AssetLib} ."), Colors.RarityRed, Main.LocalPlayer.whoAmI);
							_ = TikTokAPI.EventBlock.Append(EventName);
						}
					}
					options.AddImports(configdata.Imports);
					var code = File.ReadAllText(codePath);
					try
					{
						await CSharpScript.RunAsync(code, options, globals: new { sender, args, EventName });
					}
					catch (CompilationErrorException compEx)
					{
						ChatHelper.SendChatMessageToClient(NetworkText.FromLiteral($"Error executing script for event {EventName}:"), Colors.RarityRed, Main.LocalPlayer.whoAmI);
						ChatHelper.SendChatMessageToClient(NetworkText.FromLiteral($"Compilation errors:"), Colors.RarityRed, Main.LocalPlayer.whoAmI);
						foreach (var diag in compEx.Diagnostics)
							ChatHelper.SendChatMessageToClient(NetworkText.FromLiteral(diag.ToString()), Colors.RarityRed, Main.LocalPlayer.whoAmI);
						_ = TikTokAPI.EventBlock.Append(EventName);
					}
					catch (Exception ex)
					{
						ChatHelper.SendChatMessageToClient(NetworkText.FromLiteral($"Error executing script for event {EventName}: {ex.Message} ."), Colors.RarityRed, Main.LocalPlayer.whoAmI);
						_ = TikTokAPI.EventBlock.Append(EventName);
					}
				}
			}
		}

		public string ResiterEventHandler(string eventName, TikTokEventHandler handler) {
			EventInfo ev = client.GetType().GetEvent(eventName, BindingFlags.Public | BindingFlags.Instance);
			if (ev != null)
			{
				try
				{
					ev.AddEventHandler(client, handler);
					return $"Registered {eventName} in TikTokLiveClient";
				}
				catch (Exception error)
				{
					return error.Message;
				}

			}
			else
			{
				return $"Event {eventName} not found in TikTokLiveClient";
			}
			
		}
		public string ResiterEventHandler<T>(string eventName, TikTokEventHandler<T> handler)
		{
			return ResiterEventHandler(eventName, handler);
		}

		public async Task StopClient()
		{
			if (client != null)
			{
				await client.Stop();
				Starus = false;
			}

		}
	}

	public class ConfigData
	{
		public List<string> References { get; set; }
		public List<string> Imports { get; set; }
	}
}
