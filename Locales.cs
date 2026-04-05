using System.Collections.Generic;

namespace Traffic_Settings
{
    internal sealed class LocaleText
    {
        public string LanguageDisplayName { get; set; }
        public string SettingsTitle { get; set; }
        public string GeneralTab { get; set; }
        public string GeneralGroup { get; set; }
        public string BulkActionsGroup { get; set; }
        public string CrosswalksGroup { get; set; }
        public string NewIntersectionsGroup { get; set; }
        public string AboutGroup { get; set; }
        public string UseGameLanguageLabel { get; set; }
        public string UseGameLanguageDescription { get; set; }
        public string CurrentLocaleLabel { get; set; }
        public string CurrentLocaleDescription { get; set; }
        public string TranslationCoverageLabel { get; set; }
        public string TranslationCoverageDescription { get; set; }
        public string RemoveAllConnectionsLabel { get; set; }
        public string RemoveAllConnectionsDescription { get; set; }
        public string RemoveAllConnectionsWarning { get; set; }
        public string RemoveUTurnsLabel { get; set; }
        public string RemoveUTurnsDescription { get; set; }
        public string RemoveUTurnsWarning { get; set; }
        public string RemoveUnsafeConnectionsLabel { get; set; }
        public string RemoveUnsafeConnectionsDescription { get; set; }
        public string RemoveUnsafeConnectionsWarning { get; set; }
        public string ResetToVanillaLabel { get; set; }
        public string ResetToVanillaDescription { get; set; }
        public string ResetToVanillaWarning { get; set; }
        public string RemoveUnsafeCrosswalksWithVisualRemovalLabel { get; set; }
        public string RemoveUnsafeCrosswalksWithVisualRemovalDescription { get; set; }
        public string RemoveCrosswalkByDefaultLabel { get; set; }
        public string RemoveCrosswalkByDefaultDescription { get; set; }
        public string RemoveInvisibleCrosswalkByDefaultLabel { get; set; }
        public string RemoveInvisibleCrosswalkByDefaultDescription { get; set; }
        public string RemoveAllCrosswalksLabel { get; set; }
        public string RemoveAllCrosswalksDescription { get; set; }
        public string RemoveAllCrosswalksWarning { get; set; }
        public string ApplyAllCrosswalksLabel { get; set; }
        public string ApplyAllCrosswalksDescription { get; set; }
        public string ApplyAllCrosswalksWarning { get; set; }
        public string RemoveAllCrosswalkVisualsLabel { get; set; }
        public string RemoveAllCrosswalkVisualsDescription { get; set; }
        public string RemoveAllCrosswalkVisualsWarning { get; set; }
        public string ApplyAllCrosswalkVisualsLabel { get; set; }
        public string ApplyAllCrosswalkVisualsDescription { get; set; }
        public string ApplyAllCrosswalkVisualsWarning { get; set; }
        public string RemoveAllUnsafeCrosswalksLabel { get; set; }
        public string RemoveAllUnsafeCrosswalksDescription { get; set; }
        public string RemoveAllUnsafeCrosswalksWarning { get; set; }
        public string ApplyAllUnsafeCrosswalksLabel { get; set; }
        public string ApplyAllUnsafeCrosswalksDescription { get; set; }
        public string ApplyAllUnsafeCrosswalksWarning { get; set; }
        public string NewIntersectionsVanillaLabel { get; set; }
        public string NewIntersectionsVanillaDescription { get; set; }
        public string NewIntersectionsWithoutUTurnsLabel { get; set; }
        public string NewIntersectionsWithoutUTurnsDescription { get; set; }
        public string NewIntersectionsWithoutUnsafeLabel { get; set; }
        public string NewIntersectionsWithoutUnsafeDescription { get; set; }
        public string NewIntersectionsCrosswalksLabel { get; set; }
        public string NewIntersectionsCrosswalksDescription { get; set; }
        public string NewIntersectionsUnsafeCrosswalksLabel { get; set; }
        public string NewIntersectionsUnsafeCrosswalksDescription { get; set; }
        public string VersionLabel { get; set; }
        public string VersionDescription { get; set; }
    }

    internal static class LocaleDictionaryBuilder
    {
        internal static Dictionary<string, string> Build(Setting setting, LocaleText text)
        {
            return new Dictionary<string, string>
            {
                { ModLocalization.GetLanguageNameLocaleID(), text.LanguageDisplayName },
                { setting.GetSettingsLocaleID(), text.SettingsTitle },
                { setting.GetOptionTabLocaleID(Setting.kSection), text.GeneralTab },
                { setting.GetOptionGroupLocaleID(Setting.kGeneralGroup), text.GeneralGroup },
                { setting.GetOptionGroupLocaleID(Setting.kBulkActionsGroup), text.BulkActionsGroup },
                { setting.GetOptionGroupLocaleID(Setting.kCrosswalksGroup), "Crosswalks (IN WORK)" },
                { setting.GetOptionGroupLocaleID(Setting.kNewIntersectionsGroup), text.NewIntersectionsGroup },
                { setting.GetOptionGroupLocaleID(Setting.kAboutGroup), text.AboutGroup },

                { setting.GetOptionLabelLocaleID(nameof(Setting.UseGameLanguage)), text.UseGameLanguageLabel },
                { setting.GetOptionDescLocaleID(nameof(Setting.UseGameLanguage)), text.UseGameLanguageDescription },

                { setting.GetOptionLabelLocaleID(nameof(Setting.CurrentLocale)), text.CurrentLocaleLabel },
                { setting.GetOptionDescLocaleID(nameof(Setting.CurrentLocale)), text.CurrentLocaleDescription },

                { setting.GetOptionLabelLocaleID(nameof(Setting.TranslationCoverageStatus)), text.TranslationCoverageLabel },
                { setting.GetOptionDescLocaleID(nameof(Setting.TranslationCoverageStatus)), text.TranslationCoverageDescription },

                { setting.GetOptionLabelLocaleID(nameof(Setting.RemoveAllConnections)), text.RemoveAllConnectionsLabel },
                { setting.GetOptionDescLocaleID(nameof(Setting.RemoveAllConnections)), text.RemoveAllConnectionsDescription },
                { setting.GetOptionWarningLocaleID(nameof(Setting.RemoveAllConnections)), text.RemoveAllConnectionsWarning },

                { setting.GetOptionLabelLocaleID(nameof(Setting.RemoveUTurns)), text.RemoveUTurnsLabel },
                { setting.GetOptionDescLocaleID(nameof(Setting.RemoveUTurns)), text.RemoveUTurnsDescription },
                { setting.GetOptionWarningLocaleID(nameof(Setting.RemoveUTurns)), text.RemoveUTurnsWarning },

                { setting.GetOptionLabelLocaleID(nameof(Setting.RemoveUnsafeConnections)), text.RemoveUnsafeConnectionsLabel },
                { setting.GetOptionDescLocaleID(nameof(Setting.RemoveUnsafeConnections)), text.RemoveUnsafeConnectionsDescription },
                { setting.GetOptionWarningLocaleID(nameof(Setting.RemoveUnsafeConnections)), text.RemoveUnsafeConnectionsWarning },

                { setting.GetOptionLabelLocaleID(nameof(Setting.ResetToVanilla)), text.ResetToVanillaLabel },
                { setting.GetOptionDescLocaleID(nameof(Setting.ResetToVanilla)), text.ResetToVanillaDescription },
                { setting.GetOptionWarningLocaleID(nameof(Setting.ResetToVanilla)), text.ResetToVanillaWarning },

                { setting.GetOptionLabelLocaleID(nameof(Setting.RemoveUnsafeCrosswalksWithVisualRemoval)), "Also Remove Invisible Crossings" },
                { setting.GetOptionDescLocaleID(nameof(Setting.RemoveUnsafeCrosswalksWithVisualRemoval)), "When enabled, removing crosswalks also removes invisible pedestrian crossings, including highway ones" },

                { setting.GetOptionLabelLocaleID(nameof(Setting.RemoveCrosswalkByDefault)), "Remove Crosswalk by Default" },
                { setting.GetOptionDescLocaleID(nameof(Setting.RemoveCrosswalkByDefault)), "Work in progress placeholder for future default crosswalk removal behavior" },

                { setting.GetOptionLabelLocaleID(nameof(Setting.RemoveInvisibleCrosswalkByDefault)), "Remove Invisible Crosswalk by Default" },
                { setting.GetOptionDescLocaleID(nameof(Setting.RemoveInvisibleCrosswalkByDefault)), "Work in progress placeholder for future default invisible crossing removal behavior" },

                { setting.GetOptionLabelLocaleID(nameof(Setting.RemoveAllCrosswalks)), "Remove All Crosswalks" },
                { setting.GetOptionDescLocaleID(nameof(Setting.RemoveAllCrosswalks)), "Remove visual crosswalk markings across every supported intersection in the current save" },
                { setting.GetOptionWarningLocaleID(nameof(Setting.RemoveAllCrosswalks)), "This will change crosswalk markings on every supported intersection in the current save." },

                { setting.GetOptionLabelLocaleID(nameof(Setting.ApplyAllCrosswalks)), "Apply All Crosswalks" },
                { setting.GetOptionDescLocaleID(nameof(Setting.ApplyAllCrosswalks)), "Apply visual crosswalk markings across every supported intersection in the current save" },
                { setting.GetOptionWarningLocaleID(nameof(Setting.ApplyAllCrosswalks)), "This will change crosswalk markings on every supported intersection in the current save." },

                { setting.GetOptionLabelLocaleID(nameof(Setting.NewIntersectionsVanilla)), text.NewIntersectionsVanillaLabel },
                { setting.GetOptionDescLocaleID(nameof(Setting.NewIntersectionsVanilla)), text.NewIntersectionsVanillaDescription },

                { setting.GetOptionLabelLocaleID(nameof(Setting.NewIntersectionsWithoutUTurns)), text.NewIntersectionsWithoutUTurnsLabel },
                { setting.GetOptionDescLocaleID(nameof(Setting.NewIntersectionsWithoutUTurns)), text.NewIntersectionsWithoutUTurnsDescription },

                { setting.GetOptionLabelLocaleID(nameof(Setting.NewIntersectionsWithoutUnsafe)), text.NewIntersectionsWithoutUnsafeLabel },
                { setting.GetOptionDescLocaleID(nameof(Setting.NewIntersectionsWithoutUnsafe)), text.NewIntersectionsWithoutUnsafeDescription },

                { setting.GetOptionLabelLocaleID(nameof(Setting.NewIntersectionsCrosswalks)), "Crosswalk Visuals" },
                { setting.GetOptionDescLocaleID(nameof(Setting.NewIntersectionsCrosswalks)), "Leave visual crosswalks unchanged on newly created intersections by default" },

                { setting.GetOptionLabelLocaleID(nameof(Setting.NewIntersectionsUnsafeCrosswalks)), "Invisible Crossings" },
                { setting.GetOptionDescLocaleID(nameof(Setting.NewIntersectionsUnsafeCrosswalks)), "When crosswalk visuals are disabled by default, keep or remove invisible pedestrian crossings on newly created intersections" },

                { setting.GetOptionLabelLocaleID(nameof(Setting.Version)), text.VersionLabel },
                { setting.GetOptionDescLocaleID(nameof(Setting.Version)), text.VersionDescription },
            };
        }
    }

