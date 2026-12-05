
using UnityEngine;

namespace Controller
{
    public sealed class TutorialManager : MonoBehaviour
    {

        private static bool _isTutorialShown;

        private readonly GamePauseScope _pause = new GamePauseScope();

        [SerializeField]
        private GameObject _tutorialPanel;

        public static void ResetTutorial()
        {
            _isTutorialShown = false;
        }

        public void CloseTutorial()
        {
            if (_tutorialPanel != null)
            {
                _tutorialPanel.SetActive(false);
            }

            _pause.Dispose();
            _isTutorialShown = true;
        }

        private void Start()
        {
            if (_isTutorialShown)
            {
                if (_tutorialPanel != null)
                {
                    _tutorialPanel.SetActive(false);
                }

                _pause.Dispose();
                return;
            }

            if (_tutorialPanel == null)
            {
                return;
            }

            _tutorialPanel.SetActive(true);
            _pause.Pause();
        }

        private void Update()
        {
            if (_tutorialPanel == null ||
                !_tutorialPanel.activeInHierarchy ||
                !Input.anyKeyDown)
            {
                return;
            }

            CloseTutorial();
        }

        private void OnDisable()
        {
            _pause.Dispose();
        }
    }
}
