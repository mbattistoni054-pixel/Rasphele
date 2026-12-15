using UnityEngine;
using PatronesAplicados.RealImplementation;

namespace PatronesAplicados
{
    public class PlayerExperienceRefactored : MonoBehaviour
    {
        [Header("Niveles y XP")]
        public int currentLevel = 1;
        public float currentXP = 0f;
        public float xpToNextLevel = 100f;

        [Header("Referencias UI (ScreenManager)")]
        [Tooltip("Arrastra aquí el UIScreen de 'Canvas Upgrade' (Allow Escape Back = desmarcado).")]
        [SerializeField] private UIScreen upgradeMenuScreen;

        [Header("Partículas al Recoger Orbe de XP")]
        [Tooltip("Opción 1 (Recomendada): Prefab de partículas que se instancia/recicla con VfxPoolManager al agarrar un orbe.")]
        [SerializeField] private GameObject expPickupVfxPrefab;
        [Tooltip("Desplazamiento respecto a los pies del jugador (ej. Y = 1 para que salga en el pecho).")]
        [SerializeField] private Vector3 expVfxOffset = new Vector3(0f, 1f, 0f);
        [Tooltip("Tiempo en segundos antes de devolver el efecto al Pool.")]
        [SerializeField] private float expVfxLifetime = 1.5f;

        [Tooltip("Opción 2 (Alternativa): Si prefieres un ParticleSystem hijo del jugador en vez de un Prefab, arrástralo aquí.")]
        [SerializeField] private ParticleSystem expPickupParticles;
        [Tooltip("Cantidad de partículas a emitir por cada orbe si usas la Opción 2 (0 usa Play normal).")]
        [SerializeField] private int expEmitCountPerOrb = 12;

        private void Start()
        {
            NotifyExperienceChanged();
        }

        public void AddExperience(float amount)
        {
            if (amount <= 0f) return;

            SpawnExpPickupParticles();

            if (PlayerStatsRefactored.Instance != null)
            {
                amount *= PlayerStatsRefactored.Instance.itemXpMultiplier;
            }

            currentXP += amount;

            while (currentXP >= xpToNextLevel)
            {
                LevelUp();
            }

            NotifyExperienceChanged();
        }

        private void SpawnExpPickupParticles()
        {
            if (expPickupVfxPrefab != null)
            {
                Vector3 spawnPos = transform.position + expVfxOffset;

                if (VfxPoolManager.Instance != null)
                {
                    VfxPoolManager.Instance.GetVfx(expPickupVfxPrefab, spawnPos, Quaternion.identity, expVfxLifetime);
                }
                else
                {
                    GameObject vfxObj = Instantiate(expPickupVfxPrefab, spawnPos, Quaternion.identity);
                    Destroy(vfxObj, expVfxLifetime);
                }
            }
            else if (expPickupParticles != null)
            {
                if (expEmitCountPerOrb > 0)
                {
                    expPickupParticles.Emit(expEmitCountPerOrb);
                }
                else
                {
                    expPickupParticles.Play(true);
                }
            }
        }

        private void LevelUp()
        {
            currentXP -= xpToNextLevel;
            currentLevel++;
            xpToNextLevel = Mathf.Round(xpToNextLevel * 1.2f);

            ScreenManager.Instance.Push(upgradeMenuScreen);
        }

        private void NotifyExperienceChanged()
        {
            if (EventManager.Instance != null)
            {
                EventManager.Instance.TriggerEvent(GameEventKeys.ExperienceChanged, currentXP, xpToNextLevel, currentLevel);
            }
        }
    }
}