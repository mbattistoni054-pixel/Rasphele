using System.Collections.Generic;
using UnityEngine;

namespace PatronesAplicados.RealImplementation
{
    public class CloudEntityRefactored : MonoBehaviour, IPausable
    {
        private struct LightningBoundsInfo
        {
            public float baseHeight;
            public float normalizedPivotOffset;
            public Vector3 originalScale;
        }

        private float _damage;
        private float _radius;
        private float _duration;
        private WeaponData.ImpactEffects _effects;
        private float _lightningChance;
        private int _weaponID;
        private DamageType _damageType;
        private LayerMask _enemyMask;

        [Header("Telégrafo en el Suelo (GroundTelegraphVisual)")]
        [Tooltip("Opcional: objeto hijo aoeVisual en el prefab de la nube. Si lo dejas vacío, puede usar telegraphMarkerPrefab del Pool.")]
        public Transform aoeVisual;
        [Tooltip("Prefab compartido de zona (VFX_MeteorMarker con GroundTelegraphVisual) si la nube ya no tiene aoeVisual hijo.")]
        public GameObject telegraphMarkerPrefab;
        [Tooltip("Segundos de antelación con los que se llena el círculo en el suelo antes de que aparezca la nube y empiece a llover.")]
        public float telegraphLeadTime = 0.65f;
        public float markerHeightScale = 0.08f;
        [Tooltip("Si está marcado, la zona en el suelo sigue visible mientras llueve para marcar el área de daño.")]
        public bool keepMarkerVisibleWhileActive = true;
        [ColorUsage(true, true)]
        public Color cloudTelegraphColor = new Color(0.15f, 0.85f, 1.6f, 1f);

        [Header("Shader Dinámico de la Nube (SG_StormCloud)")]
        [Tooltip("Nivel base de oscurecimiento/chispas en reposo (0 = blanca normal hasta que cae el rayo y salta a 1).")]
        [Range(0f, 1f)] public float stormIdleCharge = 0f;
        [Tooltip("Velocidad con la que vuelve de 1.0 al nivel base tras descargar un rayo.")]
        public float stormFlashDecaySpeed = 1.25f;

        [Header("Efecto del Rayo")]
        public GameObject lightningVisualPrefab;
        [Tooltip("Empty colocado dentro de la nube visual desde donde nace el extremo superior del rayo.")]
        public Transform lightningOriginPoint;
        [Tooltip("Cada cuántos segundos sortea si cae un rayo.")]
        public float lightningCheckInterval = 1f;
        [Tooltip("Duración visual del rayo antes de volver al VfxPoolManager.")]
        public float lightningVisualDuration = 1f;
        [Tooltip("Cuánto se hunde el extremo inferior del rayo por debajo del suelo.")]
        public float lightningGroundPenetration = 0.5f;

        private GroundTelegraphVisual _activeTelegraph;
        private bool _telegraphFromPool;
        private Vector3 _groundPosition;

        private readonly List<Renderer> _cloudRenderers = new List<Renderer>(4);
        private readonly List<Renderer> _cloudMeshRenderers = new List<Renderer>(2);
        private readonly List<ParticleSystem> _cloudParticles = new List<ParticleSystem>(4);
        private MaterialPropertyBlock _cloudPropBlock;

        private float _baseStormCharge;
        private float _currentStormCharge;

        private float _telegraphElapsed;
        private bool _hasCloudAppeared;
        private float _rainTimer;
        private float _lightningTimer;
        private float _lifeTimer;
        private bool _isReturned;
        private bool _isPaused;

        private static readonly int StormChargeId = Shader.PropertyToID("_StormCharge");
        private static readonly Collider[] HitBuffer = new Collider[64];
        private static readonly HashSet<IDamageable> DamagedTargets = new HashSet<IDamageable>();
        private static readonly Dictionary<int, LightningBoundsInfo> LightningBoundsCache = new Dictionary<int, LightningBoundsInfo>(16);
        private static int _cachedGroundMask = -1;

        private void Awake()
        {
            _cloudPropBlock = new MaterialPropertyBlock();

            Renderer[] allRenderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < allRenderers.Length; i++)
            {
                Renderer r = allRenderers[i];
                if (aoeVisual != null && r.transform.IsChildOf(aoeVisual)) continue;

                _cloudRenderers.Add(r);

                if (r is MeshRenderer || r is SkinnedMeshRenderer)
                {
                    _cloudMeshRenderers.Add(r);
                }
            }

