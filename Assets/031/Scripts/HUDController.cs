using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game031
{
    public sealed class HUDController : MonoBehaviour
    {
        [SerializeField] private TMP_Text scoreCherryLabel;
        [SerializeField] private TMP_Text scoreHeartLabel;
        [SerializeField] private TMP_Text scoreKillLabel;
        [SerializeField] private TMP_Text timerLabel;
        [SerializeField] private Image[] keysTab;

        internal void SetScore(int value) => scoreCherryLabel.text = value.ToString();
        internal void SetHealth(int value) => scoreHeartLabel.text = value.ToString();
        internal void SetKills(int value) => scoreKillLabel.text = value.ToString();
        internal void SetTime(int seconds) => timerLabel.text = $"{seconds / 60:00}:{seconds % 60:00}";

        internal void ResetKeys()
        {
            foreach (Image key in keysTab)
                key.color = Color.grey;
        }

        internal void ShowKey(int index, Color color)
        {
            if (index < keysTab.Length)
                keysTab[index].color = color;
        }
    }
}
