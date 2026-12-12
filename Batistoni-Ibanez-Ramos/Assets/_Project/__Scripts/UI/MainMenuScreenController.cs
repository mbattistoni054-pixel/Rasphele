using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace PatronesAplicados
{
    public class MainMenuScreenController : MonoBehaviour
    {
        [Header("Pantallas del Menú Principal (UIScreen)")]
        [Tooltip("Arrastra aquí el UIScreen del objeto 'Menu'.")]
        [SerializeField] private UIScreen mainMenuScreen;

        [Tooltip("Arrastra aquí el UIScreen del objeto 'Options'.")]
        [SerializeField] private UIScreen optionsScreen;

        [Tooltip("Arrastra aquí el UIScreen del objeto 'Controls'.")]
        [SerializeField] private UIScreen controlsScreen;

        [Header("Escena de Juego")]
        [SerializeField] private string gameplaySceneName = "LevelEfectosFinal";

        private bool _isLoadingScene;

        private void Awake()
        {
            optionsScreen.Free();
            controlsScreen.Free();
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            ScreenManager.Instance.Push(mainMenuScreen);
        }

        private void Update()
        {
            if (_isLoadingScene) return;

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                ScreenManager.Instance.TryPopWithBack();
            }
        }

        public void PlayGame()
        {
            if (_isLoadingScene) return;
            _isLoadingScene = true;

            ScreenManager.Instance.ClearStack(false);
            SceneManager.LoadScene(gameplaySceneName);
        }

        public void OpenOptions()
        {
            if (_isLoadingScene) return;
            ScreenManager.Instance.Push(optionsScreen);
        }

        public void OpenControls()
        {
            if (_isLoadingScene) return;
            ScreenManager.Instance.Push(controlsScreen);
        }

        public void Back()
        {
            if (_isLoadingScene) return;
            ScreenManager.Instance.Pop();
        }

        public void QuitGame()
        {
            Application.Quit();
        }
    }
}