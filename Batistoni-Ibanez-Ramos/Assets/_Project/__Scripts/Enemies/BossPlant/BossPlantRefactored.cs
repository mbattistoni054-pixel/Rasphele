using System.Collections;
using UnityEngine;
using PatronesAplicados.RealImplementation;

namespace PatronesAplicados
{
    public class BossPlantRefactored : EnemyBaseRefactored, IBossOrbShooter
    {
        private EnemyData_BossPlant PlantData => (EnemyData_BossPlant)data;

        [Header("Ajustes de Escena (Todo lo demás se configura en EnemyData)")]
        public string bossDisplayName = "Planta Mutante";
        public float spawnHeightOffset = 0f;
        [Tooltip("Punto de salida de los orbes en el modelo 3D del jefe")]
        public Transform firePoint;
        [Tooltip("Animator del jefe en la escena")]
        public Animator animator;

        [Header("Fase 2: Estrategia de Disparo en Cono (Patrón Strategy)")]
        [Tooltip("Cantidad de orbes simultáneos que salen en cada cono (3 o 5 recomendado)")]
        [SerializeField] private int phase2ConeOrbCount = 5;
        [Tooltip("Apertura total en grados del abanico de orbes")]
        [SerializeField] private float phase2ConeSpreadAngle = 50f;
        [Tooltip("Pausa en segundos entre cada volea en cono")]
        [SerializeField] private float phase2DelayBetweenVolleys = 0.55f;

        private static readonly int AttackHash = Animator.StringToHash("Attack");
        private static readonly int ShootHash = Animator.StringToHash("Shoot");
        private static readonly int CastHash = Animator.StringToHash("Cast");

        protected override bool UsesNavigation => false;

        private IBossOrbAttackStrategy _orbAttackStrategy;
        private DirectBurstOrbStrategy _phase1OrbStrategy;
        private ConeSpreadOrbStrategy _phase2OrbStrategy;

        private bool _isPhase2;
        private float _attackTimer;
        private bool _isAttacking;
        private bool _heightOffsetApplied;

        public Vector3 GetFireOrigin() => firePoint.position;
        public Transform TargetPlayer => player;
        public GameObject OrbPrefab => PlantData.OrbPrefab;
        public float FinalOrbDamage => data.AttackDamage * damageMultiplier;
        public int Phase1OrbCount => PlantData.OrbsPerBurst;
        public int Phase2OrbCount => PlantData.OrbsPerBurstPhase2;
        public float TimeBetweenOrbs => PlantData.TimeBetweenOrbs;
        public bool CanContinueAttacking => !isDead && !isStunned && player != null;
        public bool IsPausedState => isPaused || PauseManager.IsPaused;

        protected override void Awake()
        {
            base.Awake();
            _phase1OrbStrategy = new DirectBurstOrbStrategy();
            _phase2OrbStrategy = new ConeSpreadOrbStrategy(phase2ConeOrbCount, phase2ConeSpreadAngle, phase2DelayBetweenVolleys);
            SetOrbAttackStrategy(_phase1OrbStrategy);
        }

        protected override void Start()
        {
            base.Start();

            if (!_heightOffsetApplied && spawnHeightOffset != 0f)
            {
                transform.position += Vector3.up * spawnHeightOffset;
                _heightOffsetApplied = true;
            }

            NotifyBossSpawned();
        }

        public override void ResetStats()
        {
            base.ResetStats();

            _isPhase2 = false;
            _isAttacking = false;
            _attackTimer = 0f;
            SetOrbAttackStrategy(_phase1OrbStrategy);

            NotifyBossSpawned();
        }

        public void SetOrbAttackStrategy(IBossOrbAttackStrategy newStrategy)
        {
            if (newStrategy == null) return;
            _orbAttackStrategy = newStrategy;
        }

        public void TriggerShootAnimation()
        {
            animator.SetTrigger(ShootHash);
        }

        public IEnumerator WaitPausable(float seconds)
        {
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                if (!isPaused && !PauseManager.IsPaused)
                {
                    elapsed += Time.deltaTime;
                }
                yield return null;
            }
        }

        private void NotifyBossSpawned()
        {
            EventManager.Instance.TriggerEvent(GameEventKeys.BossSpawned, bossDisplayName, currentHealth, maxHealth);
        }

