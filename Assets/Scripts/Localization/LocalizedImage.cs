using UnityEngine;
using UnityEngine.UI;

namespace Controller
{
    [RequireComponent(typeof(Image))]
    public sealed class LocalizedImage : LocalizedSpriteBase
    {
        private Image _imageComponent;

        private void Awake()
        {
            _imageComponent = GetComponent<Image>();
        }

        protected override void ApplySprite(Sprite sprite)
        {
            if (_imageComponent == null)
            {
                return;
            }

            _imageComponent.sprite = sprite;
        }
    }
}