using System;
using System.Collections.Generic;
using UnityEngine;

namespace PatronesAplicados.RealImplementation
{
    public class OrbWeaponRefactored : WeaponBaseRealRefactored
    {
        private const float BurstInterval = 0.1f;

        public Transform firePoint;
        public LayerMask enemyLayer;

        private readonly Collider[] _overlapBuffer = new Collider[64];
        private readonly List<Transform> _validEnemiesBuffer = new List<Transform>(64);
        private readonly HashSet<Transform> _uniqueEnemiesSet = new HashSet<Transform>();
        private Comparison<Transform> _distanceComparison;

        private int _shotsRemainingInBurst;
        private int _burstEnemyIndex;
        private float _burstTimer;

        protected override void Awake()
        {
            base.Awake();
            _distanceComparison = CompareDistanceToWeapon;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            _shotsRemainingInBurst = 0;
            _burstTimer = 0f;
        }

        protected override void Update()
        {
            if (isPaused) return;

            if (_shotsRemainingInBurst > 0)
            {
                TickBurst(Time.deltaTime);
            }

            base.Update();
        }

        protected override void Attack()
        {
            RefreshEnemiesInRange();

            if (_validEnemiesBuffer.Count == 0)
            {
                attackSuccessful = false;
                return;
            }

            _burstEnemyIndex = 0;
            _shotsRemainingInBurst = Mathf.Max(1, runtimeStats.multipleShots);
            _burstTimer = 0f;

            FireNextShotInBurst();
        }

        private void TickBurst(float dt)
        {
            _burstTimer -= dt;
            if (_burstTimer > 0f) return;

            PruneInactiveTargets();
            if (_validEnemiesBuffer.Count == 0)
            {
                RefreshEnemiesInRange();
            }

            if (_validEnemiesBuffer.Count == 0)
            {
                _shotsRemainingInBurst = 0;
                return;
            }

            FireNextShotInBurst();
        }

        private void FireNextShotInBurst()
        {
            Transform targetForThisBullet = _validEnemiesBuffer[_burstEnemyIndex % _validEnemiesBuffer.Count];
            _burstEnemyIndex++;

            SpawnProjectile(targetForThisBullet);

            _shotsRemainingInBurst--;
            if (_shotsRemainingInBurst > 0)
            {
                _burstTimer += BurstInterval;
            }
        }

        private void RefreshEnemiesInRange()
        {
            _validEnemiesBuffer.Clear();
            _uniqueEnemiesSet.Clear();

            int count = Physics.OverlapSphereNonAlloc(transform.position, GetFinalRange(), _overlapBuffer, enemyLayer, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                Collider col = _overlapBuffer[i];
                if (!col.gameObject.activeInHierarchy) continue;

                Transform candidate = DamageableRegistry.TryGet(col, out _, out Transform rootTransform) && rootTransform != null
                    ? rootTransform
                    : col.transform;

                if (_uniqueEnemiesSet.Add(candidate))
                {
                    _validEnemiesBuffer.Add(candidate);
                }
            }

            if (_validEnemiesBuffer.Count > 1)
            {
                _validEnemiesBuffer.Sort(_distanceComparison);
            }
        }

        private void PruneInactiveTargets()
        {
            for (int i = _validEnemiesBuffer.Count - 1; i >= 0; i--)
            {
                Transform t = _validEnemiesBuffer[i];
                if (t == null || !t.gameObject.activeInHierarchy)
                {
                    _validEnemiesBuffer.RemoveAt(i);
                }
            }
        }

        private int CompareDistanceToWeapon(Transform a, Transform b)
        {
            Vector3 myPos = transform.position;
            float sqrDistA = (a.position - myPos).sqrMagnitude;
            float sqrDistB = (b.position - myPos).sqrMagnitude;
            return sqrDistA.CompareTo(sqrDistB);
        }

        private void SpawnProjectile(Transform target)
        {
            IProjectile projectile = ProjectilePoolManager.Instance.GetProjectileInterface(
                data.projectilePrefab,
                firePoint.position,
                Quaternion.identity);

            ProjectilePayload payload = CreateProjectilePayload(target, enemyLayer);
            projectile.Initialize(in payload);
        }
    }
}