using UnityEngine;

namespace PatronesAplicados
{
    public class GameplayScreen : MonoBehaviour, IScreen
    {
        private bool _isPausedByScreen;

        public bool CanCloseWithBack => false;

        private void Start()
        {
            ScreenManager.Instance.Push(this);
        }

        public void Activate()
        {
            if (!_isPausedByScreen) return;
            _isPausedByScreen = false;
            PauseManager.RequestResume();
        }

        public void Deactivate()
        {
            if (_isPausedByScreen) return;
            _isPausedByScreen = true;
            PauseManager.RequestPause();
        }

        public void Free()
        {
            _isPausedByScreen = false;
        }
    }
}