            ParticleSystem[] allParticles = GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < allParticles.Length; i++)
            {
                if (aoeVisual != null && allParticles[i].transform.IsChildOf(aoeVisual)) continue;
                _cloudParticles.Add(allParticles[i]);
            }
        }

        private void OnEnable()
        {
            _rainTimer = 0f;
            _lightningTimer = 0f;
            _lifeTimer = 0f;
            _telegraphElapsed = 0f;
            _hasCloudAppeared = false;
            _isReturned = false;
            _isPaused = PauseManager.IsPaused;
            PauseManager.Register(this);
        }

        private void OnDisable()
        {
            PauseManager.Unregister(this);
            ReleaseTelegraph();
            _baseStormCharge = 0f;
            _currentStormCharge = 0f;
            ApplyCloudStormCharge(0f);
            SetCloudVisualsActive(false);
        }

        public void Setup(float weaponDamage, float cloudRadius, float duration, WeaponData.ImpactEffects weaponEffects, float electricChance, int wID, DamageType dType, LayerMask mask)
        {
            _damage = weaponDamage;
            _radius = cloudRadius;
            _duration = duration;
            _effects = weaponEffects;
            _lightningChance = electricChance;
            _weaponID = wID;
            _damageType = dType;
            _enemyMask = mask;

            _rainTimer = 0f;
            _lightningTimer = Mathf.Max(0.1f, lightningCheckInterval) * 0.5f;
            _lifeTimer = 0f;
            _telegraphElapsed = 0f;
            _isReturned = false;

            _baseStormCharge = _lightningChance > 0f ? stormIdleCharge : 0f;
            _currentStormCharge = _baseStormCharge;
            ApplyCloudStormCharge(_currentStormCharge);

            ResolveGroundSpot(out _groundPosition, out Vector3 groundNormal);
            SetupTelegraph(_groundPosition, groundNormal);

            _hasCloudAppeared = telegraphLeadTime <= 0f;
            SetCloudVisualsActive(_hasCloudAppeared);

            if (_hasCloudAppeared && _activeTelegraph != null)
            {
                _activeTelegraph.SetProgress(1f);
                if (!keepMarkerVisibleWhileActive)
                {
                    ReleaseTelegraph();
                }
            }
        }

        private void ApplyCloudStormCharge(float value)
        {
            if (_cloudPropBlock == null || _cloudMeshRenderers.Count == 0) return;

            for (int i = 0; i < _cloudMeshRenderers.Count; i++)
            {
                Renderer r = _cloudMeshRenderers[i];
                r.GetPropertyBlock(_cloudPropBlock);
                _cloudPropBlock.SetFloat(StormChargeId, value);
                r.SetPropertyBlock(_cloudPropBlock);
            }
        }

        private void SetupTelegraph(Vector3 groundPoint, Vector3 groundNormal)
        {
            ReleaseTelegraph();

            if (telegraphMarkerPrefab != null)
            {
                _telegraphFromPool = true;
                _activeTelegraph = GroundTelegraphVisual.SpawnPooled(telegraphMarkerPrefab, groundPoint, groundNormal, _radius, markerHeightScale, cloudTelegraphColor);
            }
            else if (aoeVisual != null)
            {
                _telegraphFromPool = false;
                if (!aoeVisual.TryGetComponent(out _activeTelegraph))
                {
                    _activeTelegraph = aoeVisual.gameObject.AddComponent<GroundTelegraphVisual>();
                }

                _activeTelegraph.SetVisible(true);
                _activeTelegraph.PlaceOnGround(groundPoint, groundNormal);
                _activeTelegraph.Configure(_radius, markerHeightScale, cloudTelegraphColor, 0f);
            }
        }

        private void ReleaseTelegraph()
        {
            if (_activeTelegraph == null) return;

            GroundTelegraphVisual visual = _activeTelegraph;
            _activeTelegraph = null;

            if (_telegraphFromPool)
            {
                visual.ReleaseToPool();
            }
            else
            {
                visual.SetVisible(false);
            }
        }

        private void SetCloudVisualsActive(bool active)
        {
            for (int i = 0; i < _cloudRenderers.Count; i++)
            {
                _cloudRenderers[i].enabled = active;
            }

            for (int i = 0; i < _cloudParticles.Count; i++)
            {
                if (active)
                {
                    _cloudParticles[i].Clear();
                    _cloudParticles[i].Play();
                }
                else
                {
                    _cloudParticles[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
        }

        private void Update()
        {
            if (_isReturned || _isPaused) return;

            float dt = Time.deltaTime;

            if (!_hasCloudAppeared)
            {
                _telegraphElapsed += dt;
                float progress = telegraphLeadTime > 0.001f ? (_telegraphElapsed / telegraphLeadTime) : 1f;

                if (_activeTelegraph != null)
                {
                    _activeTelegraph.SetProgress(progress);
                }

                if (_telegraphElapsed >= telegraphLeadTime)
                {
                    _hasCloudAppeared = true;
                    SetCloudVisualsActive(true);

                    if (!keepMarkerVisibleWhileActive)
                    {
                        ReleaseTelegraph();
                    }
                }
                return;
            }

            _lifeTimer += dt;
            if (_lifeTimer >= _duration)
            {
                ReturnToPool();
                return;
            }

            if (_currentStormCharge > _baseStormCharge)
            {
                _currentStormCharge = Mathf.MoveTowards(_currentStormCharge, _baseStormCharge, stormFlashDecaySpeed * dt);
                ApplyCloudStormCharge(_currentStormCharge);
            }

            _rainTimer += dt;
            if (_rainTimer >= 0.2f)
            {
                _rainTimer -= 0.2f;
                RainDamage();
            }

            if (_lightningChance > 0f)
            {
                float interval = Mathf.Max(0.1f, lightningCheckInterval);
                _lightningTimer += dt;
                if (_lightningTimer >= interval)
                {
                    _lightningTimer -= interval;
                    if (Random.Range(0f, 100f) <= _lightningChance)
                    {
                        CastLightning();
                    }
                }
            }
        }

        private void ResolveGroundSpot(out Vector3 groundPoint, out Vector3 groundNormal)
        {
            if (_cachedGroundMask == -1)
            {
                _cachedGroundMask = LayerMask.GetMask("Ground");
            }

            Vector3 rayOrigin = transform.position + (Vector3.up * 2f);

            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 100f, _cachedGroundMask, QueryTriggerInteraction.Ignore))
            {
                groundPoint = hit.point;
                groundNormal = hit.normal;
            }
            else
            {
                groundPoint = new Vector3(transform.position.x, 0f, transform.position.z);
                groundNormal = Vector3.up;
            }
        }

        private void RainDamage()
        {
            DamagedTargets.Clear();
            int hitCount = Physics.OverlapSphereNonAlloc(_groundPosition, _radius, HitBuffer, _enemyMask, QueryTriggerInteraction.Collide);

            for (int i = 0; i < hitCount; i++)
            {
                Collider hit = HitBuffer[i];

                if (DamageableRegistry.TryGet(hit, out IDamageable enemy, out _) && DamagedTargets.Add(enemy))
                {
                    bool isCrit = Random.Range(0f, 100f) <= _effects.critChance;
                    enemy.TakeDamage(_damage, isCrit, _damageType);
                    enemy.ApplyEffects(_effects, _weaponID);
                }
            }
        }

        [ContextMenu("Probar Rayo Ahora")]
        private void CastLightning()
        {
            _currentStormCharge = 1f;
            ApplyCloudStormCharge(1f);

            float lightningRadius = _radius * 1.5f;

            if (lightningVisualPrefab != null)
            {
                Vector3 cloudStartPos = lightningOriginPoint != null ? lightningOriginPoint.position : transform.position;
                float groundY = ResolveGroundYBelow(cloudStartPos, _groundPosition.y);
                Vector3 groundEndPos = new Vector3(cloudStartPos.x, groundY - lightningGroundPenetration, cloudStartPos.z);

                GameObject lightningObj = VfxPoolManager.Instance.GetVfx(lightningVisualPrefab, groundEndPos, Quaternion.identity, lightningVisualDuration);

                FitLightningBetweenPoints(lightningObj, cloudStartPos, groundEndPos);
            }

            WeaponData.ImpactEffects lightningEffects = new WeaponData.ImpactEffects
            {
                stunChance = 100f
            };

            DamagedTargets.Clear();
            int hitCount = Physics.OverlapSphereNonAlloc(_groundPosition, lightningRadius, HitBuffer, _enemyMask, QueryTriggerInteraction.Collide);

            for (int i = 0; i < hitCount; i++)
            {
                Collider hit = HitBuffer[i];

                if (DamageableRegistry.TryGet(hit, out IDamageable enemy, out _) && DamagedTargets.Add(enemy))
                {
                    enemy.TakeDamage(_damage * 2f, false, DamageType.Electrico);
                    enemy.ApplyEffects(lightningEffects, _weaponID + 1000);
                }
            }
        }

        private float ResolveGroundYBelow(Vector3 origin, float fallbackGroundY)
        {
            if (_cachedGroundMask == -1)
            {
                _cachedGroundMask = LayerMask.GetMask("Ground");
            }

            if (_cachedGroundMask != 0 &&
                Physics.Raycast(origin + Vector3.up, Vector3.down, out RaycastHit hit, 100f, _cachedGroundMask, QueryTriggerInteraction.Ignore))
            {
                return hit.point.y;
            }

            return fallbackGroundY;
        }

        private void FitLightningBetweenPoints(GameObject lightningObj, Vector3 startPos, Vector3 endPos)
        {
            if (lightningObj == null) return;

            LineRenderer line = lightningObj.GetComponentInChildren<LineRenderer>();
            if (line != null)
            {
                line.useWorldSpace = true;

                int count = line.positionCount;
                if (count < 2)
                {
                    count = 2;
                    line.positionCount = 2;
                }

                for (int i = 0; i < count; i++)
                {
                    float t = (float)i / (count - 1);
                    line.SetPosition(i, Vector3.Lerp(startPos, endPos, t));
                }

                lightningObj.transform.position = startPos;
                return;
            }

            int instanceId = lightningObj.GetInstanceID();
            if (!LightningBoundsCache.TryGetValue(instanceId, out LightningBoundsInfo boundsInfo))
            {
                boundsInfo = MeasureLightningBounds(lightningObj);
                LightningBoundsCache[instanceId] = boundsInfo;
            }

            Vector3 delta = startPos - endPos;
            float targetHeight = Mathf.Max(0.1f, delta.magnitude);
            Vector3 upDir = delta.sqrMagnitude > 0.0001f ? (delta / targetHeight) : Vector3.up;

            lightningObj.transform.rotation = Quaternion.FromToRotation(Vector3.up, upDir);

            float newScaleY = boundsInfo.originalScale.y * (targetHeight / boundsInfo.baseHeight);
            lightningObj.transform.localScale = new Vector3(boundsInfo.originalScale.x, newScaleY, boundsInfo.originalScale.z);

            Vector3 midPoint = (startPos + endPos) * 0.5f;
            lightningObj.transform.position = midPoint - (upDir * (boundsInfo.normalizedPivotOffset * targetHeight));
        }

        private static LightningBoundsInfo MeasureLightningBounds(GameObject lightningObj)
        {
            Transform t = lightningObj.transform;
            Quaternion prevRot = t.rotation;
            t.rotation = Quaternion.identity;

            Vector3 originalScale = t.localScale;
            Renderer[] renderers = lightningObj.GetComponentsInChildren<Renderer>();

            float baseHeight = 1f;
            float normalizedPivotOffset = 0f;

            if (renderers.Length > 0)
            {
                Bounds combined = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                {
                    combined.Encapsulate(renderers[i].bounds);
                }

                if (combined.size.y > 0.001f)
                {
                    baseHeight = combined.size.y;
                    normalizedPivotOffset = (combined.center.y - t.position.y) / baseHeight;
                }
            }

            t.rotation = prevRot;

            return new LightningBoundsInfo
            {
                baseHeight = baseHeight,
                normalizedPivotOffset = normalizedPivotOffset,
                originalScale = originalScale
            };
        }

        private void ReturnToPool()
        {
            if (_isReturned) return;
            _isReturned = true;

            ReleaseTelegraph();
            ProjectilePoolManager.Instance.ReturnProjectile(gameObject);
        }

        public void OnPause()
        {
            _isPaused = true;
            for (int i = 0; i < _cloudParticles.Count; i++)
            {
                if (_cloudParticles[i].isPlaying) _cloudParticles[i].Pause(true);
            }
        }

        public void OnResume()
        {
            _isPaused = false;
            if (!_hasCloudAppeared) return;

            for (int i = 0; i < _cloudParticles.Count; i++)
            {
                if (_cloudParticles[i].isPaused) _cloudParticles[i].Play(true);
            }
        }
    }
}