    internal sealed class LocaleEN : LocaleBase
    {
        public LocaleEN(Setting setting) : base(setting, "en-US")
        {
        }

        protected override Dictionary<string, string> BuildEntries()
        {
            return LocaleDictionaryBuilder.Build(Setting, new LocaleText
            {
                LanguageDisplayName = "English",
                SettingsTitle = "Traffic Settings",
                GeneralTab = "General",
                GeneralGroup = "General",
                BulkActionsGroup = "Apply to All Intersections",
                CrosswalksGroup = "Crosswalks (IN WORK)",
                NewIntersectionsGroup = "Defaults for New Intersections",
                AboutGroup = "About",
                UseGameLanguageLabel = "Use Game Language",
                UseGameLanguageDescription = "When enabled, the mod language follows the language selected for the game",
                CurrentLocaleLabel = "Language",
                CurrentLocaleDescription = "Sets the language used by the mod",
                TranslationCoverageLabel = "Translation Coverage",
                TranslationCoverageDescription = "Current translation coverage for the selected mod language",
                RemoveAllConnectionsLabel = "Remove All Connections",
                RemoveAllConnectionsDescription = "Apply the Traffic lane-connector action to every supported intersection in the current save",
                RemoveAllConnectionsWarning = "This will overwrite lane connections on every supported intersection in the current save.",
                RemoveUTurnsLabel = "Remove U-Turns",
                RemoveUTurnsDescription = "Remove U-turn lane connections from every supported intersection in the current save",
                RemoveUTurnsWarning = "This will overwrite lane connections on every supported intersection in the current save.",
                RemoveUnsafeConnectionsLabel = "Remove Unsafe Connections",
                RemoveUnsafeConnectionsDescription = "Remove unsafe lane connections from every supported intersection in the current save",
                RemoveUnsafeConnectionsWarning = "This will overwrite lane connections on every supported intersection in the current save.",
                ResetToVanillaLabel = "Reset to Vanilla",
                ResetToVanillaDescription = "Remove all custom lane connections created by this mod from every supported intersection in the current save",
                ResetToVanillaWarning = "This will remove every custom lane-connection override in the current save.",
                RemoveUnsafeCrosswalksWithVisualRemovalLabel = "Also Remove Invisible Crossings",
                RemoveUnsafeCrosswalksWithVisualRemovalDescription = "When enabled, removing crosswalks also removes invisible pedestrian crossings, including highway ones",
                RemoveCrosswalkByDefaultLabel = "Remove Crosswalk by Default",
                RemoveCrosswalkByDefaultDescription = "Work in progress placeholder for future default crosswalk removal behavior",
                RemoveInvisibleCrosswalkByDefaultLabel = "Remove Invisible Crosswalk by Default",
                RemoveInvisibleCrosswalkByDefaultDescription = "Work in progress placeholder for future default invisible crossing removal behavior",
                RemoveAllCrosswalksLabel = "Remove All Crosswalks",
                RemoveAllCrosswalksDescription = "Remove visual crosswalk markings across every supported intersection in the current save",
                RemoveAllCrosswalksWarning = "This will change crosswalk markings on every supported intersection in the current save.",
                ApplyAllCrosswalksLabel = "Apply All Crosswalks",
                ApplyAllCrosswalksDescription = "Apply visual crosswalk markings across every supported intersection in the current save",
                ApplyAllCrosswalksWarning = "This will change crosswalk markings on every supported intersection in the current save.",
                NewIntersectionsVanillaLabel = "Vanilla",
                NewIntersectionsVanillaDescription = "Leave newly created intersections unchanged by default",
                NewIntersectionsWithoutUTurnsLabel = "Without U-Turns",
                NewIntersectionsWithoutUTurnsDescription = "Automatically remove U-turn lane connections from newly created intersections",
                NewIntersectionsWithoutUnsafeLabel = "Without Unsafe",
                NewIntersectionsWithoutUnsafeDescription = "Automatically remove unsafe lane connections from newly created intersections",
                NewIntersectionsCrosswalksLabel = "Crosswalk Visuals",
                NewIntersectionsCrosswalksDescription = "Leave visual crosswalks unchanged on newly created intersections by default",
                NewIntersectionsUnsafeCrosswalksLabel = "Invisible Crossings",
                NewIntersectionsUnsafeCrosswalksDescription = "When crosswalk visuals are disabled by default, keep or remove invisible pedestrian crossings on newly created intersections",
                VersionLabel = "Version",
                VersionDescription = "Current mod version",
            });
        }
    }

    internal sealed class LocaleFR : LocaleBase
    {
        public LocaleFR(Setting setting) : base(setting, "fr-FR")
        {
        }

