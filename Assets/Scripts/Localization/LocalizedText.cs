using GameLogic;
using TMPro;
using UnityEngine;

namespace Controller
{
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LocalizedText : LocalizedBehaviour
    {
        [TextArea(2, 5)]
        [SerializeField]
        private string _russianText;

        [TextArea(2, 5)]
        [SerializeField]
        private string _englishText;

        [TextArea(2, 5)]
        [SerializeField]
        private string _turkishText;

        private TMP_Text _textComponent;

        private void Awake()
        {
            _textComponent = GetComponent<TMP_Text>();
        }

        protected override void ApplyLanguage(GameLanguage language)
        {
            if (_textComponent == null)
            {
                return;
            }

            _textComponent.text = LocalizedValue.Select(
                language,
                _russianText,
                _englishText,
                _turkishText);
        }
    }
}