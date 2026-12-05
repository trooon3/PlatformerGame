using UnityEngine;

namespace Controller
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class LocalizedSprite : LocalizedSpriteBase
    {
        private SpriteRenderer _spriteRenderer;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        protected override void ApplySprite(Sprite sprite)
        {
            if (_spriteRenderer == null)
            {
                return;
            }

            _spriteRenderer.sprite = sprite;
        }
    }
}