        protected override Dictionary<string, string> BuildEntries()
        {
            return LocaleDictionaryBuilder.Build(Setting, new LocaleText
            {
                LanguageDisplayName = "Français",
                SettingsTitle = "Traffic Settings",
                GeneralTab = "Général",
                GeneralGroup = "Général",
                BulkActionsGroup = "Appliquer à toutes les intersections",
                CrosswalksGroup = "Passages piétons (IN WORK)",
                NewIntersectionsGroup = "Paramètres par défaut des nouvelles intersections",
                AboutGroup = "À propos",
                UseGameLanguageLabel = "Utiliser la langue du jeu",
                UseGameLanguageDescription = "Lorsque cette option est activée, la langue du mod suit la langue sélectionnée pour le jeu",
                CurrentLocaleLabel = "Langue",
                CurrentLocaleDescription = "Définit la langue utilisée par le mod",
                TranslationCoverageLabel = "Couverture des traductions",
                TranslationCoverageDescription = "Couverture actuelle des traductions pour la langue du mod sélectionnée",
                RemoveAllConnectionsLabel = "Supprimer toutes les connexions",
                RemoveAllConnectionsDescription = "Applique l'action du connecteur de voies de Traffic à toutes les intersections prises en charge de la sauvegarde actuelle",
                RemoveAllConnectionsWarning = "Cela écrasera les connexions de voies de toutes les intersections prises en charge de la sauvegarde actuelle.",
                RemoveUTurnsLabel = "Supprimer les demi-tours",
                RemoveUTurnsDescription = "Supprime les connexions de demi-tour de toutes les intersections prises en charge de la sauvegarde actuelle",
                RemoveUTurnsWarning = "Cela écrasera les connexions de voies de toutes les intersections prises en charge de la sauvegarde actuelle.",
                RemoveUnsafeConnectionsLabel = "Supprimer les connexions dangereuses",
                RemoveUnsafeConnectionsDescription = "Supprime les connexions de voies dangereuses de toutes les intersections prises en charge de la sauvegarde actuelle",
                RemoveUnsafeConnectionsWarning = "Cela écrasera les connexions de voies de toutes les intersections prises en charge de la sauvegarde actuelle.",
                ResetToVanillaLabel = "Réinitialiser en vanilla",
                ResetToVanillaDescription = "Supprime toutes les connexions de voies personnalisées créées par ce mod sur toutes les intersections prises en charge de la sauvegarde actuelle",
                ResetToVanillaWarning = "Cela supprimera toutes les surcharges personnalisées de connexions de voies de la sauvegarde actuelle.",
                RemoveUnsafeCrosswalksWithVisualRemovalLabel = "Supprimer aussi les passages piétons invisibles",
                RemoveUnsafeCrosswalksWithVisualRemovalDescription = "Lorsque cette option est activée, supprimer les passages piétons retire aussi les traversées piétonnes invisibles, y compris sur autoroute",
                RemoveCrosswalkByDefaultLabel = "Supprimer les passages piétons par défaut",
                RemoveCrosswalkByDefaultDescription = "Option en cours de développement pour un futur comportement par défaut sur les passages piétons",
                RemoveInvisibleCrosswalkByDefaultLabel = "Supprimer les passages piétons invisibles par défaut",
                RemoveInvisibleCrosswalkByDefaultDescription = "Option en cours de développement pour un futur comportement par défaut sur les passages piétons invisibles",
                RemoveAllCrosswalksLabel = "Supprimer tous les passages piétons",
                RemoveAllCrosswalksDescription = "Supprime les marquages visuels des passages piétons sur toutes les intersections prises en charge de la sauvegarde actuelle",
                RemoveAllCrosswalksWarning = "Cela modifiera les marquages de passages piétons de toutes les intersections prises en charge de la sauvegarde actuelle.",
                ApplyAllCrosswalksLabel = "Appliquer tous les passages piétons",
                ApplyAllCrosswalksDescription = "Applique les marquages visuels des passages piétons sur toutes les intersections prises en charge de la sauvegarde actuelle",
                ApplyAllCrosswalksWarning = "Cela modifiera les marquages de passages piétons de toutes les intersections prises en charge de la sauvegarde actuelle.",
                NewIntersectionsVanillaLabel = "Vanilla",
                NewIntersectionsVanillaDescription = "Laisse les nouvelles intersections inchangées par défaut",
                NewIntersectionsWithoutUTurnsLabel = "Sans demi-tours",
                NewIntersectionsWithoutUTurnsDescription = "Supprime automatiquement les connexions de demi-tour des nouvelles intersections",
                NewIntersectionsWithoutUnsafeLabel = "Sans connexions dangereuses",
                NewIntersectionsWithoutUnsafeDescription = "Supprime automatiquement les connexions dangereuses des nouvelles intersections",
                NewIntersectionsCrosswalksLabel = "Passages piétons visuels",
                NewIntersectionsCrosswalksDescription = "Laisse les passages piétons visuels inchangés par défaut sur les nouvelles intersections",
                NewIntersectionsUnsafeCrosswalksLabel = "Passages piétons invisibles",
                NewIntersectionsUnsafeCrosswalksDescription = "Quand les passages piétons visuels sont désactivés par défaut, conserve ou supprime aussi les traversées piétonnes invisibles sur les nouvelles intersections",
                VersionLabel = "Version",
                VersionDescription = "Version actuelle du mod",
            });
        }
    }

    internal sealed class LocaleDE : LocaleBase
    {
        public LocaleDE(Setting setting) : base(setting, "de-DE")
        {
        }

        protected override Dictionary<string, string> BuildEntries()
        {
            return LocaleDictionaryBuilder.Build(Setting, new LocaleText
            {
                LanguageDisplayName = "Deutsch",
                SettingsTitle = "Traffic Settings",
                GeneralTab = "Allgemein",
                GeneralGroup = "Allgemein",
                BulkActionsGroup = "Auf alle Kreuzungen anwenden",
                CrosswalksGroup = "Fußgängerüberwege (IN WORK)",
                NewIntersectionsGroup = "Standardeinstellungen für neue Kreuzungen",
                AboutGroup = "Über",
                UseGameLanguageLabel = "Spielsprache verwenden",
                UseGameLanguageDescription = "Wenn aktiviert, folgt die Sprache des Mods der im Spiel ausgewählten Sprache",
                CurrentLocaleLabel = "Sprache",
                CurrentLocaleDescription = "Legt die vom Mod verwendete Sprache fest",
                TranslationCoverageLabel = "Übersetzungsgrad",
                TranslationCoverageDescription = "Aktueller Übersetzungsgrad für die ausgewählte Mod-Sprache",
                RemoveAllConnectionsLabel = "Alle Verbindungen entfernen",
                RemoveAllConnectionsDescription = "Wendet die Traffic-Lane-Connector-Aktion auf jede unterstützte Kreuzung im aktuellen Spielstand an",
                RemoveAllConnectionsWarning = "Dadurch werden die Spurverbindungen an jeder unterstützten Kreuzung im aktuellen Spielstand überschrieben.",
                RemoveUTurnsLabel = "U-Turns entfernen",
                RemoveUTurnsDescription = "Entfernt U-Turn-Spurverbindungen an jeder unterstützten Kreuzung im aktuellen Spielstand",
                RemoveUTurnsWarning = "Dadurch werden die Spurverbindungen an jeder unterstützten Kreuzung im aktuellen Spielstand überschrieben.",
                RemoveUnsafeConnectionsLabel = "Unsichere Verbindungen entfernen",
                RemoveUnsafeConnectionsDescription = "Entfernt unsichere Spurverbindungen an jeder unterstützten Kreuzung im aktuellen Spielstand",
                RemoveUnsafeConnectionsWarning = "Dadurch werden die Spurverbindungen an jeder unterstützten Kreuzung im aktuellen Spielstand überschrieben.",
                ResetToVanillaLabel = "Auf Vanilla zurücksetzen",
                ResetToVanillaDescription = "Entfernt alle von diesem Mod erstellten benutzerdefinierten Spurverbindungen an jeder unterstützten Kreuzung im aktuellen Spielstand",
                ResetToVanillaWarning = "Dadurch werden alle benutzerdefinierten Spurverbindungs-Überschreibungen im aktuellen Spielstand entfernt.",
                RemoveUnsafeCrosswalksWithVisualRemovalLabel = "Auch unsichtbare Überwege entfernen",
                RemoveUnsafeCrosswalksWithVisualRemovalDescription = "Wenn aktiviert, entfernt das Entfernen von Fußgängerüberwegen auch unsichtbare Fußgängerquerungen, auch auf Autobahnen",
                RemoveAllCrosswalksLabel = "Alle Fußgängerüberwege entfernen",
                RemoveAllCrosswalksDescription = "Entfernt sichtbare Fußgängerüberweg-Markierungen an jeder unterstützten Kreuzung im aktuellen Spielstand",
                RemoveAllCrosswalksWarning = "Dadurch werden die Markierungen der Fußgängerüberwege an jeder unterstützten Kreuzung im aktuellen Spielstand geändert.",
                ApplyAllCrosswalksLabel = "Alle Fußgängerüberwege anwenden",
                ApplyAllCrosswalksDescription = "Wendet sichtbare Fußgängerüberweg-Markierungen an jeder unterstützten Kreuzung im aktuellen Spielstand an",
                ApplyAllCrosswalksWarning = "Dadurch werden die Markierungen der Fußgängerüberwege an jeder unterstützten Kreuzung im aktuellen Spielstand geändert.",
                NewIntersectionsVanillaLabel = "Vanilla",
                NewIntersectionsVanillaDescription = "Neu erstellte Kreuzungen standardmäßig unverändert lassen",
                NewIntersectionsWithoutUTurnsLabel = "Ohne U-Turns",
                NewIntersectionsWithoutUTurnsDescription = "Entfernt U-Turn-Spurverbindungen automatisch von neu erstellten Kreuzungen",
                NewIntersectionsWithoutUnsafeLabel = "Ohne unsichere Verbindungen",
                NewIntersectionsWithoutUnsafeDescription = "Entfernt unsichere Spurverbindungen automatisch von neu erstellten Kreuzungen",
                NewIntersectionsCrosswalksLabel = "Sichtbare Fußgängerüberwege",
                NewIntersectionsCrosswalksDescription = "Lässt sichtbare Fußgängerüberwege an neu erstellten Kreuzungen standardmäßig unverändert",
                NewIntersectionsUnsafeCrosswalksLabel = "Unsichtbare Überwege",
                NewIntersectionsUnsafeCrosswalksDescription = "Wenn sichtbare Fußgängerüberwege standardmäßig deaktiviert sind, unsichtbare Fußgängerquerungen an neu erstellten Kreuzungen beibehalten oder entfernen",
                VersionLabel = "Version",
                VersionDescription = "Aktuelle Mod-Version",
            });
        }
    }

