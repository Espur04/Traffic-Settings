using System;
using System.Collections.Generic;
using System.Linq;
using Colossal;
using Colossal.Localization;
using Game.SceneFlow;
using Game.UI.Widgets;

namespace Traffic_Settings
{
    internal static class ModLocalization
    {
        internal static readonly Dictionary<string, Tuple<string, string, IDictionarySource>> LocaleSources = new Dictionary<string, Tuple<string, string, IDictionarySource>>(StringComparer.OrdinalIgnoreCase);

        internal const string DefaultLocaleId = "en-US";

        private static readonly string[] s_LocaleOrder =
        {
            "en-US",
            "fr-FR",
            "de-DE",
            "es-ES",
            "pt-BR",
            "it-IT",
            "pl-PL",
            "ru-RU",
            "zh-HANS",
            "ko-KR",
            "ja-JP",
        };

        private static readonly Dictionary<string, string> s_LocaleAliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "en", "en-US" },
            { "fr", "fr-FR" },
            { "de", "de-DE" },
            { "es", "es-ES" },
            { "pt", "pt-BR" },
            { "pt-PT", "pt-BR" },
            { "it", "it-IT" },
            { "pl", "pl-PL" },
            { "ru", "ru-RU" },
            { "zh", "zh-HANS" },
            { "zh-CN", "zh-HANS" },
            { "zh-SG", "zh-HANS" },
            { "zh-HANS", "zh-HANS" },
            { "zh-HANT", "zh-HANS" },
            { "zh-TW", "zh-HANS" },
            { "zh-HK", "zh-HANS" },
            { "zh-MO", "zh-HANS" },
            { "ko", "ko-KR" },
            { "ja", "ja-JP" },
        };

        private static int s_LanguageSourceVersion;

        internal static int LanguageSourceVersion => s_LanguageSourceVersion;

        internal static string GetLanguageNameLocaleID()
        {
            return $"{nameof(Traffic_Settings)}.Language.DisplayName";
        }

        internal static void Initialize(Setting setting)
        {
            LocaleSources.Clear();

            RegisterLocale("en-US", new LocaleEN(setting));
            RegisterLocale("fr-FR", new LocaleFR(setting));
            RegisterLocale("de-DE", new LocaleDE(setting));
            RegisterLocale("es-ES", new LocaleES(setting));
            RegisterLocale("pt-BR", new LocalePT(setting));
            RegisterLocale("it-IT", new LocaleIT(setting));
            RegisterLocale("pl-PL", new LocalePL(setting));
            RegisterLocale("ru-RU", new LocaleRU(setting));
            RegisterLocale("zh-HANS", new LocaleZH(setting));
            RegisterLocale("ko-KR", new LocaleKO(setting));
            RegisterLocale("ja-JP", new LocaleJA(setting));

            s_LanguageSourceVersion++;
        }

        internal static void Dispose()
        {
            LocalizationManager manager = GameManager.instance?.localizationManager;
            if (manager != null)
            {
                foreach (KeyValuePair<string, Tuple<string, string, IDictionarySource>> pair in LocaleSources)
                {
                    manager.RemoveSource(pair.Key, pair.Value.Item3);
                }
            }

            LocaleSources.Clear();
            s_LanguageSourceVersion++;
        }

        internal static string NormalizeLocaleId(string localeId)
        {
            if (string.IsNullOrWhiteSpace(localeId))
            {
                return DefaultLocaleId;
            }

            string normalizedLocale = localeId.Trim().Replace('_', '-');
            if (LocaleSources.ContainsKey(normalizedLocale))
            {
                return normalizedLocale;
            }

            if (s_LocaleAliases.TryGetValue(normalizedLocale, out string aliasLocale) && LocaleSources.ContainsKey(aliasLocale))
            {
                return aliasLocale;
            }

            if (normalizedLocale.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
            {
                return "zh-HANS";
            }

            int separatorIndex = normalizedLocale.IndexOf('-');
            string prefix = separatorIndex >= 0
                ? normalizedLocale.Substring(0, separatorIndex)
                : normalizedLocale;

            switch (prefix.ToLowerInvariant())
            {
                case "en":
                    return "en-US";
                case "fr":
                    return "fr-FR";
                case "de":
                    return "de-DE";
                case "es":
                    return "es-ES";
                case "pt":
                    return "pt-BR";
                case "it":
                    return "it-IT";
                case "pl":
                    return "pl-PL";
                case "ru":
                    return "ru-RU";
                case "ko":
                    return "ko-KR";
                case "ja":
                    return "ja-JP";
                default:
                    return DefaultLocaleId;
            }
        }

        internal static string GetGameLocaleOrFallback()
        {
            return NormalizeLocaleId(GameManager.instance.localizationManager.activeLocaleId);
        }

        internal static IEnumerable<DropdownItem<string>> GetLanguageOptions()
        {
            return s_LocaleOrder
                .Where(LocaleSources.ContainsKey)
                .Select(localeId => new DropdownItem<string>
                {
                    value = localeId,
                    displayName = LocaleSources[localeId].Item1,
                });
        }

        internal static string GetSelectedLocaleCoverage(bool useGameLanguage, string currentLocale)
        {
            string localeId = useGameLanguage
                ? GetGameLocaleOrFallback()
                : NormalizeLocaleId(currentLocale);

            return LocaleSources.TryGetValue(localeId, out Tuple<string, string, IDictionarySource> source)
                ? source.Item2
                : "100%";
        }

        internal sealed class LocaleManager : IDisposable
        {
            private readonly LocalizationManager m_LocalizationManager;
            private bool m_Disposed;
            private bool m_DisableObserver;
            private string m_OverrideGameLocale;
            private string m_OverrideSourceLocale;
            private Setting m_Setting;

            internal LocaleManager()
            {
                m_LocalizationManager = GameManager.instance.localizationManager;
            }

            internal void RegisterVanillaLocalizationObserver(Setting setting)
            {
                m_Setting = setting;
                m_LocalizationManager.onActiveDictionaryChanged += OnActiveDictionaryChanged;
            }

            internal void ApplyConfiguredLanguage(bool useGameLanguage, string currentLocale)
            {
                if (m_Disposed)
                {
                    return;
                }

                string actualGameLocale = m_LocalizationManager.activeLocaleId;
                string effectiveLocale = useGameLanguage
                    ? NormalizeLocaleId(actualGameLocale)
                    : NormalizeLocaleId(currentLocale);

                m_DisableObserver = true;
                try
                {
                    ClearOverride();
                    AttachOverride(actualGameLocale, effectiveLocale);
                }
                finally
                {
                    m_DisableObserver = false;
                }
            }

            public void Dispose()
            {
                if (m_Disposed)
                {
                    return;
                }

                m_Disposed = true;
                m_LocalizationManager.onActiveDictionaryChanged -= OnActiveDictionaryChanged;
                ClearOverride();
                m_Setting = null;
            }

            internal static (string CurrentLocale, bool UseGameLanguage) ApplySettings(string gameLocale, bool useGameLanguage, string currentLocale)
            {
                string normalizedGameLocale = NormalizeLocaleId(gameLocale);
                string normalizedCurrentLocale = NormalizeLocaleId(currentLocale);

                if (useGameLanguage)
                {
                    return (normalizedGameLocale, true);
                }

                if (!LocaleSources.ContainsKey(normalizedCurrentLocale))
                {
                    return (DefaultLocaleId, false);
                }

                return (normalizedCurrentLocale, false);
            }

            private void OnActiveDictionaryChanged()
            {
                if (m_DisableObserver || m_Disposed || m_Setting == null)
                {
                    return;
                }

                if (m_Setting.UseGameLanguage)
                {
                    m_Setting.CurrentLocale = GetGameLocaleOrFallback();
                }

                ApplyConfiguredLanguage(m_Setting.UseGameLanguage, m_Setting.CurrentLocale);
            }

            private void AttachOverride(string actualGameLocale, string sourceLocale)
            {
                if (string.IsNullOrWhiteSpace(actualGameLocale) ||
                    string.IsNullOrWhiteSpace(sourceLocale) ||
                    string.Equals(actualGameLocale, sourceLocale, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                if (!LocaleSources.TryGetValue(sourceLocale, out Tuple<string, string, IDictionarySource> source))
                {
                    return;
                }

                m_LocalizationManager.RemoveSource(actualGameLocale, source.Item3);
                m_LocalizationManager.AddSource(actualGameLocale, source.Item3);
                m_OverrideGameLocale = actualGameLocale;
                m_OverrideSourceLocale = sourceLocale;
            }

            private void ClearOverride()
            {
                if (string.IsNullOrWhiteSpace(m_OverrideGameLocale) ||
                    string.IsNullOrWhiteSpace(m_OverrideSourceLocale))
                {
                    return;
                }

                if (LocaleSources.TryGetValue(m_OverrideSourceLocale, out Tuple<string, string, IDictionarySource> source))
                {
                    m_LocalizationManager.RemoveSource(m_OverrideGameLocale, source.Item3);
                }

                m_OverrideGameLocale = null;
                m_OverrideSourceLocale = null;
            }
        }

        private static void RegisterLocale(string localeId, LocaleBase source)
        {
            Dictionary<string, string> entries = source.ReadEntries(null, null).ToDictionary(pair => pair.Key, pair => pair.Value);
            string displayName = entries.TryGetValue(GetLanguageNameLocaleID(), out string localizedName) &&
                                 !string.IsNullOrWhiteSpace(localizedName)
                ? localizedName
                : localeId;

            LocaleSources[localeId] = new Tuple<string, string, IDictionarySource>(displayName, "100%", source);
            GameManager.instance.localizationManager.AddSource(localeId, source);
        }
    }
}
