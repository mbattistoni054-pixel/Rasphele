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

        [Header("Telégrafo (Círculo Visual)")]
        public Transform aoeVisual;

        [Header("Efecto del Rayo")]
        public GameObject lightningVisualPrefab;
        [Tooltip("Empty colocado dentro de la nube visual desde donde nace el extremo superior del rayo.")]
        public Transform lightningOriginPoint;
        [Tooltip("Duración visual del rayo antes de volver al VfxPoolManager.")]
        public float lightningVisualDuration = 1f;
        [Tooltip("Cuánto se hunde el extremo inferior del rayo por debajo del suelo.")]
        public float lightningGroundPenetration = 0.5f;

        private float _rainTimer;
        private float _lightningTimer;
        private float _lifeTimer;
        private bool _isReturned;
        private bool _isPaused;

        private static readonly Collider[] HitBuffer = new Collider[64];
        private static readonly HashSet<IDamageable> DamagedTargets = new HashSet<IDamageable>();
        private static readonly Dictionary<int, LightningBoundsInfo> LightningBoundsCache = new Dictionary<int, LightningBoundsInfo>(16);
        private static int _cachedGroundMask = -1;

        private void OnEnable()
        {
            _rainTimer = 0f;
            _lightningTimer = 0f;
            _lifeTimer = 0f;
            _isReturned = false;
            _isPaused = PauseManager.IsPaused;
            PauseManager.Register(this);
        }

        private void OnDisable()
        {
            PauseManager.Unregister(this);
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
            _lightningTimer = 0f;
            _lifeTimer = 0f;
            _isReturned = false;

            aoeVisual.gameObject.SetActive(true);
            aoeVisual.localScale = new Vector3(_radius * 2f, 0.05f, _radius * 2f);

            UpdateAoEVisual();
        }

        private void Update()
        {
            if (_isReturned || _isPaused) return;

            float dt = Time.deltaTime;

            _lifeTimer += dt;
            if (_lifeTimer >= _duration)
            {
                ReturnToPool();
                return;
            }

            _rainTimer += dt;
            if (_rainTimer >= 0.2f)
            {
                _rainTimer -= 0.2f;
                RainDamage();
            }

            if (_lightningChance > 0f)
            {
                _lightningTimer += dt;
                if (_lightningTimer >= 1f)
                {
                    _lightningTimer -= 1f;
                    if (Random.Range(0f, 100f) <= _lightningChance)
                    {
                        CastLightning();
                    }
                }
            }
        }

        private void UpdateAoEVisual()
        {
            if (_cachedGroundMask == -1)
            {
                _cachedGroundMask = LayerMask.GetMask("Ground");
            }

            Vector3 rayOrigin = transform.position + (Vector3.up * 2f);

            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 100f, _cachedGroundMask, QueryTriggerInteraction.Ignore))
            {
                aoeVisual.position = hit.point + (Vector3.up * 0.05f);
                aoeVisual.rotation = Quaternion.FromToRotation(Vector3.up, hit.normal);
            }
            else
            {
                aoeVisual.position = new Vector3(transform.position.x, 0.05f, transform.position.z);
                aoeVisual.rotation = Quaternion.identity;
            }
        }

        private void RainDamage()
        {
            Vector3 groundPosition = aoeVisual.position;

            DamagedTargets.Clear();
            int hitCount = Physics.OverlapSphereNonAlloc(groundPosition, _radius, HitBuffer, _enemyMask);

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
        }

        private void CastLightning()
        {
            Vector3 groundPosition = aoeVisual.position;
            float lightningRadius = _radius * 1.5f;

            if (lightningVisualPrefab != null)
            {
                Vector3 cloudStartPos = lightningOriginPoint != null ? lightningOriginPoint.position : transform.position;
                float groundY = ResolveGroundYBelow(cloudStartPos, groundPosition.y);
                Vector3 groundEndPos = new Vector3(cloudStartPos.x, groundY - lightningGroundPenetration, cloudStartPos.z);

                GameObject lightningObj = VfxPoolManager.Instance.GetVfx(
                    lightningVisualPrefab,
                    groundEndPos,
                    Quaternion.identity,
                    lightningVisualDuration);

                FitLightningBetweenPoints(lightningObj, cloudStartPos, groundEndPos);
            }

            WeaponData.ImpactEffects lightningEffects = new WeaponData.ImpactEffects
            {
                stunChance = 100f
            };

            DamagedTargets.Clear();
            int hitCount = Physics.OverlapSphereNonAlloc(groundPosition, lightningRadius, HitBuffer, _enemyMask);

            for (int i = 0; i < hitCount; i++)
            {
                Collider hit = HitBuffer[i];
                if (hit == null) continue;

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

            aoeVisual.gameObject.SetActive(false);
            ProjectilePoolManager.Instance.ReturnProjectile(gameObject);
        }

        public void OnPause() => _isPaused = true;
        public void OnResume() => _isPaused = false;
    }
}