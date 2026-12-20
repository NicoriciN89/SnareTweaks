using ModSettings;
using System.Reflection;

namespace SnareTweaks
{
    // Everything that needs ModSettings is in this file. Core only touches it when ModSettings is installed.
    internal static class ModMenu
    {
        internal static SnareSettings Instance;

        internal static void Register()
        {
            Instance = new SnareSettings();
            Instance.AddToModSettings("Snare Tweaks", MenuType.Both);
            Instance.Publish();
        }
    }

    // Same fields as Config, see Publish().
    internal class SnareSettings : JsonModSettings
    {
        [Section("SNT.SEC_CATCH", Localize = true)]

        [Name("SNT.HOURS", Localize = true)]
        [Description("SNT.DESC_HOURS", Localize = true)]
        [Slider(1, 48, NumberFormat = "{0} h")]
        public int hoursBetweenChecks = Config.Defaults.hoursBetweenChecks;

        [Name("SNT.CATCH", Localize = true)]
        [Description("SNT.DESC_CATCH", Localize = true)]
        [Slider(0, 100, NumberFormat = "{0}%")]
        public int catchChance = Config.Defaults.catchChance;

        [Name("SNT.BREAK", Localize = true)]
        [Description("SNT.DESC_BREAK", Localize = true)]
        [Slider(0, 100, NumberFormat = "{0}%")]
        public int breakChance = Config.Defaults.breakChance;

        [Name("SNT.WILD", Localize = true)]
        [Description("SNT.DESC_WILD", Localize = true)]
        [Slider(0, 100, NumberFormat = "{0}%")]
        public int wildChance = Config.Defaults.wildChance;

        [Name("SNT.PTARMIGAN", Localize = true)]
        [Description("SNT.DESC_PTARMIGAN", Localize = true)]
        [Slider(0, 100, NumberFormat = "{0}%")]
        public int ptarmiganShare = Config.Defaults.ptarmiganShare;

        [Name("SNT.BAIT", Localize = true)]
        [Description("SNT.DESC_BAIT", Localize = true)]
        [Slider(0, 100, NumberFormat = "{0}%")]
        public int baitBonus = Config.Defaults.baitBonus;

        [Section("SNT.SEC_LINE", Localize = true)]

        [Name("SNT.SPACING", Localize = true)]
        [Description("SNT.DESC_SPACING", Localize = true)]
        [Slider(0, 60, NumberFormat = "{0} m")]
        public int spacing = Config.Defaults.spacing;

        [Name("SNT.WEAR", Localize = true)]
        [Description("SNT.DESC_WEAR", Localize = true)]
        [Slider(0, 100, NumberFormat = "{0}%")]
        public int wearPerCatch = Config.Defaults.wearPerCatch;

        [Name("SNT.RECOVERY", Localize = true)]
        [Description("SNT.DESC_RECOVERY", Localize = true)]
        [Slider(1, 30)]
        public int recoveryDays = Config.Defaults.recoveryDays;

        [Name("SNT.THEFT", Localize = true)]
        [Description("SNT.DESC_THEFT", Localize = true)]
        [Slider(0, 100, NumberFormat = "{0}%")]
        public int theftChance = Config.Defaults.theftChance;

        [Name("SNT.CROWS", Localize = true)]
        [Description("SNT.DESC_CROWS", Localize = true)]
        public bool crows = Config.Defaults.crows;

        [Section("SNT.SEC_SKILL", Localize = true)]

        [Name("SNT.MASTER", Localize = true)]
        [Description("SNT.DESC_MASTER", Localize = true)]
        [Slider(0, 100, NumberFormat = "{0}%")]
        public int masterBonus = Config.Defaults.masterBonus;

        [Name("SNT.MASTER_CATCHES", Localize = true)]
        [Description("SNT.DESC_MASTER_CATCHES", Localize = true)]
        [Slider(5, 200)]
        public int masterCatches = Config.Defaults.masterCatches;

        [Section("SNT.SEC_INFO", Localize = true)]

        [Name("SNT.INFO", Localize = true)]
        [Description("SNT.DESC_INFO", Localize = true)]
        public bool showInfo = Config.Defaults.showInfo;

        protected override void OnConfirm()
        {
            base.OnConfirm();
            Publish();
            Core.Log.Msg($"Settings saved. {Config.Current.Describe()}");
        }

        /// <summary>Puts the confirmed values into effect.</summary>
        internal void Publish()
        {
            var config = new Config();
            foreach (FieldInfo field in typeof(Config).GetFields(BindingFlags.Public | BindingFlags.Instance))
                field.SetValue(config, GetType().GetField(field.Name).GetValue(this));
            Config.Current = config;
        }
    }
}
