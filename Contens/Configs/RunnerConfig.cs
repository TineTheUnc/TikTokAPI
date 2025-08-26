using Terraria.ModLoader.Config;

namespace TikTokAPI.Contens.Configs
{
	public class RunnerConfig: ModConfig
	{
		public override ConfigScope Mode => ConfigScope.ClientSide;
		public bool EnableCodeRunner { get; set; } = false;

		public string UserId;
	}
}
