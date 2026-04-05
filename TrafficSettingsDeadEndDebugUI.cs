using UnityEngine;

namespace Traffic_Settings
{
    internal sealed class TrafficSettingsDeadEndDebugUI : MonoBehaviour
    {
        private GUIStyle m_Style;

        private void Start()
        {
            m_Style = new GUIStyle
            {
                fontSize = 22,
                alignment = TextAnchor.UpperLeft,
                wordWrap = false,
            };
            m_Style.normal.textColor = Color.white;
        }

        private void OnGUI()
        {
            if (m_Style == null)
            {
                return;
            }

            GUI.Label(
                new Rect(15f, 15f, 1200f, 420f),
                TrafficSettingsDeadEndDebugState.DisplayText,
                m_Style);
        }
    }
}