    internal sealed class LocaleES : LocaleBase
    {
        public LocaleES(Setting setting) : base(setting, "es-ES")
        {
        }

        protected override Dictionary<string, string> BuildEntries()
        {
            return LocaleDictionaryBuilder.Build(Setting, new LocaleText
            {
                LanguageDisplayName = "Español",
                SettingsTitle = "Traffic Settings",
                GeneralTab = "General",
                GeneralGroup = "General",
                BulkActionsGroup = "Aplicar a todas las intersecciones",
                CrosswalksGroup = "Pasos de peatones (IN WORK)",
                NewIntersectionsGroup = "Valores predeterminados para nuevas intersecciones",
                AboutGroup = "Acerca de",
                UseGameLanguageLabel = "Usar el idioma del juego",
                UseGameLanguageDescription = "Cuando está activado, el idioma del mod sigue el idioma seleccionado para el juego",
                CurrentLocaleLabel = "Idioma",
                CurrentLocaleDescription = "Establece el idioma utilizado por el mod",
                TranslationCoverageLabel = "Cobertura de traducción",
                TranslationCoverageDescription = "Cobertura actual de traducción para el idioma del mod seleccionado",
                RemoveAllConnectionsLabel = "Eliminar todas las conexiones",
                RemoveAllConnectionsDescription = "Aplica la acción del conector de carriles de Traffic a todas las intersecciones compatibles de la partida actual",
                RemoveAllConnectionsWarning = "Esto sobrescribirá las conexiones de carril en todas las intersecciones compatibles de la partida actual.",
                RemoveUTurnsLabel = "Eliminar giros en U",
                RemoveUTurnsDescription = "Elimina las conexiones de giro en U en todas las intersecciones compatibles de la partida actual",
                RemoveUTurnsWarning = "Esto sobrescribirá las conexiones de carril en todas las intersecciones compatibles de la partida actual.",
                RemoveUnsafeConnectionsLabel = "Eliminar conexiones inseguras",
                RemoveUnsafeConnectionsDescription = "Elimina las conexiones de carril inseguras en todas las intersecciones compatibles de la partida actual",
                RemoveUnsafeConnectionsWarning = "Esto sobrescribirá las conexiones de carril en todas las intersecciones compatibles de la partida actual.",
                ResetToVanillaLabel = "Restablecer a Vanilla",
                ResetToVanillaDescription = "Elimina todas las conexiones de carril personalizadas creadas por este mod en todas las intersecciones compatibles de la partida actual",
                ResetToVanillaWarning = "Esto eliminará todas las sobrescrituras personalizadas de conexiones de carril en la partida actual.",
                RemoveUnsafeCrosswalksWithVisualRemovalLabel = "Eliminar también los cruces invisibles",
                RemoveUnsafeCrosswalksWithVisualRemovalDescription = "Cuando está activado, eliminar los pasos de peatones también elimina los cruces peatonales invisibles, incluidos los de autopista",
                RemoveAllCrosswalksLabel = "Eliminar todos los pasos de peatones",
                RemoveAllCrosswalksDescription = "Elimina las marcas visuales de pasos de peatones en todas las intersecciones compatibles de la partida actual",
                RemoveAllCrosswalksWarning = "Esto cambiará las marcas de pasos de peatones en todas las intersecciones compatibles de la partida actual.",
                ApplyAllCrosswalksLabel = "Aplicar todos los pasos de peatones",
                ApplyAllCrosswalksDescription = "Aplica las marcas visuales de pasos de peatones en todas las intersecciones compatibles de la partida actual",
                ApplyAllCrosswalksWarning = "Esto cambiará las marcas de pasos de peatones en todas las intersecciones compatibles de la partida actual.",
                NewIntersectionsVanillaLabel = "Vanilla",
                NewIntersectionsVanillaDescription = "Deja sin cambios las intersecciones recién creadas de forma predeterminada",
                NewIntersectionsWithoutUTurnsLabel = "Sin giros en U",
                NewIntersectionsWithoutUTurnsDescription = "Elimina automáticamente las conexiones de giro en U de las intersecciones recién creadas",
                NewIntersectionsWithoutUnsafeLabel = "Sin conexiones inseguras",
                NewIntersectionsWithoutUnsafeDescription = "Elimina automáticamente las conexiones de carril inseguras de las intersecciones recién creadas",
                NewIntersectionsCrosswalksLabel = "Pasos de peatones visuales",
                NewIntersectionsCrosswalksDescription = "Deja sin cambios los pasos de peatones visuales en las intersecciones recién creadas",
                NewIntersectionsUnsafeCrosswalksLabel = "Cruces invisibles",
                NewIntersectionsUnsafeCrosswalksDescription = "Cuando los pasos de peatones visuales están desactivados por defecto, conserva o elimina los cruces peatonales invisibles en las nuevas intersecciones",
                VersionLabel = "Versión",
                VersionDescription = "Versión actual del mod",
            });
        }
    }

    internal sealed class LocalePT : LocaleBase
    {
        public LocalePT(Setting setting) : base(setting, "pt-BR")
        {
        }

