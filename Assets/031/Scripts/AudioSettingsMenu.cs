using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game031
{
    public sealed class AudioSettingsMenu : MonoBehaviour
    {
        internal const string MusicKey = "Audio.Music";
        internal const string EffectsKey = "Audio.SFX";

        [SerializeField] GameObject menu, settings;
        [SerializeField] Button open, back;
        [SerializeField] Slider music, effects;
        [SerializeField] TMP_Text musicValue, effectsValue;
        internal static AudioSettingsMenu Active { get; private set; }

        void Awake()
        {
            open.onClick.AddListener(Open);
            back.onClick.AddListener(Close);
            music.onValueChanged.AddListener(SetMusic);
            effects.onValueChanged.AddListener(SetEffects);
        }

        void Open()
        {
            var game = GameManager.instance;
            music.SetValueWithoutNotify(game.Music.UserVolume * 100);
            effects.SetValueWithoutNotify(game.globalSFXVolume * 100);
            musicValue.text = $"{music.value:0}%";
            effectsValue.text = $"{effects.value:0}%";
            Active = this;
            menu.SetActive(false);
            settings.SetActive(true);
            music.Select();
        }

        void SetMusic(float percent)
        {
            musicValue.text = $"{percent:0}%";
            GameManager.instance.Music.SetUserVolume(percent / 100f);
            PlayerPrefs.SetFloat(MusicKey, percent / 100f);
        }

        void SetEffects(float percent)
        {
            effectsValue.text = $"{percent:0}%";
            GameManager.instance.globalSFXVolume = percent / 100f;
            PlayerPrefs.SetFloat(EffectsKey, percent / 100f);
        }

        internal void Close()
        {
            Active = null;
            PlayerPrefs.Save();
            settings.SetActive(false);
            menu.SetActive(true);
            if (isActiveAndEnabled) open.Select();
        }

        void OnDisable()
        {
            if (Active == this) Close();
        }

        void Update()
        {
            if (Active == this && EventSystem.current && !EventSystem.current.currentSelectedGameObject &&
                (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow)))
                music.Select();
        }
    }
}
