using Pitfall.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Pitfall.UI
{
    /// <summary>Hauptmenü: verdrahtet die Buttons zur Laufzeit mit dem <see cref="SceneNavigator"/>.</summary>
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private Button playButton;
        [SerializeField] private Button controlsButton;
        [SerializeField] private Button quitButton;

        private void Start()
        {
            if (playButton != null)
                playButton.onClick.AddListener(() => SceneNavigator.Load(SceneNavigator.Level1));
            if (controlsButton != null)
                controlsButton.onClick.AddListener(() => SceneNavigator.Load(SceneNavigator.Controls));
            if (quitButton != null)
                quitButton.onClick.AddListener(SceneNavigator.Quit);
        }
    }
}