        protected override Dictionary<string, string> BuildEntries()
        {
            return LocaleDictionaryBuilder.Build(Setting, new LocaleText
            {
                LanguageDisplayName = "Português",
                SettingsTitle = "Traffic Settings",
                GeneralTab = "Geral",
                GeneralGroup = "Geral",
                BulkActionsGroup = "Aplicar a todas as interseções",
                CrosswalksGroup = "Faixas de pedestres (IN WORK)",
                NewIntersectionsGroup = "Padrões para novas interseções",
                AboutGroup = "Sobre",
                UseGameLanguageLabel = "Usar o idioma do jogo",
                UseGameLanguageDescription = "Quando ativado, o idioma do mod segue o idioma selecionado no jogo",
                CurrentLocaleLabel = "Idioma",
                CurrentLocaleDescription = "Define o idioma usado pelo mod",
                TranslationCoverageLabel = "Cobertura da tradução",
                TranslationCoverageDescription = "Cobertura atual da tradução para o idioma selecionado do mod",
                RemoveAllConnectionsLabel = "Remover todas as conexões",
                RemoveAllConnectionsDescription = "Aplica a ação do conector de faixas do Traffic a todas as interseções compatíveis no save atual",
                RemoveAllConnectionsWarning = "Isso substituirá as conexões de faixa em todas as interseções compatíveis no save atual.",
                RemoveUTurnsLabel = "Remover retornos em U",
                RemoveUTurnsDescription = "Remove conexões de retorno em U em todas as interseções compatíveis no save atual",
                RemoveUTurnsWarning = "Isso substituirá as conexões de faixa em todas as interseções compatíveis no save atual.",
                RemoveUnsafeConnectionsLabel = "Remover conexões inseguras",
                RemoveUnsafeConnectionsDescription = "Remove conexões de faixa inseguras em todas as interseções compatíveis no save atual",
                RemoveUnsafeConnectionsWarning = "Isso substituirá as conexões de faixa em todas as interseções compatíveis no save atual.",
                ResetToVanillaLabel = "Redefinir para Vanilla",
                ResetToVanillaDescription = "Remove todas as conexões de faixa personalizadas criadas por este mod em todas as interseções compatíveis no save atual",
                ResetToVanillaWarning = "Isso removerá todas as substituições personalizadas de conexões de faixa no save atual.",
                RemoveUnsafeCrosswalksWithVisualRemovalLabel = "Remover também travessias invisíveis",
                RemoveUnsafeCrosswalksWithVisualRemovalDescription = "Quando ativado, remover as faixas de pedestres também remove travessias invisíveis, inclusive em rodovias",
                RemoveAllCrosswalksLabel = "Remover todas as faixas de pedestres",
                RemoveAllCrosswalksDescription = "Remove as marcações visuais de faixas de pedestres em todas as interseções compatíveis no save atual",
                RemoveAllCrosswalksWarning = "Isso alterará as marcações de faixas de pedestres em todas as interseções compatíveis no save atual.",
                ApplyAllCrosswalksLabel = "Aplicar todas as faixas de pedestres",
                ApplyAllCrosswalksDescription = "Aplica as marcações visuais de faixas de pedestres em todas as interseções compatíveis no save atual",
                ApplyAllCrosswalksWarning = "Isso alterará as marcações de faixas de pedestres em todas as interseções compatíveis no save atual.",
                NewIntersectionsVanillaLabel = "Vanilla",
                NewIntersectionsVanillaDescription = "Mantém as interseções recém-criadas inalteradas por padrão",
                NewIntersectionsWithoutUTurnsLabel = "Sem retornos em U",
                NewIntersectionsWithoutUTurnsDescription = "Remove automaticamente conexões de retorno em U das interseções recém-criadas",
                NewIntersectionsWithoutUnsafeLabel = "Sem conexões inseguras",
                NewIntersectionsWithoutUnsafeDescription = "Remove automaticamente conexões de faixa inseguras das interseções recém-criadas",
                NewIntersectionsCrosswalksLabel = "Faixas visuais",
                NewIntersectionsCrosswalksDescription = "Mantém as faixas de pedestres visuais inalteradas por padrão nas novas interseções",
                NewIntersectionsUnsafeCrosswalksLabel = "Travessias invisíveis",
                NewIntersectionsUnsafeCrosswalksDescription = "Quando as faixas de pedestres visuais estiverem desativadas por padrão, mantém ou remove as travessias invisíveis nas novas interseções",
                VersionLabel = "Versão",
                VersionDescription = "Versão atual do mod",
            });
        }
    }

    internal sealed class LocaleIT : LocaleBase
    {
        public LocaleIT(Setting setting) : base(setting, "it-IT")
        {
        }

        protected override Dictionary<string, string> BuildEntries()
        {
            return LocaleDictionaryBuilder.Build(Setting, new LocaleText
            {
                LanguageDisplayName = "Italiano",
                SettingsTitle = "Traffic Settings",
                GeneralTab = "Generale",
                GeneralGroup = "Generale",
                BulkActionsGroup = "Applica a tutti gli incroci",
                CrosswalksGroup = "Attraversamenti pedonali (IN WORK)",
                NewIntersectionsGroup = "Predefiniti per i nuovi incroci",
                AboutGroup = "Informazioni",
                UseGameLanguageLabel = "Usa la lingua del gioco",
                UseGameLanguageDescription = "Quando attivato, la lingua del mod segue la lingua selezionata nel gioco",
                CurrentLocaleLabel = "Lingua",
                CurrentLocaleDescription = "Imposta la lingua usata dal mod",
                TranslationCoverageLabel = "Copertura traduzione",
                TranslationCoverageDescription = "Copertura di traduzione attuale per la lingua del mod selezionata",
                RemoveAllConnectionsLabel = "Rimuovi tutte le connessioni",
                RemoveAllConnectionsDescription = "Applica l'azione del connettore di corsia di Traffic a ogni incrocio supportato del salvataggio corrente",
                RemoveAllConnectionsWarning = "Questo sovrascriverà le connessioni di corsia in ogni incrocio supportato del salvataggio corrente.",
                RemoveUTurnsLabel = "Rimuovi inversioni a U",
                RemoveUTurnsDescription = "Rimuove le connessioni di inversione a U da ogni incrocio supportato del salvataggio corrente",
                RemoveUTurnsWarning = "Questo sovrascriverà le connessioni di corsia in ogni incrocio supportato del salvataggio corrente.",
                RemoveUnsafeConnectionsLabel = "Rimuovi connessioni non sicure",
                RemoveUnsafeConnectionsDescription = "Rimuove le connessioni di corsia non sicure da ogni incrocio supportato del salvataggio corrente",
                RemoveUnsafeConnectionsWarning = "Questo sovrascriverà le connessioni di corsia in ogni incrocio supportato del salvataggio corrente.",
                ResetToVanillaLabel = "Ripristina Vanilla",
                ResetToVanillaDescription = "Rimuove tutte le connessioni di corsia personalizzate create da questo mod da ogni incrocio supportato del salvataggio corrente",
                ResetToVanillaWarning = "Questo rimuoverà tutte le sovrascritture personalizzate delle connessioni di corsia nel salvataggio corrente.",
                RemoveUnsafeCrosswalksWithVisualRemovalLabel = "Rimuovi anche gli attraversamenti invisibili",
                RemoveUnsafeCrosswalksWithVisualRemovalDescription = "Quando attivato, rimuovere gli attraversamenti pedonali rimuove anche gli attraversamenti invisibili, inclusi quelli autostradali",
                RemoveAllCrosswalksLabel = "Rimuovi tutti gli attraversamenti pedonali",
                RemoveAllCrosswalksDescription = "Rimuove le marcature visive degli attraversamenti pedonali da ogni incrocio supportato del salvataggio corrente",
                RemoveAllCrosswalksWarning = "Questo cambierà le marcature degli attraversamenti pedonali in ogni incrocio supportato del salvataggio corrente.",
                ApplyAllCrosswalksLabel = "Applica tutti gli attraversamenti pedonali",
                ApplyAllCrosswalksDescription = "Applica le marcature visive degli attraversamenti pedonali a ogni incrocio supportato del salvataggio corrente",
                ApplyAllCrosswalksWarning = "Questo cambierà le marcature degli attraversamenti pedonali in ogni incrocio supportato del salvataggio corrente.",
                NewIntersectionsVanillaLabel = "Vanilla",
                NewIntersectionsVanillaDescription = "Lascia invariati per impostazione predefinita i nuovi incroci creati",
                NewIntersectionsWithoutUTurnsLabel = "Senza inversioni a U",
                NewIntersectionsWithoutUTurnsDescription = "Rimuove automaticamente le connessioni di inversione a U dai nuovi incroci creati",
                NewIntersectionsWithoutUnsafeLabel = "Senza connessioni non sicure",
                NewIntersectionsWithoutUnsafeDescription = "Rimuove automaticamente le connessioni di corsia non sicure dai nuovi incroci creati",
                NewIntersectionsCrosswalksLabel = "Attraversamenti visivi",
                NewIntersectionsCrosswalksDescription = "Lascia invariati per impostazione predefinita gli attraversamenti pedonali visivi sui nuovi incroci",
                NewIntersectionsUnsafeCrosswalksLabel = "Attraversamenti invisibili",
                NewIntersectionsUnsafeCrosswalksDescription = "Quando gli attraversamenti pedonali visivi sono disattivati per impostazione predefinita, mantiene o rimuove anche gli attraversamenti invisibili sui nuovi incroci",
                VersionLabel = "Versione",
                VersionDescription = "Versione attuale del mod",
            });
        }
    }

