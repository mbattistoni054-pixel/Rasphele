using System.Collections.Generic;
using UnityEngine;

namespace PatronesAplicados.RealImplementation
{
    public class MeteorProjectileRefactored : MonoBehaviour, IPausable
    {
        [Header("Movimiento y Explosión")]
        public float fallSpeed = 30f;
        [Tooltip("Segundos de antelación con los que aparece el marcador en el suelo antes de que empiece a caer el meteorito.")]
        public float telegraphLeadTime = 1.0f;
        public GameObject explosionVisualPrefab;

        [Header("Tamaño y Área de Impacto")]
        [Tooltip("Radio base de la explosión y del marcador en el suelo (independiente de la escala visual).")]
        public float baseExplosionRadius = 3.5f;
        [Tooltip("Multiplicador de escala del prefab del meteorito en modo normal.")]
        public float normalScaleMultiplier = 1.5f;
        [Tooltip("Multiplicador de escala del prefab del meteorito con la mejora de fragmentación (Scatter).")]
        public float scatterScaleMultiplier = 1.15f;
        [Tooltip("Factor de radio de explosión y marcador con la mejora de fragmentación (Scatter).")]
        public float scatterRadiusMultiplier = 0.85f;

        [Header("Marcador Visual en el Suelo")]
        [Tooltip("Prefab del círculo de alerta en el suelo (sin PooledExplosionVisual ni Collider).")]
        public GameObject landingMarkerPrefab;
        public float markerHeightScale = 0.08f;
        public Color markerNormalColor = new Color(1f, 0.35f, 0f, 0.45f);
        public Color markerCometColor = new Color(0f, 0.8f, 1f, 0.45f);

        private float _damage;
        private WeaponData.ImpactEffects _effects;
        private float _finalExplosionRadius;
        private int _weaponID;
        private DamageType _damageType;
        private LayerMask _enemyMask;
        private Vector3 _impactPoint;

        private GameObject _activeMarker;
        private Vector3 _originalScale;
        private Renderer[] _cachedRenderers;
        private ParticleSystem[] _cachedParticles;
        private MaterialPropertyBlock _propBlock;
        private Color _originalColor = Color.white;

        private float _telegraphTimer;
        private bool _isFalling;
        private bool _isReturned;
        private bool _isPaused;

        private static readonly Collider[] HitBuffer = new Collider[64];
        private static readonly HashSet<IDamageable> DamagedTargets = new HashSet<IDamageable>();
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            _originalScale = transform.localScale;
            _cachedRenderers = GetComponentsInChildren<Renderer>(true);
            _cachedParticles = GetComponentsInChildren<ParticleSystem>(true);
            _propBlock = new MaterialPropertyBlock();

            if (_cachedRenderers.Length > 0 && _cachedRenderers[0].sharedMaterial != null)
            {
                Material mat = _cachedRenderers[0].sharedMaterial;
                if (mat.HasProperty(BaseColorId))
                    _originalColor = mat.GetColor(BaseColorId);
                else if (mat.HasProperty(ColorId))
                    _originalColor = mat.GetColor(ColorId);
            }
        }

        private void OnEnable()
        {
            _isReturned = false;
            _isPaused = PauseManager.IsPaused;
            PauseManager.Register(this);
        }

        private void OnDisable()
        {
            PauseManager.Unregister(this);
            ReleaseLandingMarker();
            SetMeteorVisualsActive(false);
        }

        public void Setup(float dmg, WeaponData.ImpactEffects fx, float extraExplosionRadius, int wID, DamageType dType, LayerMask eMask, Vector3 impactPoint, Vector3 impactNormal, bool isScatter, bool isComet)
        {
            _damage = dmg;
            _effects = fx;
            _weaponID = wID;
            _damageType = dType;
            _enemyMask = eMask;
            _impactPoint = impactPoint;
            _isReturned = false;

            float scaleMult = isScatter ? scatterScaleMultiplier : normalScaleMultiplier;
            transform.localScale = _originalScale * scaleMult;

            float baseRadius = isScatter ? baseExplosionRadius * scatterRadiusMultiplier : baseExplosionRadius;
            _finalExplosionRadius = baseRadius + extraExplosionRadius;

            Vector3 direction = (_impactPoint - transform.position).normalized;
            if (direction.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(direction);
            }

            Color meteorColor = isComet ? Color.cyan : _originalColor;
            for (int i = 0; i < _cachedRenderers.Length; i++)
            {
                ApplyRendererColor(_cachedRenderers[i], meteorColor);
            }

            SpawnLandingMarker(impactPoint, impactNormal, isComet);

            _telegraphTimer = Mathf.Max(0f, telegraphLeadTime);
            _isFalling = _telegraphTimer <= 0f;
            SetMeteorVisualsActive(_isFalling);
        }

