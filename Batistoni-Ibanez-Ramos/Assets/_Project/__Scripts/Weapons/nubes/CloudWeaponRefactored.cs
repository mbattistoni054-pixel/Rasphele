using System.Collections.Generic;
using UnityEngine;

namespace PatronesAplicados.RealImplementation
{
    public class CloudWeaponRefactored : WeaponBaseRealRefactored
    {
        [Header("Ajustes de Invocación")]
        public LayerMask enemyLayer;
        public float heightOffset = 6f;

        [Header("Prioridad sobre Enemigos")]
        [Tooltip("Si está marcado, prioriza aparecer cerca de enemigos o del jefe en rango; si no hay ninguno, usa el área alrededor del jugador.")]
        public bool prioritizeEnemies = true;
        [Tooltip("Radio mínimo de búsqueda de enemigos/jefe para invocar nubes.")]
        public float enemySearchRadius = 25f;
        [Tooltip("Desplazamiento mínimo respecto al centro del enemigo (fracción del radio de la nube). Evita caer exactamente encima.")]
        [Range(0f, 0.85f)] public float minTargetOffsetRatio = 0.2f;
        [Tooltip("Desplazamiento máximo respecto al centro del enemigo (fracción del radio de la nube). Garantiza que el enemigo siga dentro del área de daño.")]
        [Range(0f, 0.9f)] public float maxTargetOffsetRatio = 0.65f;

        [Header("Área de Aparición (Respaldo sin Enemigos)")]
        public float minSpawnDistance = 5f;
        public float maxSpawnDistance = 15f;

        [Header("Ajustes de la Nube")]
        public float baseCloudRadius = 4f;

        [Header("Tormenta Eléctrica (Rayos)")]
        [Tooltip("Probabilidad base (0-100%) de disparar un rayo en cada chequeo, incluso antes de tomar la mejora. Se suma a ElectricStorm. Ponlo en 100 para probar.")]
        [Range(0f, 100f)] public float baseLightningChance = 40f;

        private static readonly Collider[] EnemySearchBuffer = new Collider[64];
        private static readonly Transform[] ValidTargetsBuffer = new Transform[64];
        private static readonly HashSet<Transform> UniqueTargetsSet = new HashSet<Transform>();

        protected override void Attack()
        {
            int cloudsToSpawn = Mathf.Max(1, CurrentMultipleShots);
            float angleStep = 360f / cloudsToSpawn;
            float randomOffset = Random.Range(0f, 360f);

            float bonusRange = GetFinalRange() - data.baseRange;
            float finalMaxDistance = Mathf.Max(minSpawnDistance + 2f, maxSpawnDistance + bonusRange);
            float finalCloudRadius = baseCloudRadius + CurrentExplosiveRadius;
            float finalDamage = GetFinalDamage();
            float finalLightningChance = Mathf.Clamp(baseLightningChance + CurrentElectricStormChance, 0f, 100f);

            float searchRadius = Mathf.Max(enemySearchRadius, finalMaxDistance);
            int enemyCount = prioritizeEnemies ? CollectEnemiesInRange(searchRadius) : 0;

            for (int i = 0; i < cloudsToSpawn; i++)
            {
                Vector3 spawnPos;

                if (enemyCount > 0)
                {
                    Transform targetEnemy = ValidTargetsBuffer[i % enemyCount];
                    spawnPos = GetOffsetPositionNearEnemy(targetEnemy, finalCloudRadius);
                }
                else
                {
                    float angleRad = ((i * angleStep) + randomOffset) * Mathf.Deg2Rad;
                    Vector3 direction = new Vector3(Mathf.Sin(angleRad), 0f, Mathf.Cos(angleRad));
                    float randomDist = Random.Range(minSpawnDistance, finalMaxDistance);
                    spawnPos = transform.position + (direction * randomDist) + (Vector3.up * heightOffset);
                }

                CloudEntityRefactored cloud = ProjectilePoolManager.Instance.GetProjectile<CloudEntityRefactored>(data.projectilePrefab, spawnPos, Quaternion.identity);

                cloud.Setup(finalDamage, finalCloudRadius, CurrentDuration, CurrentEffects, finalLightningChance, WeaponID, CurrentDamageType, enemyLayer);
            }
        }

        private int CollectEnemiesInRange(float searchRadius)
        {
            int hitCount = Physics.OverlapSphereNonAlloc(transform.position, searchRadius, EnemySearchBuffer, enemyLayer, QueryTriggerInteraction.Collide);

            UniqueTargetsSet.Clear();
            int validCount = 0;

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = EnemySearchBuffer[i];
                if (!col.gameObject.activeInHierarchy) continue;

                Transform candidate = DamageableRegistry.TryGet(col, out _, out Transform root) && root != null
                    ? root
                    : col.transform;

                if (UniqueTargetsSet.Add(candidate))
                {
                    ValidTargetsBuffer[validCount++] = candidate;
                    if (validCount >= ValidTargetsBuffer.Length) break;
                }
            }

            for (int i = validCount - 1; i > 0; i--)
            {
                int swapIndex = Random.Range(0, i + 1);
                Transform temp = ValidTargetsBuffer[i];
                ValidTargetsBuffer[i] = ValidTargetsBuffer[swapIndex];
                ValidTargetsBuffer[swapIndex] = temp;
            }

            return validCount;
        }

        private Vector3 GetOffsetPositionNearEnemy(Transform enemy, float cloudRadius)
        {
            float minRatio = Mathf.Min(minTargetOffsetRatio, maxTargetOffsetRatio);
            float maxRatio = Mathf.Max(minTargetOffsetRatio, maxTargetOffsetRatio);

            float angle = Random.Range(0f, Mathf.PI * 2f);
            float offsetDistance = Random.Range(minRatio, maxRatio) * cloudRadius;

            Vector3 horizontalOffset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * offsetDistance;
            return enemy.position + horizontalOffset + (Vector3.up * heightOffset);
        }
    }
}