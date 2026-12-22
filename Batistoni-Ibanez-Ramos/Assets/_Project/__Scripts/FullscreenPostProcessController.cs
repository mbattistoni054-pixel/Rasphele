using UnityEngine;

namespace PatronesAplicados
{

    public class FullscreenPostProcessController : MonoBehaviour, IPausable
    {
        [Header("Post Proceso 1: Pausa (FS_PauseBlurDesaturate)")]
        [Tooltip("Arrastra aquí el Material del Fullscreen Shader Graph de Pausa (el mismo puesto en PC_Renderer).")]
        [SerializeField] private Material pauseBlurMaterial;
        [Tooltip("Velocidad de transición al entrar/salir de pausa.")]
        [SerializeField] private float pauseFadeSpeed = 6f;

        [Header("Post Proceso 2: Maldición (FS_CurseCorruption)")]
        [Tooltip("Arrastra aquí el Material del Fullscreen Shader Graph de Maldición (el mismo puesto en PC_Renderer).")]
        [SerializeField] private Material curseCorruptionMaterial;
        [Tooltip("Velocidad con la que se desvanece la onda de choque violeta al aceptar un cofre maldito.")]
        [SerializeField] private float cursePulseDecaySpeed = 0.85f;
        [Tooltip("Cantidad de corrupción permanente que suma cada maldición acumulada (ej. 0.25 = máximo en 4 maldiciones).")]
        [SerializeField] private float curseLevelPerStack = 0.25f;
        [Tooltip("Velocidad de transición del nivel permanente de maldición.")]
        [SerializeField] private float curseLevelLerpSpeed = 2f;

        private static readonly int PauseIntensityId = Shader.PropertyToID("_PauseIntensity");
        private static readonly int CursePulseId = Shader.PropertyToID("_CursePulse");
        private static readonly int CurseLevelId = Shader.PropertyToID("_CurseLevel");

        private float _currentPauseIntensity;
        private float _targetPauseIntensity;

        private float _currentCursePulse;
        private float _currentCurseLevel;
        private float _targetCurseLevel;
        private int _totalCurseStacks;

        private void Awake()
        {
            ResetAllMaterials();
        }

        private void OnEnable()
        {
            _targetPauseIntensity = PauseManager.IsPaused ? 1f : 0f;
            PauseManager.Register(this);
        }

        private void Start()
        {
            EventManager.Instance.StartListening<DebuffData, int>(GameEventKeys.PlayerDebuffApplied, OnDebuffApplied);
        }

        private void OnDisable()
        {
            PauseManager.Unregister(this);
            ResetAllMaterials();
        }

        private void OnDestroy()
        {
            if (EventManager.Instance != null)
            {
                EventManager.Instance.StopListening<DebuffData, int>(GameEventKeys.PlayerDebuffApplied, OnDebuffApplied);
            }

            ResetAllMaterials();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            TickPausePostProcess(dt);
            TickCursePostProcess(dt);
        }

        private void TickPausePostProcess(float dt)
        {
            if (pauseBlurMaterial == null) return;
            if (Mathf.Approximately(_currentPauseIntensity, _targetPauseIntensity)) return;

            _currentPauseIntensity = Mathf.MoveTowards(_currentPauseIntensity, _targetPauseIntensity, pauseFadeSpeed * dt);
            pauseBlurMaterial.SetFloat(PauseIntensityId, _currentPauseIntensity);
        }

        private void TickCursePostProcess(float dt)
        {
            if (curseCorruptionMaterial == null) return;

            if (_currentCursePulse > 0f)
            {
                _currentCursePulse = Mathf.MoveTowards(_currentCursePulse, 0f, cursePulseDecaySpeed * dt);
                curseCorruptionMaterial.SetFloat(CursePulseId, _currentCursePulse);
            }

            if (!Mathf.Approximately(_currentCurseLevel, _targetCurseLevel))
            {
                _currentCurseLevel = Mathf.MoveTowards(_currentCurseLevel, _targetCurseLevel, curseLevelLerpSpeed * dt);
                curseCorruptionMaterial.SetFloat(CurseLevelId, _currentCurseLevel);
            }
        }

        private void OnDebuffApplied(DebuffData debuff, int newStackForThisDebuff)
        {
            _totalCurseStacks++;
            _targetCurseLevel = Mathf.Clamp01(_totalCurseStacks * curseLevelPerStack);
            _currentCursePulse = 1f;

            if (curseCorruptionMaterial != null)
            {
                curseCorruptionMaterial.SetFloat(CursePulseId, _currentCursePulse);
            }
        }

        public void OnPause()
        {
            _targetPauseIntensity = 1f;
        }

        public void OnResume()
        {
            _targetPauseIntensity = 0f;
        }

        [ContextMenu("Probar Pulso de Maldición")]
        public void DebugTriggerCursePulse()
        {
            OnDebuffApplied(null, 1);
        }

        private void ResetAllMaterials()
        {
            _currentPauseIntensity = 0f;
            _targetPauseIntensity = 0f;
            _currentCursePulse = 0f;
            _currentCurseLevel = 0f;
            _targetCurseLevel = 0f;
            _totalCurseStacks = 0;

            if (pauseBlurMaterial != null)
            {
                pauseBlurMaterial.SetFloat(PauseIntensityId, 0f);
            }

            if (curseCorruptionMaterial != null)
            {
                curseCorruptionMaterial.SetFloat(CursePulseId, 0f);
                curseCorruptionMaterial.SetFloat(CurseLevelId, 0f);
            }
        }
    }
}