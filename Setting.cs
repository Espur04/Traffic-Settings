using Colossal;
using Colossal.IO.AssetDatabase;
using Game.Modding;
using Game.SceneFlow;
using Game.Settings;
using Game.UI.Widgets;
using System.Collections.Generic;
using System.Linq;
using Unity.Entities;

namespace Traffic_Settings
{
    public enum GlobalTrafficAction
    {
        None = 0,
        RemoveAllConnections = 1,
        RemoveUTurns = 2,
        RemoveUnsafe = 3,
        ResetToVanilla = 4,
        RemoveAllCrosswalkVisuals = 5,
        ApplyAllCrosswalkVisuals = 6,
        RemoveAllUnsafeCrosswalks = 7,
        ApplyAllUnsafeCrosswalks = 8,
        RemoveAllCrosswalkVisualsAndUnsafe = 9,
    }

    [FileLocation(nameof(Traffic_Settings))]
    [SettingsUIGroupOrder(kGeneralGroup, kBulkActionsGroup, kNewIntersectionsGroup, kCrosswalksGroup, kAboutGroup)]
    [SettingsUIShowGroupName(kGeneralGroup, kBulkActionsGroup, kCrosswalksGroup, kNewIntersectionsGroup, kAboutGroup)]
    public class Setting : ModSetting
    {
        private const int kNewIntersectionDefaultsVersion = 2;
        private readonly ModLocalization.LocaleManager m_LocaleManager;
        public const string kSection = "General";
        public const string kGeneralGroup = "General";
        public const string kBulkActionsGroup = "BulkActions";
        public const string kCrosswalksGroup = "Crosswalks";
        public const string kNewIntersectionsGroup = "NewIntersections";
        public const string kAboutGroup = "About";

        public Setting(IMod mod, bool asDefault = false) : base(mod)
        {
            if (!asDefault)
            {
                m_LocaleManager = new ModLocalization.LocaleManager();
                m_LocaleManager.RegisterVanillaLocalizationObserver(this);
            }

            SetDefaults();
        }

        [SettingsUISection(kSection, kGeneralGroup)]
        [SettingsUISetter(typeof(Setting), nameof(OnUseGameLanguageSet))]
        public bool UseGameLanguage { get; set; }

        [SettingsUISection(kSection, kGeneralGroup)]
        [SettingsUIDropdown(typeof(Setting), nameof(GetLanguageOptions))]
        [SettingsUIValueVersion(typeof(ModLocalization), nameof(ModLocalization.LanguageSourceVersion))]
        [SettingsUISetter(typeof(Setting), nameof(ChangeModLanguage))]
        [SettingsUIDisableByCondition(typeof(Setting), nameof(UseGameLanguage))]
        public string CurrentLocale { get; set; } = ModLocalization.DefaultLocaleId;

        [SettingsUISection(kSection, kGeneralGroup)]
        public string TranslationCoverageStatus => ModLocalization.GetSelectedLocaleCoverage(UseGameLanguage, CurrentLocale);

        public bool IsBulkActionRunning => TrafficSettingsStatusState.IsBusy;
        public bool CrosswalkFeaturesWorkInProgress => true;
        public bool CrosswalkControlsDisabled => CrosswalkFeaturesWorkInProgress || IsBulkActionRunning;
        public bool CrosswalkDefaultControlsDisabled => CrosswalkFeaturesWorkInProgress;
        public bool CrosswalkUnsafeDefaultControlsDisabled => CrosswalkFeaturesWorkInProgress || NewIntersectionsCrosswalks;

        [SettingsUIButton]
        [SettingsUIConfirmation]
        [SettingsUISection(kSection, kBulkActionsGroup)]
        [SettingsUIValueVersion(typeof(TrafficSettingsStatusState), nameof(TrafficSettingsStatusState.StateVersion))]
        [SettingsUIDisableByCondition(typeof(Setting), nameof(IsBulkActionRunning))]
        public bool RemoveAllConnections
        {
            set
            {
                if (value)
                {
                    QueueAction(GlobalTrafficAction.RemoveAllConnections);
                }
            }
        }

