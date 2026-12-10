using System.Collections.Generic;
using UnityEngine;

namespace PatronesAplicados.RealImplementation
{
    public class MeteorWeaponRefactored : WeaponBaseRealRefactored
    {
        [Header("Ajustes del Meteorito")]
        public float heightOffset = 18f;
        [Tooltip("Desplazamiento horizontal en el cielo para que caiga en diagonal (0 = caída totalmente vertical).")]
        public float horizontalEntryOffset = 6f;
        [Tooltip("Radio alrededor del jugador usado cuando no hay enemigos en rango o Target Enemies First está desactivado.")]
        public float spawnRadius = 8f;
        [Tooltip("Radio mínimo de búsqueda de enemigos/jefe (evita que falle si baseRange en el SO es 0 o corto).")]
        public float minTargetSearchRadius = 25f;
        [Tooltip("Si está marcado, prioriza caer sobre enemigos y jefes dentro del rango; si no hay, cae alrededor del jugador.")]
        public bool targetEnemiesFirst = true;

        [Header("Capas")]
        public LayerMask enemyLayer;
        public LayerMask groundMask;

        [HideInInspector] public bool isCometMode;
        [HideInInspector] public int scatterAmount = 1;

        private Transform _cachedCameraTransform;
        private float _lastKnownGroundY;

        private static readonly Collider[] EnemySearchBuffer = new Collider[64];
        private static readonly Transform[] ValidTargetsBuffer = new Transform[64];
        private static readonly HashSet<Transform> UniqueTargetsSet = new HashSet<Transform>();

        protected override void Start()
        {
            base.Start();
            InitializeGroundHeight();
        }

        private void InitializeGroundHeight()
        {
            if (TryRaycastGround(transform.position, out Vector3 hitPoint, out _))
            {
                _lastKnownGroundY = hitPoint.y;
            }
            else
            {
                _lastKnownGroundY = transform.position.y;
            }
        }

        protected override void Attack()
        {
            CurrentDamageType = isCometMode ? DamageType.Agua : data.damageType;

            int meteorsToSpawn = Mathf.Max(1, CurrentMultipleShots);
            float damagePerMeteor = GetFinalDamage();
            float bonusExplosionSize = CurrentExplosiveRadius;
            bool isScatterActive = scatterAmount > 1;

            if (isScatterActive)
            {
                meteorsToSpawn *= scatterAmount;
                damagePerMeteor /= scatterAmount;
            }

            int enemyTargetCount = targetEnemiesFirst ? CollectEnemiesInRange() : 0;
            Vector3 entryDirection = GetHorizontalCameraAim();

            for (int i = 0; i < meteorsToSpawn; i++)
            {
                Vector3 candidateGroundPoint = PickTargetGroundPoint(i, enemyTargetCount, isScatterActive);
                ResolveGroundImpact(candidateGroundPoint, out Vector3 impactPoint, out Vector3 impactNormal);

                Vector3 spawnPos = impactPoint + (Vector3.up * heightOffset) - (entryDirection * horizontalEntryOffset);

                MeteorProjectileRefactored proj = ProjectilePoolManager.Instance.GetProjectile<MeteorProjectileRefactored>(data.projectilePrefab, spawnPos, Quaternion.identity);

                proj.Setup(damagePerMeteor, CurrentEffects, bonusExplosionSize, WeaponID, CurrentDamageType, enemyLayer, impactPoint, impactNormal, isScatterActive, isCometMode);
            }
        }

        private int CollectEnemiesInRange()
        {
            float searchRadius = Mathf.Max(minTargetSearchRadius, GetFinalRange());
            int hitCount = Physics.OverlapSphereNonAlloc(
                transform.position,
                searchRadius,
                EnemySearchBuffer,
                enemyLayer,
                QueryTriggerInteraction.Collide);

            UniqueTargetsSet.Clear();
            int validCount = 0;

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = EnemySearchBuffer[i];
                if (col == null || !col.gameObject.activeInHierarchy) continue;

                Transform targetTransform = DamageableRegistry.TryGet(col, out _, out Transform root) && root != null
                    ? root
                    : col.transform;

                if (UniqueTargetsSet.Add(targetTransform))
                {
                    ValidTargetsBuffer[validCount++] = targetTransform;
                    if (validCount >= ValidTargetsBuffer.Length) break;
                }
            }

            return validCount;
        }

        private Vector3 PickTargetGroundPoint(int meteorIndex, int enemyTargetCount, bool isScatterActive)
        {
            if (enemyTargetCount > 0)
            {
                Transform chosenEnemy = ValidTargetsBuffer[meteorIndex % enemyTargetCount];
                Vector3 basePos = chosenEnemy.position;

                if (meteorIndex >= enemyTargetCount || isScatterActive)
                {
                    Vector2 jitter = Random.insideUnitCircle * 2f;
                    basePos.x += jitter.x;
                    basePos.z += jitter.y;
                }

                return basePos;
            }

            Vector2 randomCircle = Random.insideUnitCircle * spawnRadius;
            return transform.position + new Vector3(randomCircle.x, 0f, randomCircle.y);
        }

        private void ResolveGroundImpact(Vector3 referencePoint, out Vector3 impactPoint, out Vector3 impactNormal)
        {
            if (TryRaycastGround(referencePoint, out impactPoint, out impactNormal))
            {
                _lastKnownGroundY = impactPoint.y;
            }
            else
            {
                impactPoint = new Vector3(referencePoint.x, _lastKnownGroundY, referencePoint.z);
                impactNormal = Vector3.up;
            }
        }

        private bool TryRaycastGround(Vector3 referencePoint, out Vector3 impactPoint, out Vector3 impactNormal)
        {
            float rayStartY = Mathf.Max(referencePoint.y, _lastKnownGroundY) + 40f;
            Vector3 rayOrigin = new Vector3(referencePoint.x, rayStartY, referencePoint.z);

            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 150f, groundMask, QueryTriggerInteraction.Ignore))
            {
                impactPoint = hit.point;
                impactNormal = hit.normal;
                return true;
            }

            impactPoint = Vector3.zero;
            impactNormal = Vector3.up;
            return false;
        }

        private Vector3 GetHorizontalCameraAim()
        {
            if (_cachedCameraTransform == null && Camera.main != null)
            {
                _cachedCameraTransform = Camera.main.transform;
            }

            if (_cachedCameraTransform != null)
            {
                Vector3 camForward = _cachedCameraTransform.forward;
                camForward.y = 0f;
                if (camForward.sqrMagnitude > 0.001f)
                {
                    return camForward.normalized;
                }
            }

            return transform.forward;
        }

        public override void ResetWeaponStats()
        {
            base.ResetWeaponStats();
            isCometMode = false;
            scatterAmount = 1;
        }
    }
}