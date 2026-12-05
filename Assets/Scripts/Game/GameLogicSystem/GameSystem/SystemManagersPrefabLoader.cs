using GameLogic;
using UnityEngine;

namespace Controller
{
    public sealed class SystemManagersPrefabLoader : MonoBehaviour
    {
        private const float NormalTimeScale = 1f;
        [SerializeField]
        private GameObject _systemManagersPrefab;

        private void Awake()
        {
            Time.timeScale = NormalTimeScale;
            if (SaveSystem.Instance == null && _systemManagersPrefab != null)
            {
                Instantiate(_systemManagersPrefab);
            }
        }
    }
}