        [SettingsUIButton]
        [SettingsUIConfirmation]
        [SettingsUISection(kSection, kBulkActionsGroup)]
        [SettingsUIValueVersion(typeof(TrafficSettingsStatusState), nameof(TrafficSettingsStatusState.StateVersion))]
        [SettingsUIDisableByCondition(typeof(Setting), nameof(IsBulkActionRunning))]
        public bool RemoveUTurns
        {
            set
            {
                if (value)
                {
                    QueueAction(GlobalTrafficAction.RemoveUTurns);
                }
            }
        }

        [SettingsUIButton]
        [SettingsUIConfirmation]
        [SettingsUISection(kSection, kBulkActionsGroup)]
        [SettingsUIValueVersion(typeof(TrafficSettingsStatusState), nameof(TrafficSettingsStatusState.StateVersion))]
        [SettingsUIDisableByCondition(typeof(Setting), nameof(IsBulkActionRunning))]
        public bool RemoveUnsafeConnections
        {
            set
            {
                if (value)
                {
                    QueueAction(GlobalTrafficAction.RemoveUnsafe);
                }
            }
        }

        [SettingsUIButton]
        [SettingsUIConfirmation]
        [SettingsUISection(kSection, kBulkActionsGroup)]
        [SettingsUIValueVersion(typeof(TrafficSettingsStatusState), nameof(TrafficSettingsStatusState.StateVersion))]
        [SettingsUIDisableByCondition(typeof(Setting), nameof(IsBulkActionRunning))]
        public bool ResetToVanilla
        {
            set
            {
                if (value)
                {
                    QueueAction(GlobalTrafficAction.ResetToVanilla);
                }
            }
        }

        [SettingsUISection(kSection, kCrosswalksGroup)]
        [SettingsUIDisableByCondition(typeof(Setting), nameof(CrosswalkControlsDisabled))]
        public bool RemoveUnsafeCrosswalksWithVisualRemoval { get; set; }

        [SettingsUISection(kSection, kCrosswalksGroup)]
        [SettingsUIDisableByCondition(typeof(Setting), nameof(CrosswalkControlsDisabled))]
        public bool RemoveCrosswalkByDefault { get; set; }

        [SettingsUISection(kSection, kCrosswalksGroup)]
        [SettingsUIDisableByCondition(typeof(Setting), nameof(CrosswalkControlsDisabled))]
        public bool RemoveInvisibleCrosswalkByDefault { get; set; }

        [SettingsUIButton]
        [SettingsUIConfirmation]
        [SettingsUISection(kSection, kCrosswalksGroup)]
        [SettingsUIValueVersion(typeof(TrafficSettingsStatusState), nameof(TrafficSettingsStatusState.StateVersion))]
        [SettingsUIDisableByCondition(typeof(Setting), nameof(CrosswalkControlsDisabled))]
        public bool RemoveAllCrosswalks
        {
            set
            {
                if (value)
                {
                    QueueAction(RemoveUnsafeCrosswalksWithVisualRemoval
                        ? GlobalTrafficAction.RemoveAllCrosswalkVisualsAndUnsafe
                        : GlobalTrafficAction.RemoveAllCrosswalkVisuals);
                }
            }
        }

        [SettingsUIButton]
        [SettingsUIConfirmation]
        [SettingsUISection(kSection, kCrosswalksGroup)]
        [SettingsUIValueVersion(typeof(TrafficSettingsStatusState), nameof(TrafficSettingsStatusState.StateVersion))]
        [SettingsUIDisableByCondition(typeof(Setting), nameof(CrosswalkControlsDisabled))]
        public bool ApplyAllCrosswalks
        {
            set
            {
                if (value)
                {
                    QueueAction(GlobalTrafficAction.ApplyAllCrosswalkVisuals);
                }
            }
        }

        [SettingsUISection(kSection, kNewIntersectionsGroup)]
        [SettingsUISetter(typeof(Setting), nameof(OnNewIntersectionsVanillaSet))]
        public bool NewIntersectionsVanilla { get; set; } = true;

        [SettingsUISection(kSection, kNewIntersectionsGroup)]
        [SettingsUIDisableByCondition(typeof(Setting), nameof(NewIntersectionsVanilla))]
        public bool NewIntersectionsWithoutUTurns { get; set; }

        [SettingsUISection(kSection, kNewIntersectionsGroup)]
        [SettingsUIDisableByCondition(typeof(Setting), nameof(NewIntersectionsVanilla))]
        public bool NewIntersectionsWithoutUnsafe { get; set; }

