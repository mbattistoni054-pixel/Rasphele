using PatronesAplicados.RealImplementation;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PatronesAplicados
{
    public class GameManagerRefactored : MonoBehaviour
    {
        public static GameManagerRefactored Instance { get; private set; }

        private Transform _player;
        private bool _hasSearchedPlayer;

        public Transform Player
        {
            get
            {
                if (_player == null && !_hasSearchedPlayer)
                {
                    GameObject p = GameObject.FindGameObjectWithTag("Player");
                    if (p != null) _player = p.transform;
                    _hasSearchedPlayer = true;
                }
                return _player;
            }
        }

        [Header("Reloj del Nivel (Tiempo Jugado)")]
        private float _timer;
        private int _currentTimerSeconds = -1;
        private bool _isGameActive = true;

        [Header("UI Menús de Fin de Nivel (ScreenManager)")]
        [Tooltip("Arrastra aquí el UIScreen de 'Canvas Derrota' (Allow Escape Back = desmarcado).")]
        [SerializeField] private UIScreen gameOverScreen;

        [Tooltip("Arrastra aquí el UIScreen de 'Canvas Victoria' (Allow Escape Back = desmarcado).")]
        [SerializeField] private UIScreen levelCompleteScreen;

        [Header("Nombres de Escenas")]
        public string mainMenuSceneName = "Main Menu";

        public GameObject globalVolume;

        public void RegisterPlayer(Transform playerTransform)
        {
            _player = playerTransform;
            _hasSearchedPlayer = true;
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DamageableRegistry.Clear();
                PauseManager.ResetPauseState();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            gameOverScreen.Free();
            levelCompleteScreen.Free();

            EventManager.Instance.StartListening(GameEventKeys.PlayerDeath, ShowGameOver);
            EventManager.Instance.StartListening(GameEventKeys.LevelComplete, ShowLevelComplete);
            EventManager.Instance.StartListening(GameEventKeys.ResumeRequested, OnResumeRequested);

            _ = Player;
        }

        private void OnDestroy()
        {
            if (EventManager.Instance != null)
            {
                EventManager.Instance.StopListening(GameEventKeys.PlayerDeath, ShowGameOver);
                EventManager.Instance.StopListening(GameEventKeys.LevelComplete, ShowLevelComplete);
                EventManager.Instance.StopListening(GameEventKeys.ResumeRequested, OnResumeRequested);
            }
        }

        private void Update()
        {
            if (!_isGameActive || PauseManager.IsPaused) return;

            _timer += Time.deltaTime;

            int newSeconds = Mathf.FloorToInt(_timer);
            if (newSeconds > _currentTimerSeconds)
            {
                _currentTimerSeconds = newSeconds;

                if (EventManager.Instance != null)
                {
                    EventManager.Instance.TriggerEvent(GameEventKeys.TimeUpdated, _currentTimerSeconds);
                }
            }
        }

        private void OnResumeRequested()
        {
            if (!PauseManager.IsPaused && TooltipManager.Instance != null)
            {
                TooltipManager.Instance.HideTooltip();
            }
        }

        public void ShowGameOver() => EndGameSession(gameOverScreen);

        public void ShowLevelComplete() => EndGameSession(levelCompleteScreen);

        private void EndGameSession(UIScreen targetScreen)
        {
            if (!_isGameActive) return;
            _isGameActive = false;

            ScreenManager.Instance.PushExclusive(targetScreen);
        }

        public void RestartLevel()
        {
            ResetCaches();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void LoadMainMenu()
        {
            ResetCaches();
            SceneManager.LoadScene(mainMenuSceneName);
        }

        private void ResetCaches()
        {
            ScreenManager.Instance.ClearStack(false);
            PauseManager.ClearAll();
            DamageableRegistry.Clear();
        }
    }
}