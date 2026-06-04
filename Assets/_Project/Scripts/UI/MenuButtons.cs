using Pitfall.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Pitfall.UI
{
    /// <summary>
    /// Buttons eines End-Screens (Game-Over/Win). Je nach Bildschirm werden nur die
    /// vorhandenen verdrahtet: Neuversuch (aktuelle Szene neu laden), Weiter
    /// (nächstes Level – nur auf dem Win-Screen) und zurück zum Hauptmenü.
    /// Verdrahtet sich selbst zur Laufzeit beim ersten Aktivwerden.
    /// </summary>
    public class MenuButtons : MonoBehaviour
    {
        [SerializeField] private Button restartButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button menuButton;

        private void Start()
        {
            if (restartButton != null)
                restartButton.onClick.AddListener(SceneNavigator.Restart);
            if (nextButton != null)
                nextButton.onClick.AddListener(SceneNavigator.LoadNextLevel);
            if (menuButton != null)
                menuButton.onClick.AddListener(() => SceneNavigator.Load(SceneNavigator.MainMenu));
        }
    }
}
