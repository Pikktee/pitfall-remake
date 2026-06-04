using Pitfall.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Pitfall.UI
{
    /// <summary>
    /// Buttons eines End-Screens (Game-Over/Win): Neuversuch (aktuelle Szene neu
    /// laden) und zurück zum Hauptmenü. Verdrahtet sich selbst zur Laufzeit, sobald
    /// das Panel zum ersten Mal aktiv wird.
    /// </summary>
    public class MenuButtons : MonoBehaviour
    {
        [SerializeField] private Button restartButton;
        [SerializeField] private Button menuButton;

        private void Start()
        {
            if (restartButton != null)
                restartButton.onClick.AddListener(SceneNavigator.Restart);
            if (menuButton != null)
                menuButton.onClick.AddListener(() => SceneNavigator.Load(SceneNavigator.MainMenu));
        }
    }
}
