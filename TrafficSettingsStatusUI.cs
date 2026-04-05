using System;
using System.Reflection;
using System.Threading.Tasks;
using Game;
using Game.SceneFlow;
using Game.UI;
using Game.UI.Localization;
using Game.UI.Menu;
using Unity.Entities;
using UnityEngine;

namespace Traffic_Settings
{
    internal enum TrafficSettingsStatusKind
    {
        None = 0,
        Busy = 1,
        Success = 2,
        Warning = 3,
        Error = 4,
    }

    internal static class TrafficSettingsStatusState
    {
        private static int s_StateVersion;
        private static TrafficSettingsStatusKind s_Kind;
        private static string s_Message = string.Empty;

        public static int StateVersion => s_StateVersion;
        public static TrafficSettingsStatusKind Kind => s_Kind;
        public static string Message => s_Message ?? string.Empty;
        public static bool IsBusy => s_Kind == TrafficSettingsStatusKind.Busy;

        public static void ShowBusy(string message)
        {
            SetState(TrafficSettingsStatusKind.Busy, message);
        }

        public static void ShowResult(TrafficSettingsStatusKind kind, string message)
        {
            if (kind == TrafficSettingsStatusKind.None || kind == TrafficSettingsStatusKind.Busy)
            {
                kind = TrafficSettingsStatusKind.Success;
            }

            SetState(kind, message);
        }

        public static void Clear()
        {
            SetState(TrafficSettingsStatusKind.None, string.Empty);
        }

        private static void SetState(TrafficSettingsStatusKind kind, string message)
        {
            string normalizedMessage = message ?? string.Empty;
            if (s_Kind == kind && s_Message == normalizedMessage)
            {
                return;
            }

            s_Kind = kind;
            s_Message = normalizedMessage;
            s_StateVersion++;
        }
    }

    internal sealed class TrafficSettingsStatusUI : MonoBehaviour
    {
        private static readonly MethodInfo s_QuickSaveMethod = typeof(MenuUISystem).GetMethod("QuickSave", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        private static readonly MethodInfo s_SafeQuickSaveMethod = typeof(MenuUISystem).GetMethod("SafeQuickSave", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        private static readonly MethodInfo s_ExitToMainMenuMethod = typeof(MenuUISystem).GetMethod("ExitToMainMenu", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        private const int ContinueButtonIndex = 0;
        private int m_LastSeenStateVersion = -1;
        private bool m_BusyDialogOpen;
        private bool m_ResultDialogOpen;
        private bool m_ReopenBusyDialog;
        private bool m_SaveAndQuitInProgress;

        private void Update()
        {
            if (m_ReopenBusyDialog && TrafficSettingsStatusState.IsBusy && !m_BusyDialogOpen && !m_ResultDialogOpen)
            {
                m_ReopenBusyDialog = false;
                ShowBusyDialog();
                return;
            }

            int stateVersion = TrafficSettingsStatusState.StateVersion;
            if (stateVersion == m_LastSeenStateVersion)
            {
                return;
            }

            m_LastSeenStateVersion = stateVersion;

            if (TrafficSettingsStatusState.Kind == TrafficSettingsStatusKind.None)
            {
                m_ReopenBusyDialog = false;
                return;
            }

            if (TrafficSettingsStatusState.IsBusy)
            {
                if (!m_BusyDialogOpen && !m_ResultDialogOpen)
                {
                    ShowBusyDialog();
                }

                return;
            }

            if (!m_ResultDialogOpen && !m_BusyDialogOpen)
            {
                ShowResultDialog();
            }
        }

        private void ShowBusyDialog()
        {
            if (!TryGetAppBindings(out AppBindings appBindings))
            {
                return;
            }

            m_BusyDialogOpen = true;
            ConfirmationDialog dialog = new(
                "Traffic Settings",
                TrafficSettingsStatusState.Message,
                "Continue",
                "Save & Quit");
            appBindings.ShowConfirmationDialog(dialog, OnBusyDialogClosed);
        }

        private void OnBusyDialogClosed(int buttonIndex)
        {
            m_BusyDialogOpen = false;

            if (buttonIndex != ContinueButtonIndex)
            {
                StartSaveAndQuit();
                return;
            }

            if (TrafficSettingsStatusState.IsBusy)
            {
                m_ReopenBusyDialog = true;
                return;
            }

            if (TrafficSettingsStatusState.Kind != TrafficSettingsStatusKind.None)
            {
                ShowResultDialog();
                return;
            }

            TrafficSettingsStatusState.Clear();
        }

        private void ShowResultDialog()
        {
            if (!TryGetAppBindings(out AppBindings appBindings))
            {
                return;
            }

            m_ResultDialogOpen = true;
            MessageDialog dialog = new(
                GetResultTitle(TrafficSettingsStatusState.Kind),
                BuildResultMessage(),
                LocalizedString.Id("Common.ERROR_ACTION[Continue]"));
            appBindings.ShowMessageDialog(dialog, _ =>
            {
                m_ResultDialogOpen = false;
                TrafficSettingsStatusState.Clear();
            });
        }

        private async void StartSaveAndQuit()
        {
            if (m_SaveAndQuitInProgress)
            {
                return;
            }

            m_SaveAndQuitInProgress = true;
            try
            {
                World world = World.DefaultGameObjectInjectionWorld;
                MenuUISystem menuUiSystem = world?.GetExistingSystemManaged<MenuUISystem>();
                if (menuUiSystem == null)
                {
                    TrafficSettingsStatusState.ShowResult(TrafficSettingsStatusKind.Error, "Traffic Settings could not access the save system.");
                    return;
                }

                if (s_QuickSaveMethod != null)
                {
                    if (s_QuickSaveMethod.Invoke(menuUiSystem, null) is Task task)
                    {
                        await task;
                    }
                }
                else
                {
                    s_SafeQuickSaveMethod?.Invoke(menuUiSystem, null);
                }

                s_ExitToMainMenuMethod?.Invoke(menuUiSystem, null);
            }
            catch (Exception ex)
            {
                TrafficSettingsStatusState.ShowResult(TrafficSettingsStatusKind.Error, $"Traffic Settings could not save and quit.\n{ex.GetType().Name}: {ex.Message}");
            }
            finally
            {
                m_SaveAndQuitInProgress = false;
            }
        }

        private static string BuildResultMessage()
        {
            if (TrafficSettingsStatusState.Kind != TrafficSettingsStatusKind.Error)
            {
                return TrafficSettingsStatusState.Message;
            }

            if (TrafficSettingsStatusState.Message.IndexOf("espur04", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return TrafficSettingsStatusState.Message;
            }

            return $"{TrafficSettingsStatusState.Message}\n\nPlease report this problem to: espur04 (Discord)";
        }

        private static string GetResultTitle(TrafficSettingsStatusKind kind)
        {
            return kind switch
            {
                TrafficSettingsStatusKind.Warning => "Traffic Settings Warning",
                TrafficSettingsStatusKind.Error => "Traffic Settings Error",
                _ => "Traffic Settings",
            };
        }

        private static bool TryGetAppBindings(out AppBindings appBindings)
        {
            appBindings = GameManager.instance?.userInterface?.appBindings;
            return appBindings != null;
        }
    }
}