    internal sealed class LocalePL : LocaleBase
    {
        public LocalePL(Setting setting) : base(setting, "pl-PL")
        {
        }

        protected override Dictionary<string, string> BuildEntries()
        {
            return LocaleDictionaryBuilder.Build(Setting, new LocaleText
            {
                LanguageDisplayName = "Polski",
                SettingsTitle = "Traffic Settings",
                GeneralTab = "Ogólne",
                GeneralGroup = "Ogólne",
                BulkActionsGroup = "Zastosuj do wszystkich skrzyżowań",
                CrosswalksGroup = "Przejścia dla pieszych (IN WORK)",
                NewIntersectionsGroup = "Domyślne dla nowych skrzyżowań",
                AboutGroup = "O modzie",
                UseGameLanguageLabel = "Użyj języka gry",
                UseGameLanguageDescription = "Po włączeniu język moda będzie zgodny z językiem wybranym w grze",
                CurrentLocaleLabel = "Język",
                CurrentLocaleDescription = "Ustawia język używany przez mod",
                TranslationCoverageLabel = "Pokrycie tłumaczenia",
                TranslationCoverageDescription = "Aktualne pokrycie tłumaczenia dla wybranego języka moda",
                RemoveAllConnectionsLabel = "Usuń wszystkie połączenia",
                RemoveAllConnectionsDescription = "Stosuje akcję łączenia pasów z Traffic do każdego obsługiwanego skrzyżowania w bieżącym zapisie",
                RemoveAllConnectionsWarning = "To nadpisze połączenia pasów na każdym obsługiwanym skrzyżowaniu w bieżącym zapisie.",
                RemoveUTurnsLabel = "Usuń nawroty",
                RemoveUTurnsDescription = "Usuwa połączenia zawracania na każdym obsługiwanym skrzyżowaniu w bieżącym zapisie",
                RemoveUTurnsWarning = "To nadpisze połączenia pasów na każdym obsługiwanym skrzyżowaniu w bieżącym zapisie.",
                RemoveUnsafeConnectionsLabel = "Usuń niebezpieczne połączenia",
                RemoveUnsafeConnectionsDescription = "Usuwa niebezpieczne połączenia pasów na każdym obsługiwanym skrzyżowaniu w bieżącym zapisie",
                RemoveUnsafeConnectionsWarning = "To nadpisze połączenia pasów na każdym obsługiwanym skrzyżowaniu w bieżącym zapisie.",
                ResetToVanillaLabel = "Przywróć ustawienia domyślne",
                ResetToVanillaDescription = "Usuwa wszystkie niestandardowe połączenia pasów utworzone przez ten mod na każdym obsługiwanym skrzyżowaniu w bieżącym zapisie",
                ResetToVanillaWarning = "To usunie wszystkie niestandardowe nadpisania połączeń pasów w bieżącym zapisie.",
                RemoveUnsafeCrosswalksWithVisualRemovalLabel = "Usuń także niewidoczne przejścia",
                RemoveUnsafeCrosswalksWithVisualRemovalDescription = "Po włączeniu usuwanie przejść dla pieszych usuwa także niewidoczne przejścia, również na autostradach",
                RemoveAllCrosswalksLabel = "Usuń wszystkie przejścia dla pieszych",
                RemoveAllCrosswalksDescription = "Usuwa wizualne oznaczenia przejść dla pieszych na wszystkich obsługiwanych skrzyżowaniach w bieżącym zapisie",
                RemoveAllCrosswalksWarning = "To zmieni oznaczenia przejść dla pieszych na wszystkich obsługiwanych skrzyżowaniach w bieżącym zapisie.",
                ApplyAllCrosswalksLabel = "Zastosuj wszystkie przejścia dla pieszych",
                ApplyAllCrosswalksDescription = "Stosuje wizualne oznaczenia przejść dla pieszych na wszystkich obsługiwanych skrzyżowaniach w bieżącym zapisie",
                ApplyAllCrosswalksWarning = "To zmieni oznaczenia przejść dla pieszych na wszystkich obsługiwanych skrzyżowaniach w bieżącym zapisie.",
                NewIntersectionsVanillaLabel = "Vanilla",
                NewIntersectionsVanillaDescription = "Pozostawia nowo utworzone skrzyżowania bez zmian domyślnie",
                NewIntersectionsWithoutUTurnsLabel = "Bez nawrotów",
                NewIntersectionsWithoutUTurnsDescription = "Automatycznie usuwa połączenia zawracania z nowo utworzonych skrzyżowań",
                NewIntersectionsWithoutUnsafeLabel = "Bez niebezpiecznych połączeń",
                NewIntersectionsWithoutUnsafeDescription = "Automatycznie usuwa niebezpieczne połączenia pasów z nowo utworzonych skrzyżowań",
                NewIntersectionsCrosswalksLabel = "Widoczne przejścia",
                NewIntersectionsCrosswalksDescription = "Domyślnie pozostawia widoczne przejścia dla pieszych bez zmian na nowych skrzyżowaniach",
                NewIntersectionsUnsafeCrosswalksLabel = "Niewidoczne przejścia",
                NewIntersectionsUnsafeCrosswalksDescription = "Gdy widoczne przejścia dla pieszych są domyślnie wyłączone, zachowuje lub usuwa także niewidoczne przejścia na nowych skrzyżowaniach",
                VersionLabel = "Wersja",
                VersionDescription = "Aktualna wersja moda",
            });
        }
    }

    internal sealed class LocaleRU : LocaleBase
    {
        public LocaleRU(Setting setting) : base(setting, "ru-RU")
        {
        }

