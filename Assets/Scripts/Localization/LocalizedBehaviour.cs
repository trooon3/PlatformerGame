using GameLogic;
using UnityEngine;

namespace Controller
{
    public abstract class LocalizedBehaviour : MonoBehaviour
    {
        protected virtual void OnEnable()
        {
            LocalizationManager.OnLanguageChanged += OnLanguageChanged;
            OnLanguageChanged(LocalizationManager.CurrentLanguage);
        }

        protected virtual void OnDisable()
        {
            LocalizationManager.OnLanguageChanged -= OnLanguageChanged;
        }

        private void OnLanguageChanged(GameLanguage language)
        {
            ApplyLanguage(language);
        }

        protected abstract void ApplyLanguage(GameLanguage language);
    }
}