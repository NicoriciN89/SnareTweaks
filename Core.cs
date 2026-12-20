using MelonLoader;
using System;
using System.Runtime.CompilerServices;

[assembly: MelonInfo(typeof(SnareTweaks.Core), "Snare Tweaks", SnareTweaks.Core.Version, "NnicolaeN")]
[assembly: MelonGame("Hinterland", "TheLongDark")]
[assembly: MelonColor(255, 100, 220, 100)]
[assembly: MelonOptionalDependencies("ModSettings")]

namespace SnareTweaks
{
    public sealed class Core : MelonMod
    {
        public const string Version = "1.1.0";
        internal static MelonLogger.Instance Log;

        public override void OnInitializeMelon()
        {
            Log = LoggerInstance;
            // ModSettings is optional: without it this call fails as its types cannot be loaded.
            try
            {
                RegisterMenu();
            }
            catch (Exception ex) when (ex is System.IO.FileNotFoundException or TypeLoadException)
            {
                Log.Warning("ModSettings is not installed, so there is no settings menu. Settings are read from Mods/SnareTweaks.json.");
                Config.LoadFile();
            }
            Log.Msg($"Snare Tweaks v{Version} loaded. {Config.Current.Describe()}");
        }

        public override void OnUpdate() => Crows.Update();

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RegisterMenu() => ModMenu.Register();
    }
}