        protected override Dictionary<string, string> BuildEntries()
        {
            return LocaleDictionaryBuilder.Build(Setting, new LocaleText
            {
                LanguageDisplayName = "Русский",
                SettingsTitle = "Traffic Settings",
                GeneralTab = "Общие",
                GeneralGroup = "Общие",
                BulkActionsGroup = "Применить ко всем перекрёсткам",
                CrosswalksGroup = "Пешеходные переходы (IN WORK)",
                NewIntersectionsGroup = "Параметры по умолчанию для новых перекрёстков",
                AboutGroup = "О моде",
                UseGameLanguageLabel = "Использовать язык игры",
                UseGameLanguageDescription = "Если включено, язык мода будет следовать языку, выбранному в игре",
                CurrentLocaleLabel = "Язык",
                CurrentLocaleDescription = "Задаёт язык, используемый модом",
                TranslationCoverageLabel = "Покрытие перевода",
                TranslationCoverageDescription = "Текущее покрытие перевода для выбранного языка мода",
                RemoveAllConnectionsLabel = "Удалить все соединения",
                RemoveAllConnectionsDescription = "Применяет действие коннектора полос Traffic ко всем поддерживаемым перекрёсткам в текущем сохранении",
                RemoveAllConnectionsWarning = "Это перезапишет соединения полос на всех поддерживаемых перекрёстках в текущем сохранении.",
                RemoveUTurnsLabel = "Удалить развороты",
                RemoveUTurnsDescription = "Удаляет соединения разворота на всех поддерживаемых перекрёстках в текущем сохранении",
                RemoveUTurnsWarning = "Это перезапишет соединения полос на всех поддерживаемых перекрёстках в текущем сохранении.",
                RemoveUnsafeConnectionsLabel = "Удалить небезопасные соединения",
                RemoveUnsafeConnectionsDescription = "Удаляет небезопасные соединения полос на всех поддерживаемых перекрёстках в текущем сохранении",
                RemoveUnsafeConnectionsWarning = "Это перезапишет соединения полос на всех поддерживаемых перекрёстках в текущем сохранении.",
                ResetToVanillaLabel = "Сбросить к стандартным",
                ResetToVanillaDescription = "Удаляет все пользовательские соединения полос, созданные этим модом, на всех поддерживаемых перекрёстках в текущем сохранении",
                ResetToVanillaWarning = "Это удалит все пользовательские переопределения соединений полос в текущем сохранении.",
                RemoveUnsafeCrosswalksWithVisualRemovalLabel = "Также удалить невидимые переходы",
                RemoveUnsafeCrosswalksWithVisualRemovalDescription = "Если включено, удаление пешеходных переходов также удаляет невидимые переходы, включая переходы на автомагистралях",
                RemoveAllCrosswalksLabel = "Удалить все пешеходные переходы",
                RemoveAllCrosswalksDescription = "Удаляет визуальную разметку пешеходных переходов на всех поддерживаемых перекрёстках в текущем сохранении",
                RemoveAllCrosswalksWarning = "Это изменит разметку пешеходных переходов на всех поддерживаемых перекрёстках в текущем сохранении.",
                ApplyAllCrosswalksLabel = "Применить все пешеходные переходы",
                ApplyAllCrosswalksDescription = "Применяет визуальную разметку пешеходных переходов на всех поддерживаемых перекрёстках в текущем сохранении",
                ApplyAllCrosswalksWarning = "Это изменит разметку пешеходных переходов на всех поддерживаемых перекрёстках в текущем сохранении.",
                NewIntersectionsVanillaLabel = "Vanilla",
                NewIntersectionsVanillaDescription = "Оставляет новые перекрёстки без изменений по умолчанию",
                NewIntersectionsWithoutUTurnsLabel = "Без разворотов",
                NewIntersectionsWithoutUTurnsDescription = "Автоматически удаляет соединения разворота у новых перекрёстков",
                NewIntersectionsWithoutUnsafeLabel = "Без небезопасных соединений",
                NewIntersectionsWithoutUnsafeDescription = "Автоматически удаляет небезопасные соединения полос у новых перекрёстков",
                NewIntersectionsCrosswalksLabel = "Видимые переходы",
                NewIntersectionsCrosswalksDescription = "По умолчанию оставляет видимые пешеходные переходы на новых перекрёстках без изменений",
                NewIntersectionsUnsafeCrosswalksLabel = "Невидимые переходы",
                NewIntersectionsUnsafeCrosswalksDescription = "Когда видимые пешеходные переходы по умолчанию отключены, сохраняет или удаляет также невидимые переходы на новых перекрёстках",
                VersionLabel = "Версия",
                VersionDescription = "Текущая версия мода",
            });
        }
    }

    internal sealed class LocaleZH : LocaleBase
    {
        public LocaleZH(Setting setting) : base(setting, "zh-HANS")
        {
        }

        protected override Dictionary<string, string> BuildEntries()
        {
            return LocaleDictionaryBuilder.Build(Setting, new LocaleText
            {
                LanguageDisplayName = "中文",
                SettingsTitle = "Traffic Settings",
                GeneralTab = "常规",
                GeneralGroup = "常规",
                BulkActionsGroup = "应用于所有路口",
                CrosswalksGroup = "人行横道 (IN WORK)",
                NewIntersectionsGroup = "新路口默认设置",
                AboutGroup = "关于",
                UseGameLanguageLabel = "使用游戏语言",
                UseGameLanguageDescription = "启用后，模组语言将跟随游戏所选语言",
                CurrentLocaleLabel = "语言",
                CurrentLocaleDescription = "设置模组使用的语言",
                TranslationCoverageLabel = "翻译完成度",
                TranslationCoverageDescription = "当前所选模组语言的翻译完成度",
                RemoveAllConnectionsLabel = "删除所有连接",
                RemoveAllConnectionsDescription = "将 Traffic 的车道连接器操作应用到当前存档中所有受支持的路口",
                RemoveAllConnectionsWarning = "这会覆盖当前存档中所有受支持路口的车道连接。",
                RemoveUTurnsLabel = "删除掉头",
                RemoveUTurnsDescription = "删除当前存档中所有受支持路口的掉头连接",
                RemoveUTurnsWarning = "这会覆盖当前存档中所有受支持路口的车道连接。",
                RemoveUnsafeConnectionsLabel = "删除不安全连接",
                RemoveUnsafeConnectionsDescription = "删除当前存档中所有受支持路口的不安全车道连接",
                RemoveUnsafeConnectionsWarning = "这会覆盖当前存档中所有受支持路口的车道连接。",
                ResetToVanillaLabel = "重置为原版",
                ResetToVanillaDescription = "删除当前存档中所有受支持路口由此模组创建的自定义车道连接",
                ResetToVanillaWarning = "这会移除当前存档中的所有自定义车道连接覆盖。",
                RemoveUnsafeCrosswalksWithVisualRemovalLabel = "同时移除不可见过街点",
                RemoveUnsafeCrosswalksWithVisualRemovalDescription = "启用后，删除人行横道时也会删除不可见的行人过街点，包括高速公路上的过街点",
                RemoveAllCrosswalksLabel = "移除所有人行横道",
                RemoveAllCrosswalksDescription = "移除当前存档中所有受支持路口的人行横道可视标记",
                RemoveAllCrosswalksWarning = "这会更改当前存档中所有受支持路口的人行横道标记。",
                ApplyAllCrosswalksLabel = "应用所有人行横道",
                ApplyAllCrosswalksDescription = "为当前存档中所有受支持路口应用人行横道可视标记",
                ApplyAllCrosswalksWarning = "这会更改当前存档中所有受支持路口的人行横道标记。",
                NewIntersectionsVanillaLabel = "原版",
                NewIntersectionsVanillaDescription = "默认保持新建路口不变",
                NewIntersectionsWithoutUTurnsLabel = "禁用掉头",
                NewIntersectionsWithoutUTurnsDescription = "自动删除新建路口的掉头连接",
                NewIntersectionsWithoutUnsafeLabel = "禁用不安全连接",
                NewIntersectionsWithoutUnsafeDescription = "自动删除新建路口的不安全车道连接",
                NewIntersectionsCrosswalksLabel = "可视人行横道",
                NewIntersectionsCrosswalksDescription = "默认保持新建路口的人行横道可视标记不变",
                NewIntersectionsUnsafeCrosswalksLabel = "不可见过街点",
                NewIntersectionsUnsafeCrosswalksDescription = "当默认禁用可视人行横道时，保留或移除新建路口上的不可见行人过街点",
                VersionLabel = "版本",
                VersionDescription = "当前模组版本",
            });
        }
    }

    internal sealed class LocaleKO : LocaleBase
    {
        public LocaleKO(Setting setting) : base(setting, "ko-KR")
        {
        }