        protected override void Update()
        {
            base.Update();
            if (isDead || isPaused || player == null || isStunned || _isAttacking) return;

            RotateTowardsPlayer(Time.deltaTime, 3f);

            _attackTimer += Time.deltaTime;
            if (_attackTimer >= data.AttackCooldown)
            {
                _attackTimer = 0f;

                float sqrDistance = (player.position - transform.position).sqrMagnitude;
                float meleeRange = PlantData.MeleeRange;

                if (sqrDistance <= meleeRange * meleeRange)
                {
                    StartCoroutine(MeleeAttackRoutine());
                }
                else
                {
                    StartCoroutine(DecideAttackRoutine());
                }
            }
        }

        public override void TakeDamage(float amount, bool isCrit = false, DamageType type = DamageType.Fisico, bool isBleed = false)
        {
            if (isDead) return;

            if (_isPhase2)
            {
                amount *= 0.5f;
            }

            base.TakeDamage(amount, isCrit, type, isBleed);

            if (!isDead)
            {
                if (!_isPhase2 && currentHealth <= maxHealth * 0.5f)
                {
                    EnterPhase2();
                }

                EventManager.Instance.TriggerEvent(GameEventKeys.BossHealthChanged, currentHealth, maxHealth);
            }
        }

        private void EnterPhase2()
        {
            _isPhase2 = true;
            SetOrbAttackStrategy(_phase2OrbStrategy);
        }

        public override void OnPause()
        {
            base.OnPause();
            animator.speed = 0f;
        }

        public override void OnResume()
        {
            base.OnResume();
            animator.speed = 1f;
        }

        private IEnumerator MeleeAttackRoutine()
        {
            _isAttacking = true;

            animator.SetTrigger(AttackHash);

            yield return StartCoroutine(WaitPausable(PlantData.MeleeHitDelay));

            float hitRadius = PlantData.MeleeRange + 1f;
            if (!isDead && !isStunned && player != null &&
                (player.position - transform.position).sqrMagnitude <= hitRadius * hitRadius)
            {
                float finalMeleeDmg = PlantData.MeleeDamage * damageMultiplier;

                if (player.TryGetComponent(out IDamageable damageable))
                {
                    damageable.TakeDamage(finalMeleeDmg);
                }

                Vector3 pushDir = player.position - transform.position;
                pushDir.y = 0f;
                pushDir.Normalize();
                Vector3 finalKnockback = (pushDir * PlantData.BossKnockbackHorizontal) + (Vector3.up * PlantData.BossKnockbackUpward);

                if (player.TryGetComponent(out IKnockbackable knockbackable))
                {
                    knockbackable.ApplyKnockback(finalKnockback, 0.4f);
                }
            }

            yield return StartCoroutine(WaitPausable(1f));
            _isAttacking = false;
        }

        private IEnumerator DecideAttackRoutine()
        {
            _isAttacking = true;
            float randomRoll = Random.Range(0f, 100f);

            if (randomRoll <= 70f)
            {
                yield return StartCoroutine(AttackA_OrbStrategy());
            }
            else
            {
                yield return StartCoroutine(AttackB_Roots_Routine());
            }

            _isAttacking = false;
        }

        private IEnumerator AttackA_OrbStrategy()
        {
            yield return StartCoroutine(_orbAttackStrategy.Execute(this));
        }

        private IEnumerator AttackB_Roots_Routine()
        {
            int rootsToSpawn = _isPhase2 ? Mathf.Max(1, PlantData.RootsPhase2) : 1;
            float finalDamage = data.AttackDamage * damageMultiplier;

            for (int i = 0; i < rootsToSpawn; i++)
            {
                while (isPaused || PauseManager.IsPaused) yield return null;
                if (isDead || isStunned || player == null) break;

                animator.SetTrigger(CastHash);

                NEWBossRootTrap trapScript = ProjectilePoolManager.Instance.GetProjectile<NEWBossRootTrap>(
                    PlantData.RootTrapPrefab,
                    player.position,
                    Quaternion.identity);

                trapScript.Setup(player, finalDamage);

                if (i < rootsToSpawn - 1)
                {
                    yield return StartCoroutine(WaitPausable(PlantData.DelayBetweenRootsPhase2));
                }
            }

            yield return StartCoroutine(WaitPausable(1.5f));
        }

        protected override void Die()
        {
            if (isDead) return;
            _isAttacking = false;

            EventManager.Instance.TriggerEvent(GameEventKeys.BossDefeated);
            EventManager.Instance.TriggerEvent(GameEventKeys.LevelComplete);

            base.Die();
        }

        private void OnDrawGizmosSelected()
        {
            if (data == null) return;

            Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
            Gizmos.DrawSphere(transform.position, PlantData.MeleeRange);

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, PlantData.MeleeRange);
        }
    }
}