        private void SetMeteorVisualsActive(bool active)
        {
            for (int i = 0; i < _cachedRenderers.Length; i++)
            {
                _cachedRenderers[i].enabled = active;
            }

            for (int i = 0; i < _cachedParticles.Length; i++)
            {
                if (active)
                {
                    _cachedParticles[i].Clear();
                    _cachedParticles[i].Play();
                }
                else
                {
                    _cachedParticles[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
        }

        private void ApplyRendererColor(Renderer targetRenderer, Color targetColor)
        {
            if (targetRenderer == null) return;

            targetRenderer.GetPropertyBlock(_propBlock);
            _propBlock.SetColor(BaseColorId, targetColor);
            _propBlock.SetColor(ColorId, targetColor);
            targetRenderer.SetPropertyBlock(_propBlock);
        }

        private void SpawnLandingMarker(Vector3 impactPoint, Vector3 impactNormal, bool isComet)
        {
            ReleaseLandingMarker();
            if (landingMarkerPrefab == null) return;

            Vector3 normal = impactNormal.sqrMagnitude > 0.0001f ? impactNormal.normalized : Vector3.up;
            Vector3 markerPos = impactPoint + (normal * 0.05f);
            Quaternion markerRot = Quaternion.FromToRotation(Vector3.up, normal);

            _activeMarker = VfxPoolManager.Instance.GetVfx(landingMarkerPrefab, markerPos, markerRot, 0f);
            float diameter = _finalExplosionRadius * 2f;
            _activeMarker.transform.localScale = new Vector3(diameter, markerHeightScale, diameter);

            Renderer markerRenderer = _activeMarker.GetComponentInChildren<Renderer>();
            ApplyRendererColor(markerRenderer, isComet ? markerCometColor : markerNormalColor);
        }

        private void ReleaseLandingMarker()
        {
            if (_activeMarker == null) return;

            GameObject markerToReturn = _activeMarker;
            _activeMarker = null;

            if (VfxPoolManager.Instance != null)
            {
                VfxPoolManager.Instance.ReturnVfx(markerToReturn);
            }
        }

        private void Update()
        {
            if (_isReturned || _isPaused) return;

            float dt = Time.deltaTime;

            if (!_isFalling)
            {
                _telegraphTimer -= dt;
                if (_telegraphTimer <= 0f)
                {
                    _isFalling = true;
                    SetMeteorVisualsActive(true);
                }
                return;
            }

            transform.position = Vector3.MoveTowards(transform.position, _impactPoint, fallSpeed * dt);

            if ((transform.position - _impactPoint).sqrMagnitude <= 0.01f)
            {
                transform.position = _impactPoint;
                ExplodeAndReturn();
            }
        }

        private void ExplodeAndReturn()
        {
            ReleaseLandingMarker();

            if (explosionVisualPrefab != null)
            {
                GameObject visualObj = VfxPoolManager.Instance.GetVfx(explosionVisualPrefab, _impactPoint, Quaternion.identity, 2f);
                float visualScale = _finalExplosionRadius * 2f;
                visualObj.transform.localScale = new Vector3(visualScale, visualScale, visualScale);
            }

            DamagedTargets.Clear();
            int hitCount = Physics.OverlapSphereNonAlloc(
                _impactPoint,
                _finalExplosionRadius,
                HitBuffer,
                _enemyMask,
                QueryTriggerInteraction.Collide);

            for (int i = 0; i < hitCount; i++)
            {
                Collider hit = HitBuffer[i];
                if (hit == null) continue;

                if (DamageableRegistry.TryGet(hit, out IDamageable enemy, out _) && DamagedTargets.Add(enemy))
                {
                    bool isCrit = Random.Range(0f, 100f) <= _effects.critChance;
                    enemy.TakeDamage(_damage, isCrit, _damageType);
                    enemy.ApplyEffects(_effects, _weaponID);
                }
            }

            ReturnToPool();
        }

        private void ReturnToPool()
        {
            if (_isReturned) return;
            _isReturned = true;

            ProjectilePoolManager.Instance.ReturnProjectile(gameObject);
        }

        public void OnPause()
        {
            _isPaused = true;
            for (int i = 0; i < _cachedParticles.Length; i++)
            {
                if (_cachedParticles[i].isPlaying) _cachedParticles[i].Pause(true);
            }
        }

        public void OnResume()
        {
            _isPaused = false;
            if (!_isFalling) return;

            for (int i = 0; i < _cachedParticles.Length; i++)
            {
                if (_cachedParticles[i].isPaused) _cachedParticles[i].Play(true);
            }
        }
    }
}