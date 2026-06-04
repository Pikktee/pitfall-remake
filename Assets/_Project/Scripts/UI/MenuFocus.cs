using UnityEngine;
using UnityEngine.EventSystems;

namespace Pitfall.UI
{
    /// <summary>
    /// Setzt beim Aktivieren einen Standard-Auswahlpunkt im <see cref="EventSystem"/>,
    /// damit Menüs sofort per Tastatur/Gamepad bedienbar sind (Pfeile/Stick
    /// navigieren, Enter/A bestätigt). Greift auch für End-Screen-Panels, die erst
    /// zur Laufzeit per <c>SetActive(true)</c> erscheinen.
    /// </summary>
    public class MenuFocus : MonoBehaviour
    {
        [SerializeField] private GameObject firstSelected;

        private void OnEnable()
        {
            // Erst nach dem aktuellen Frame setzen: bei Szenenstart/Aktivierung ist
            // das EventSystem evtl. noch nicht initialisiert.
            Invoke(nameof(SelectNow), 0f);
        }

        private void SelectNow()
        {
            if (firstSelected == null || EventSystem.current == null)
                return;
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(firstSelected);
        }

#if UNITY_EDITOR
        public void EditorSetTarget(GameObject target) => firstSelected = target;
#endif
    }
}
