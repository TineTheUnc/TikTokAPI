using Microsoft.Xna.Framework.Input;
using System;
using System.Threading.Tasks;
using Terraria;
using Terraria.Chat;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using TikTokAPI.Contens.Configs;

namespace TikTokAPI.Contens.Players
{
	public class MainPlayer: ModPlayer
	{
		private readonly RunnerConfig Config = ModContent.GetInstance<RunnerConfig>();
		private readonly TikTokAPI API = ModContent.GetInstance<TikTokAPI>();
		public static ModKeybind Toggle { get; private set; }

		public override void Load()
		{
			if (!Main.dedServ)
			{
				Toggle = KeybindLoader.RegisterKeybind(Mod, "Toggle Systems", Keys.L);
			}
			base.Load();
		}

		public override void PostSavePlayer()
		{
			if (API.Starus)
			{
				Task.Run(API.StopClient);
			}
		}

		public override void ProcessTriggers(TriggersSet triggersSet)
		{
			try
			{
				if (Toggle.JustReleased)
				{
					if (Config.EnableCodeRunner)
					{
						if (!string.IsNullOrEmpty(Config.UserId)) {
							if (API.Starus)
							{
								Task.Run(API.StopClient);
								ChatHelper.SendChatMessageToClient(NetworkText.FromLiteral("Code runner: Off."), Colors.RarityNormal, Main.LocalPlayer.whoAmI);
							}
							else
							{
								Task.Run(() => API.StartClient(Config.UserId));
								ChatHelper.SendChatMessageToClient(NetworkText.FromLiteral("Code runner: On."), Colors.RarityNormal, Main.LocalPlayer.whoAmI);
							}
						}
						else {
							ChatHelper.SendChatMessageToClient(NetworkText.FromLiteral("Need UserId in config."), Colors.RarityRed, Main.LocalPlayer.whoAmI);
						}
					}
					else {
						ChatHelper.SendChatMessageToClient(NetworkText.FromLiteral("Code runner is disable"), Colors.RarityRed, Main.LocalPlayer.whoAmI);
					}
				} 
			}
			catch (Exception er)
			{
				ChatHelper.SendChatMessageToClient(NetworkText.FromLiteral(er.Message), Colors.RarityNormal, Main.LocalPlayer.whoAmI);
			}
		}

	}
}
