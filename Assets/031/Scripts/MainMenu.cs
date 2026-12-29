// Batorski, Budziński
using UnityEngine;

namespace Game031
{
    public class MainMenu : MonoBehaviour
    {
        public void OnLevel1ButtonPressed() => SceneTravel.Load("Start", resetSession: true);

        public void OnExitToDesktopButtonPressed()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
            Application.Quit();
        }
    }
}