        protected override Dictionary<string, string> BuildEntries()
        {
            return LocaleDictionaryBuilder.Build(Setting, new LocaleText
            {
                LanguageDisplayName = "한국어",
                SettingsTitle = "Traffic Settings",
                GeneralTab = "일반",
                GeneralGroup = "일반",
                BulkActionsGroup = "모든 교차로에 적용",
                CrosswalksGroup = "횡단보도 (IN WORK)",
                NewIntersectionsGroup = "새 교차로 기본 설정",
                AboutGroup = "정보",
                UseGameLanguageLabel = "게임 언어 사용",
                UseGameLanguageDescription = "활성화하면 모드 언어가 게임에서 선택한 언어를 따릅니다",
                CurrentLocaleLabel = "언어",
                CurrentLocaleDescription = "모드에서 사용할 언어를 설정합니다",
                TranslationCoverageLabel = "번역 완성도",
                TranslationCoverageDescription = "선택한 모드 언어의 현재 번역 완성도입니다",
                RemoveAllConnectionsLabel = "모든 연결 제거",
                RemoveAllConnectionsDescription = "현재 저장에서 지원되는 모든 교차로에 Traffic 차선 연결기 작업을 적용합니다",
                RemoveAllConnectionsWarning = "현재 저장의 모든 지원 교차로의 차선 연결을 덮어씁니다.",
                RemoveUTurnsLabel = "유턴 제거",
                RemoveUTurnsDescription = "현재 저장의 모든 지원 교차로에서 유턴 차선 연결을 제거합니다",
                RemoveUTurnsWarning = "현재 저장의 모든 지원 교차로의 차선 연결을 덮어씁니다.",
                RemoveUnsafeConnectionsLabel = "위험 연결 제거",
                RemoveUnsafeConnectionsDescription = "현재 저장의 모든 지원 교차로에서 위험한 차선 연결을 제거합니다",
                RemoveUnsafeConnectionsWarning = "현재 저장의 모든 지원 교차로의 차선 연결을 덮어씁니다.",
                ResetToVanillaLabel = "바닐라로 재설정",
                ResetToVanillaDescription = "현재 저장의 모든 지원 교차로에서 이 모드가 만든 사용자 지정 차선 연결을 제거합니다",
                ResetToVanillaWarning = "현재 저장의 모든 사용자 지정 차선 연결 덮어쓰기를 제거합니다.",
                RemoveUnsafeCrosswalksWithVisualRemovalLabel = "보이지 않는 횡단도 함께 제거",
                RemoveUnsafeCrosswalksWithVisualRemovalDescription = "활성화하면 횡단보도를 제거할 때 고속도로를 포함한 보이지 않는 보행자 횡단도 함께 제거합니다",
                RemoveAllCrosswalksLabel = "모든 횡단보도 제거",
                RemoveAllCrosswalksDescription = "현재 저장의 모든 지원 교차로에서 횡단보도 시각 표시를 제거합니다",
                RemoveAllCrosswalksWarning = "현재 저장의 모든 지원 교차로의 횡단보도 표시가 변경됩니다.",
                ApplyAllCrosswalksLabel = "모든 횡단보도 적용",
                ApplyAllCrosswalksDescription = "현재 저장의 모든 지원 교차로에 횡단보도 시각 표시를 적용합니다",
                ApplyAllCrosswalksWarning = "현재 저장의 모든 지원 교차로의 횡단보도 표시가 변경됩니다.",
                NewIntersectionsVanillaLabel = "바닐라",
                NewIntersectionsVanillaDescription = "새로 생성된 교차로를 기본적으로 변경하지 않습니다",
                NewIntersectionsWithoutUTurnsLabel = "유턴 없음",
                NewIntersectionsWithoutUTurnsDescription = "새로 생성된 교차로의 유턴 차선 연결을 자동으로 제거합니다",
                NewIntersectionsWithoutUnsafeLabel = "위험 연결 없음",
                NewIntersectionsWithoutUnsafeDescription = "새로 생성된 교차로의 위험한 차선 연결을 자동으로 제거합니다",
                NewIntersectionsCrosswalksLabel = "시각적 횡단보도",
                NewIntersectionsCrosswalksDescription = "새로 생성된 교차로에서 시각적 횡단보도를 기본적으로 변경하지 않습니다",
                NewIntersectionsUnsafeCrosswalksLabel = "보이지 않는 횡단",
                NewIntersectionsUnsafeCrosswalksDescription = "시각적 횡단보도가 기본적으로 비활성화된 경우 새 교차로의 보이지 않는 보행자 횡단을 유지하거나 제거합니다",
                VersionLabel = "버전",
                VersionDescription = "현재 모드 버전",
            });
        }
    }

    internal sealed class LocaleJA : LocaleBase
    {
        public LocaleJA(Setting setting) : base(setting, "ja-JP")
        {
        }

        protected override Dictionary<string, string> BuildEntries()
        {
            return LocaleDictionaryBuilder.Build(Setting, new LocaleText
            {
                LanguageDisplayName = "日本語",
                SettingsTitle = "Traffic Settings",
                GeneralTab = "一般",
                GeneralGroup = "一般",
                BulkActionsGroup = "すべての交差点に適用",
                CrosswalksGroup = "横断歩道 (IN WORK)",
                NewIntersectionsGroup = "新しい交差点の既定値",
                AboutGroup = "情報",
                UseGameLanguageLabel = "ゲームの言語を使用",
                UseGameLanguageDescription = "有効にすると、MOD の言語はゲームで選択した言語に従います",
                CurrentLocaleLabel = "言語",
                CurrentLocaleDescription = "MOD で使用する言語を設定します",
                TranslationCoverageLabel = "翻訳率",
                TranslationCoverageDescription = "選択した MOD 言語の現在の翻訳率です",
                RemoveAllConnectionsLabel = "すべての接続を削除",
                RemoveAllConnectionsDescription = "現在のセーブ内の対応しているすべての交差点に Traffic のレーン接続アクションを適用します",
                RemoveAllConnectionsWarning = "現在のセーブ内の対応しているすべての交差点のレーン接続が上書きされます。",
                RemoveUTurnsLabel = "Uターンを削除",
                RemoveUTurnsDescription = "現在のセーブ内の対応しているすべての交差点から U ターン接続を削除します",
                RemoveUTurnsWarning = "現在のセーブ内の対応しているすべての交差点のレーン接続が上書きされます。",
                RemoveUnsafeConnectionsLabel = "危険な接続を削除",
                RemoveUnsafeConnectionsDescription = "現在のセーブ内の対応しているすべての交差点から危険なレーン接続を削除します",
                RemoveUnsafeConnectionsWarning = "現在のセーブ内の対応しているすべての交差点のレーン接続が上書きされます。",
                ResetToVanillaLabel = "バニラにリセット",
                ResetToVanillaDescription = "現在のセーブ内の対応しているすべての交差点から、この MOD が作成したカスタム レーン接続を削除します",
                ResetToVanillaWarning = "現在のセーブ内のすべてのカスタム レーン接続上書きが削除されます。",
                RemoveUnsafeCrosswalksWithVisualRemovalLabel = "見えない横断も削除",
                RemoveUnsafeCrosswalksWithVisualRemovalDescription = "有効にすると、横断歩道を削除する際に高速道路を含む見えない歩行者横断も削除します",
                RemoveAllCrosswalksLabel = "すべての横断歩道を削除",
                RemoveAllCrosswalksDescription = "現在のセーブ内の対応しているすべての交差点から横断歩道の視覚表示を削除します",
                RemoveAllCrosswalksWarning = "現在のセーブ内の対応しているすべての交差点の横断歩道表示が変更されます。",
                ApplyAllCrosswalksLabel = "すべての横断歩道を適用",
                ApplyAllCrosswalksDescription = "現在のセーブ内の対応しているすべての交差点に横断歩道の視覚表示を適用します",
                ApplyAllCrosswalksWarning = "現在のセーブ内の対応しているすべての交差点の横断歩道表示が変更されます。",
                NewIntersectionsVanillaLabel = "バニラ",
                NewIntersectionsVanillaDescription = "新しく作成された交差点を既定で変更しません",
                NewIntersectionsWithoutUTurnsLabel = "Uターンなし",
                NewIntersectionsWithoutUTurnsDescription = "新しく作成された交差点から U ターン接続を自動的に削除します",
                NewIntersectionsWithoutUnsafeLabel = "危険な接続なし",
                NewIntersectionsWithoutUnsafeDescription = "新しく作成された交差点から危険なレーン接続を自動的に削除します",
                NewIntersectionsCrosswalksLabel = "視覚的な横断歩道",
                NewIntersectionsCrosswalksDescription = "新しく作成された交差点で視覚的な横断歩道を既定で変更しません",
                NewIntersectionsUnsafeCrosswalksLabel = "見えない横断",
                NewIntersectionsUnsafeCrosswalksDescription = "視覚的な横断歩道が既定で無効な場合、新しい交差点の見えない歩行者横断を保持または削除します",
                VersionLabel = "バージョン",
                VersionDescription = "現在の MOD バージョン",
            });
        }
    }
}
