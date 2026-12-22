using System.Collections.Generic;
using UnityEngine;

namespace PatronesAplicados.RealImplementation
{
    public class ShurikenWeaponRefactored : WeaponBaseRealRefactored
    {
        [Header("Ajustes del Shuriken")]
        public LayerMask enemyLayer;
        public float orbitRadius = 2f;
        public float orbitSpeed = 120f;

        [Header("Modo Mágico (SG_ShurikenArcane)")]
        [Tooltip("Se activa automáticamente con la mejora MagicMode, o puedes marcarlo en Play Mode para probar el shader.")]
        public bool isMagicMode;

        private readonly List<ShurikenProjectileRefactored> _shurikens = new List<ShurikenProjectileRefactored>(8);
        private float _currentOrbitAngle;
        private float _internalFireTimer;
        private bool _lastSyncedMagicMode;

        private static readonly Collider[] HitBuffer = new Collider[64];

        protected override void Start()
        {
            base.Start();
            _lastSyncedMagicMode = isMagicMode;
            UpdateShurikenCount();
        }

        protected override void Update()
        {
            if (isPaused) return;

            CurrentDamageType = isMagicMode ? DamageType.Magico : data.damageType;

            float dt = Time.deltaTime;

            UpdateShurikenCount();

            if (_lastSyncedMagicMode != isMagicMode)
            {
                _lastSyncedMagicMode = isMagicMode;
                for (int i = 0; i < _shurikens.Count; i++)
                {
                    _shurikens[i].SetMagicMode(isMagicMode);
                }
            }

            _currentOrbitAngle += orbitSpeed * dt;
            if (_currentOrbitAngle >= 360f) _currentOrbitAngle -= 360f;

            int activeCount = _shurikens.Count;
            float angleStep = 360f / Mathf.Max(1, activeCount);
            Vector3 orbitCenter = transform.position + Vector3.up;

            for (int i = 0; i < activeCount; i++)
            {
                float angleRad = (_currentOrbitAngle + (i * angleStep)) * Mathf.Deg2Rad;
                Vector3 offset = new Vector3(Mathf.Sin(angleRad), 0f, Mathf.Cos(angleRad)) * orbitRadius;
                _shurikens[i].UpdateOrbitPosition(orbitCenter + offset);
            }

            _internalFireTimer += dt;
            if (_internalFireTimer >= 0.05f)
            {
                Attack();
                _internalFireTimer = 0f;
            }
        }

        protected override void Attack()
        {
            if (!TryFindNearestEnemy(out Transform nearestEnemy, out IDamageable nearestDamageable))
            {
                attackSuccessful = false;
                return;
            }

            bool fired = false;

            for (int i = 0; i < _shurikens.Count; i++)
            {
                ShurikenProjectileRefactored shuriken = _shurikens[i];
                if (shuriken.IsIdle)
                {
                    shuriken.Fire(nearestEnemy, nearestDamageable, GetFinalDamage(), CurrentEffects, WeaponID, CurrentDamageType, CurrentProjectileSpeed);

                    if (data.attackSound != null)
                    {
                        AudioManager.Instance.PlaySFX(data.attackSound, "WeaponAttack");
                    }

                    fired = true;
                    break;
                }
            }

            if (!fired)
            {
                attackSuccessful = false;
            }
        }

        private void UpdateShurikenCount()
        {
            for (int i = _shurikens.Count - 1; i >= 0; i--)
            {
                if (_shurikens[i] == null || !_shurikens[i].gameObject.activeInHierarchy)
                {
                    _shurikens.RemoveAt(i);
                }
            }

            while (_shurikens.Count < CurrentMultipleShots)
            {
                ShurikenProjectileRefactored proj = ProjectilePoolManager.Instance.GetProjectile<ShurikenProjectileRefactored>(data.projectilePrefab, transform.position, Quaternion.identity);

                _shurikens.Add(proj);
                proj.ForceIdleState();
                proj.SetMagicMode(isMagicMode, instant: true);
            }

            while (_shurikens.Count > CurrentMultipleShots)
            {
                int lastIndex = _shurikens.Count - 1;
                ProjectilePoolManager.Instance.ReturnProjectile(_shurikens[lastIndex].gameObject);
                _shurikens.RemoveAt(lastIndex);
            }
        }

        private bool TryFindNearestEnemy(out Transform nearestTransform, out IDamageable nearestDamageable)
        {
            Vector3 myPos = transform.position;
            int count = Physics.OverlapSphereNonAlloc(myPos, GetFinalRange(), HitBuffer, enemyLayer, QueryTriggerInteraction.Collide);

            float shortestSqrDist = Mathf.Infinity;
            nearestTransform = null;
            nearestDamageable = null;

            for (int i = 0; i < count; i++)
            {
                Collider col = HitBuffer[i];
                if (!col.gameObject.activeInHierarchy) continue;

                if (!DamageableRegistry.TryGet(col, out IDamageable dmg, out Transform root)) continue;
                if (root == null || !root.gameObject.activeInHierarchy) continue;

                float sqrDist = (root.position - myPos).sqrMagnitude;
                if (sqrDist < shortestSqrDist)
                {
                    shortestSqrDist = sqrDist;
                    nearestTransform = root;
                    nearestDamageable = dmg;
                }
            }

            return nearestTransform != null;
        }

        public override void ResetWeaponStats()
        {
            base.ResetWeaponStats();
            isMagicMode = false;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();

            if (ProjectilePoolManager.Instance != null)
            {
                for (int i = _shurikens.Count - 1; i >= 0; i--)
                {
                    if (_shurikens[i] != null)
                    {
                        ProjectilePoolManager.Instance.ReturnProjectile(_shurikens[i].gameObject);
                    }
                }
            }
            _shurikens.Clear();
        }
    }
}