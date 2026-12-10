using UnityEngine;

namespace PatronesAplicados
{
    public enum DebuffType
    {
        MovementSlow,
        DamageVulnerability,
        WeaponDamageReduction,
        EnemyDifficultyBoost
    }

    [CreateAssetMenu(fileName = "NewDebuff", menuName = "ScriptableObjects/Debuff Data")]
    public class DebuffData : ScriptableObject
    {
        [Header("Información del Debuff")]
        public string debuffName;
        public Sprite icon;
        [TextArea] public string description;

        [Header("Mecánica")]
        public DebuffType debuffType;
        [Tooltip("Valor porcentual por acumulación. Ej: 20 = -20% velocidad, +20% daño recibido, -20% daño de armas, o +0.20 a los multiplicadores de vida/daño del Spawner.")]
        [Range(1f, 100f)]
        public float percentageValue = 20f;
    }
}