using System.Collections;
using UnityEngine;
using PatronesAplicados;
using PatronesAplicados.RealImplementation;

public class NEWBossRootTrap : MonoBehaviour, IPausable
{
    [Header("Tiempos del Ataque")]
    public float followTime = 2f;
    public float lockWarningTime = 0.5f;
    public float rootDuration = 2f;

    [Header("Área y Efectos")]
    public float trapRadius = 4f;
    [Tooltip("Daño de respaldo por si el EnemyData tiene AttackDamage en 0")]
    public float fallbackDamage = 25f;
    public Transform warningVisual;
    public Transform rootVisual;

    [Header("Colores del Telégrafo (GroundTelegraphVisual)")]
    public float warningHeightScale = 0.1f;
    [ColorUsage(true, true)]
    public Color trackingColor = new Color(1.4f, 0.7f, 0.05f, 1f);
    [ColorUsage(true, true)]
    public Color lockedColor = new Color(1.8f, 0.1f, 0.1f, 1f);

    private Transform _playerTarget;
    private float _damage;
    private bool _isPaused;
    private bool _hasTriggeredHitOnPlayer;

    private GroundTelegraphVisual _warningTelegraph;
    private readonly Collider[] _hitBuffer = new Collider[64];

    private void Awake()
    {
        EnsureTelegraphComponent();
    }

    private void OnEnable()
    {
        _isPaused = PauseManager.IsPaused;
        PauseManager.Register(this);
    }

    private void OnDisable()
    {
        PauseManager.Unregister(this);
        StopAllCoroutines();
    }

    private void EnsureTelegraphComponent()
    {
        if (_warningTelegraph != null || warningVisual == null) return;

        if (!warningVisual.TryGetComponent(out _warningTelegraph))
        {
            _warningTelegraph = warningVisual.gameObject.AddComponent<GroundTelegraphVisual>();
        }
    }

    public void Setup(Transform target, float dmg)
    {
        EnsureTelegraphComponent();

        _playerTarget = target;
        _damage = dmg > 0f ? dmg : fallbackDamage;
        _hasTriggeredHitOnPlayer = false;

        if (_warningTelegraph != null)
        {
            _warningTelegraph.SetVisible(true);
            _warningTelegraph.Configure(trapRadius, warningHeightScale, trackingColor, 0f);
        }

        if (rootVisual != null)
        {
            rootVisual.gameObject.SetActive(false);
        }

        StopAllCoroutines();
        StartCoroutine(TrapRoutine());
    }

    private IEnumerator TrapRoutine()
    {
        float totalWarningTime = Mathf.Max(0.05f, followTime + lockWarningTime);
        float elapsed = 0f;

        while (elapsed < followTime)
        {
            if (!_isPaused && !PauseManager.IsPaused)
            {
                if (_playerTarget != null)
                {
                    Vector3 targetPos = new Vector3(_playerTarget.position.x, _playerTarget.position.y + 0.1f, _playerTarget.position.z);
                    transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * 10f);
                }

                elapsed += Time.deltaTime;
                if (_warningTelegraph != null)
                {
                    _warningTelegraph.SetProgress(elapsed / totalWarningTime);
                }
            }
            yield return null;
        }

        if (_warningTelegraph != null)
        {
            _warningTelegraph.SetColor(lockedColor);
        }

        float lockElapsed = 0f;
        while (lockElapsed < lockWarningTime)
        {
            if (!_isPaused && !PauseManager.IsPaused)
            {
                lockElapsed += Time.deltaTime;
                elapsed += Time.deltaTime;

                if (_warningTelegraph != null)
                {
                    _warningTelegraph.SetProgress(elapsed / totalWarningTime);
                }
            }
            yield return null;
        }

        if (_warningTelegraph != null) _warningTelegraph.SetVisible(false);
        if (rootVisual != null) rootVisual.gameObject.SetActive(true);

        float activeElapsed = 0f;
        while (activeElapsed < rootDuration)
        {
            if (!_isPaused && !PauseManager.IsPaused)
            {
                if (!_hasTriggeredHitOnPlayer)
                {
                    float remainingRootTime = Mathf.Max(0.5f, rootDuration - activeElapsed);
                    TryDamageAndRootPlayer(remainingRootTime);
                }
                activeElapsed += Time.deltaTime;
            }
            yield return null;
        }

        if (rootVisual != null) rootVisual.gameObject.SetActive(false);
        ProjectilePoolManager.Instance.ReturnProjectile(gameObject);
    }

    private void TryDamageAndRootPlayer(float stunTime)
    {
        if (_playerTarget == null)
        {
            _playerTarget = GameManagerRefactored.Instance.Player;
        }

        Transform foundPlayer = null;

        if (_playerTarget != null)
        {
            Vector3 planarDiff = _playerTarget.position - transform.position;
            planarDiff.y = 0f;
            float effectiveRadius = trapRadius + 0.5f;

            if (planarDiff.sqrMagnitude <= effectiveRadius * effectiveRadius)
            {
                foundPlayer = _playerTarget;
            }
        }

        if (foundPlayer == null)
        {
            int hitCount = Physics.OverlapSphereNonAlloc(transform.position, trapRadius, _hitBuffer, Physics.AllLayers, QueryTriggerInteraction.Collide);
            for (int i = 0; i < hitCount; i++)
            {
                Collider hit = _hitBuffer[i];
                if (hit.CompareTag("Player"))
                {
                    foundPlayer = hit.transform;
                    break;
                }
            }
        }

        if (foundPlayer == null) return;

        _hasTriggeredHitOnPlayer = true;

        IDamageable damageable = foundPlayer.GetComponentInParent<IDamageable>()
                                 ?? foundPlayer.GetComponentInChildren<IDamageable>();
        damageable?.TakeDamage(_damage);

        IRootable rootable = foundPlayer.GetComponentInParent<IRootable>()
                             ?? foundPlayer.GetComponentInChildren<IRootable>();
        rootable?.ApplyRoot(stunTime);
    }

    public void OnPause() => _isPaused = true;
    public void OnResume() => _isPaused = false;

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, trapRadius);
    }
}