        [SettingsUISection(kSection, kCrosswalksGroup)]
        [SettingsUIDisableByCondition(typeof(Setting), nameof(CrosswalkDefaultControlsDisabled))]
        [SettingsUISetter(typeof(Setting), nameof(OnNewIntersectionsCrosswalksSet))]
        public bool NewIntersectionsCrosswalks { get; set; } = true;

        [SettingsUISection(kSection, kCrosswalksGroup)]
        [SettingsUIDisableByCondition(typeof(Setting), nameof(CrosswalkUnsafeDefaultControlsDisabled))]
        public bool NewIntersectionsUnsafeCrosswalks { get; set; } = true;

        [SettingsUISection(kSection, kAboutGroup)]
        public string Version => Mod.DisplayVersion;

        public int NewIntersectionDefaultsVersion { get; set; } = kNewIntersectionDefaultsVersion;

        private static void QueueAction(GlobalTrafficAction action)
        {
            try
            {
                if (IsCrosswalkAction(action))
                {
                    TrafficSettingsStatusState.ShowResult(TrafficSettingsStatusKind.Warning, "Crosswalk tools are currently marked as work in progress and are disabled in this version.");
                    return;
                }

                Mod.LogInfo($"Settings button requested action {action}.");

                World world = World.DefaultGameObjectInjectionWorld;
                if (world == null)
                {
                    TrafficSettingsStatusState.ShowResult(TrafficSettingsStatusKind.Error, "Traffic Settings world is not available yet.");
                    Mod.LogError("World not found.");
                    return;
                }

                TrafficSettingsApplySystem system = world.GetExistingSystemManaged<TrafficSettingsApplySystem>();
                if (system == null)
                {
                    TrafficSettingsStatusState.ShowResult(TrafficSettingsStatusKind.Error, "Traffic Settings system is not available yet.");
                    Mod.LogError("TrafficSettingsApplySystem not found.");
                    return;
                }

                if (!system.QueueAction(action, out string error))
                {
                    if (system.IsBusy)
                    {
                        if (!TrafficSettingsStatusState.IsBusy)
                        {
                            TrafficSettingsStatusState.ShowResult(TrafficSettingsStatusKind.Warning, "Traffic Settings is already processing another action. Please wait for it to finish.");
                        }
                        return;
                    }

                    TrafficSettingsStatusState.ShowResult(TrafficSettingsStatusKind.Error, error);
                    Mod.LogError($"QueueAction rejected: {error}");
                    return;
                }

                Mod.LogInfo($"Queued global traffic action: {action}");
            }
            catch (System.Exception ex)
            {
                TrafficSettingsStatusState.ShowResult(TrafficSettingsStatusKind.Error, "Traffic Settings could not queue the requested action.");
                Mod.LogError($"QueueAction error: {ex}");
            }
        }

        public override void SetDefaults()
        {
            UseGameLanguage = true;
            CurrentLocale = ModLocalization.DefaultLocaleId;
            NewIntersectionsVanilla = true;
            NewIntersectionsWithoutUTurns = false;
            NewIntersectionsWithoutUnsafe = false;
            RemoveUnsafeCrosswalksWithVisualRemoval = false;
            RemoveCrosswalkByDefault = false;
            RemoveInvisibleCrosswalkByDefault = false;
            NewIntersectionsCrosswalks = true;
            NewIntersectionsUnsafeCrosswalks = true;
            NewIntersectionDefaultsVersion = kNewIntersectionDefaultsVersion;
        }

        public override void Apply()
        {
            NormalizeNewIntersectionDefaults();
            base.Apply();
        }

        public void OnUseGameLanguageSet(bool value)
        {
            if (UseGameLanguage == value)
            {
                return;
            }

            UseGameLanguage = value;

            if (value)
            {
                CurrentLocale = ModLocalization.GetGameLocaleOrFallback();
            }

            m_LocaleManager?.ApplyConfiguredLanguage(UseGameLanguage, CurrentLocale);
        }

        public void ChangeModLanguage(string value)
        {
            string normalizedLocale = ModLocalization.NormalizeLocaleId(value);
            CurrentLocale = normalizedLocale;
            m_LocaleManager?.ApplyConfiguredLanguage(UseGameLanguage, CurrentLocale);
        }

        public void OnNewIntersectionsVanillaSet(bool value)
        {
            if (NewIntersectionsVanilla == value)
            {
                return;
            }

            if (value)
            {
                NewIntersectionsWithoutUTurns = false;
                NewIntersectionsWithoutUnsafe = false;
            }
        }

