using GameLogic;
using UnityEngine;

namespace Controller
{
    public abstract class LocalizedSpriteBase : LocalizedBehaviour
    {
        [SerializeField]
        private Sprite _russianSprite;

        [SerializeField]
        private Sprite _englishSprite;

        [SerializeField]
        private Sprite _turkishSprite;

        protected override void ApplyLanguage(GameLanguage language)
        {
            Sprite selectedSprite = LocalizedValue.Select(
                language,
                _russianSprite,
                _englishSprite,
                _turkishSprite);

            if (selectedSprite == null)
            {
                return;
            }

            ApplySprite(selectedSprite);
        }

        protected abstract void ApplySprite(Sprite sprite);
    }
}