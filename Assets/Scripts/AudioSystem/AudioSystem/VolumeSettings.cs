using System;
using AudioSystem;
using UnityEngine;
using UnityEngine.UI;

namespace Foxberry
{
    public sealed class VolumeSettings : MonoBehaviour
    {
        private const string MusicPrefsKey = "MusicVolume";
        private const string SFXPrefsKey = "SFXVolume";
        private const float DefaultVolume = 0.8f;

        [SerializeField] private AudioController _audioController;
        [SerializeField] private Slider _musicSlider;
        [SerializeField] private Slider _sfxSlider;

        public static event Action<float> MusicVolumeChanged;

        public static event Action<float> SFXVolumeChanged;

        private void Start()
        {
            if (_audioController == null)
            {
                _audioController = FindObjectOfType<AudioController>();
            }

            InitializeSliders();
            LoadSavedVolumes();
        }

        private void OnDestroy()
        {
            if (_musicSlider != null)
            {
                _musicSlider.onValueChanged.RemoveListener(SetMusicVolume);
            }

            if (_sfxSlider != null)
            {
                _sfxSlider.onValueChanged.RemoveListener(SetSFXVolume);
            }
        }

        private void InitializeSliders()
        {
            if (_musicSlider != null)
            {
                _musicSlider.minValue = 0f;
                _musicSlider.maxValue = 1f;
                _musicSlider.onValueChanged.AddListener(SetMusicVolume);
            }

            if (_sfxSlider != null)
            {
                _sfxSlider.minValue = 0f;
                _sfxSlider.maxValue = 1f;
                _sfxSlider.onValueChanged.AddListener(SetSFXVolume);
            }
        }

        private void LoadSavedVolumes()
        {
            float musicVol = PlayerPrefs.GetFloat(MusicPrefsKey, DefaultVolume);
            float sfxVol = PlayerPrefs.GetFloat(SFXPrefsKey, DefaultVolume);

            if (_musicSlider != null)
                _musicSlider.value = musicVol;
            if (_sfxSlider != null)
                _sfxSlider.value = sfxVol;

            SetMusicVolume(musicVol);
            SetSFXVolume(sfxVol);
        }

        private void SetMusicVolume(float volume)
        {
            PlayerPrefs.SetFloat(MusicPrefsKey, volume);
            PlayerPrefs.Save();

            if (_audioController != null)
            {
                _audioController.SetMusicVolume(volume);
            }

            MusicVolumeChanged?.Invoke(volume);
        }

        private void SetSFXVolume(float volume)
        {
            PlayerPrefs.SetFloat(SFXPrefsKey, volume);

            if (_audioController != null)
            {
                _audioController.SetSoundEffectsVolume(volume);
            }

            SFXVolumeChanged?.Invoke(volume);
        }
    }
}