        public void OnNewIntersectionsCrosswalksSet(bool value)
        {
            if (NewIntersectionsCrosswalks == value)
            {
                return;
            }

            if (value)
            {
                NewIntersectionsUnsafeCrosswalks = true;
            }
        }

        internal void GetNewIntersectionDefaultActions(out GlobalTrafficAction primary, out GlobalTrafficAction followUp)
        {
            NormalizeNewIntersectionDefaults();

            followUp = GlobalTrafficAction.None;
            if (NewIntersectionsVanilla)
            {
                primary = GlobalTrafficAction.None;
                return;
            }

            if (NewIntersectionsWithoutUTurns)
            {
                primary = GlobalTrafficAction.RemoveUTurns;
                if (NewIntersectionsWithoutUnsafe)
                {
                    followUp = GlobalTrafficAction.RemoveUnsafe;
                }

                return;
            }

            if (NewIntersectionsWithoutUnsafe)
            {
                primary = GlobalTrafficAction.RemoveUnsafe;
                return;
            }

            primary = GlobalTrafficAction.None;
        }

        internal void GetNewIntersectionCrosswalkDefaultAction(out GlobalTrafficAction action)
        {
            action = GlobalTrafficAction.None;
        }

        internal void NormalizeLoadedDefaults()
        {
            CurrentLocale = ModLocalization.NormalizeLocaleId(CurrentLocale);
            NormalizeNewIntersectionDefaults();
        }

        internal void ApplyLoadedSettings()
        {
            string gameLocale = GameManager.instance.localizationManager.activeLocaleId;
            (CurrentLocale, UseGameLanguage) = ModLocalization.LocaleManager.ApplySettings(gameLocale, UseGameLanguage, CurrentLocale);
            m_LocaleManager?.ApplyConfiguredLanguage(UseGameLanguage, CurrentLocale);
        }

        internal void Unload()
        {
            m_LocaleManager?.Dispose();
        }

        private DropdownItem<string>[] GetLanguageOptions()
        {
            return ModLocalization.GetLanguageOptions().ToArray();
        }

        private void NormalizeNewIntersectionDefaults()
        {
            if (NewIntersectionDefaultsVersion < 1 &&
                !NewIntersectionsVanilla &&
                !NewIntersectionsWithoutUTurns &&
                !NewIntersectionsWithoutUnsafe)
            {
                NewIntersectionsVanilla = true;
            }

            if (NewIntersectionDefaultsVersion < 2)
            {
                NewIntersectionsCrosswalks = true;
                NewIntersectionsUnsafeCrosswalks = true;
            }

            if (NewIntersectionsVanilla)
            {
                NewIntersectionsWithoutUTurns = false;
                NewIntersectionsWithoutUnsafe = false;
            }

            if (NewIntersectionsCrosswalks)
            {
                NewIntersectionsUnsafeCrosswalks = true;
            }

            NewIntersectionDefaultsVersion = kNewIntersectionDefaultsVersion;
        }

        private static bool IsCrosswalkAction(GlobalTrafficAction action)
        {
            return action == GlobalTrafficAction.RemoveAllCrosswalkVisuals ||
                   action == GlobalTrafficAction.ApplyAllCrosswalkVisuals ||
                   action == GlobalTrafficAction.RemoveAllUnsafeCrosswalks ||
                   action == GlobalTrafficAction.ApplyAllUnsafeCrosswalks ||
                   action == GlobalTrafficAction.RemoveAllCrosswalkVisualsAndUnsafe;
        }
    }

    public abstract class LocaleBase : IDictionarySource
    {
        private readonly Setting m_Setting;
        private readonly Dictionary<string, string> m_Entries;
        private readonly string m_LocaleId;

        protected LocaleBase(Setting setting, string localeId)
        {
            m_Setting = setting;
            m_LocaleId = localeId;
            m_Entries = BuildEntries();
        }

        protected Setting Setting => m_Setting;

        protected abstract Dictionary<string, string> BuildEntries();

        public IEnumerable<KeyValuePair<string, string>> ReadEntries(IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
        {
            return m_Entries;
        }

        public void Unload()
        {
        }

        public override string ToString()
        {
            return $"Traffic_Settings.Locale.{m_LocaleId}";
        }
    }

}
