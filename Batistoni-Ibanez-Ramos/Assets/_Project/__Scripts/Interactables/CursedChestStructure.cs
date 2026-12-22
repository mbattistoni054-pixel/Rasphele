using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PatronesAplicados
{

    public class CursedChestStructure : MonoBehaviour
    {
        [Header("Maldiciones Posibles")]
        [Tooltip("Arrastra aquí tus ScriptableObjects de DebuffData.")]
        [SerializeField] private List<DebuffData> possibleDebuffs = new List<DebuffData>();

        [Header("Rareza Común")]
        [SerializeField] private bool allowCommon = false;
        [Range(0f, 100f)]
        [SerializeField] private float commonChance = 0f;

        [Header("Rareza Rara")]
        [SerializeField] private bool allowRare = true;
        [Range(0f, 100f)]
        [SerializeField] private float rareChance = 65f;

        [Header("Rareza Extraordinaria")]
        [SerializeField] private bool allowExtraordinary = true;
        [Range(0f, 100f)]
        [SerializeField] private float extraordinaryChance = 35f;

        [Header("Shader Dinámico (SG_CursedChest)")]
        [Tooltip("Velocidad con la que se intensifican las grietas violetas cuando el jugador se acerca.")]
        [SerializeField] private float glowTransitionSpeed = 3.5f;

        private static readonly int ProximityGlowId = Shader.PropertyToID("_ProximityGlow");

        private bool _isPlayerNear;
        private PlayerDebuffController _nearbyPlayerDebuffs;
        private float _currentProximityGlow;

        private readonly List<DebuffData> _unappliedBuffer = new List<DebuffData>(4);
        private readonly List<Renderer> _meshRenderers = new List<Renderer>(4);
        private MaterialPropertyBlock _propBlock;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();

            Renderer[] allRenderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < allRenderers.Length; i++)
            {
                if (allRenderers[i] is MeshRenderer || allRenderers[i] is SkinnedMeshRenderer)
                {
                    _meshRenderers.Add(allRenderers[i]);
                }
            }
        }

        private void OnEnable()
        {
            _isPlayerNear = false;
            _nearbyPlayerDebuffs = null;
            _currentProximityGlow = 0f;
            ApplyProximityGlow(0f);
        }

        private void Update()
        {
            if (PauseManager.IsPaused) return;

            float targetGlow = _isPlayerNear ? 1f : 0f;
            if (!Mathf.Approximately(_currentProximityGlow, targetGlow))
            {
                _currentProximityGlow = Mathf.MoveTowards(_currentProximityGlow, targetGlow, glowTransitionSpeed * Time.deltaTime);
                ApplyProximityGlow(_currentProximityGlow);
            }

            if (_isPlayerNear && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                OpenCursedChest();
            }
        }

        private void ApplyProximityGlow(float value)
        {
            if (_propBlock == null || _meshRenderers.Count == 0) return;

            for (int i = 0; i < _meshRenderers.Count; i++)
            {
                Renderer r = _meshRenderers[i];
                r.GetPropertyBlock(_propBlock);
                _propBlock.SetFloat(ProximityGlowId, value);
                r.SetPropertyBlock(_propBlock);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            _isPlayerNear = true;
            _nearbyPlayerDebuffs = other.GetComponentInParent<PlayerDebuffController>();

            EventManager.Instance.TriggerEvent(
                GameEventKeys.ShowInteractText,
                "Press E\nCofre Maldito (GRATIS)\nObjeto + Maldición Permanente");
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            _isPlayerNear = false;
            _nearbyPlayerDebuffs = null;
            EventManager.Instance.TriggerEvent(GameEventKeys.ShowInteractText, string.Empty);
        }

        private void OpenCursedChest()
        {
            ItemTier rolledTier = RollEnabledTier();
            ItemData rewardedItem = ItemManager.Instance.GetRandomItem(rolledTier);
            DebuffData chosenDebuff = PickDebuffForPlayer();

            if (rewardedItem != null || chosenDebuff != null)
            {
                CursedChestRewardUI.Instance.ShowReward(rewardedItem, chosenDebuff);
            }

            _isPlayerNear = false;
            _nearbyPlayerDebuffs = null;
            EventManager.Instance.TriggerEvent(GameEventKeys.ShowInteractText, string.Empty);
            gameObject.SetActive(false);
        }

        private ItemTier RollEnabledTier()
        {
            float wCommon = allowCommon ? Mathf.Max(0f, commonChance) : 0f;
            float wRare = allowRare ? Mathf.Max(0f, rareChance) : 0f;
            float wExtraordinary = allowExtraordinary ? Mathf.Max(0f, extraordinaryChance) : 0f;

            float totalWeight = wCommon + wRare + wExtraordinary;

            if (totalWeight > 0f)
            {
                float roll = Random.Range(0f, totalWeight);

                if (roll < wCommon) return ItemTier.Comun;
                roll -= wCommon;

                if (roll < wRare) return ItemTier.Raro;
                return ItemTier.Extraordinario;
            }

            if (allowExtraordinary) return ItemTier.Extraordinario;
            if (allowRare) return ItemTier.Raro;
            if (allowCommon) return ItemTier.Comun;

            return ItemTier.Raro;
        }

        private DebuffData PickDebuffForPlayer()
        {
            if (possibleDebuffs == null || possibleDebuffs.Count == 0) return null;

            _unappliedBuffer.Clear();

            if (_nearbyPlayerDebuffs != null)
            {
                for (int i = 0; i < possibleDebuffs.Count; i++)
                {
                    DebuffData candidate = possibleDebuffs[i];
                    if (candidate != null && !_nearbyPlayerDebuffs.HasDebuff(candidate))
                    {
                        _unappliedBuffer.Add(candidate);
                    }
                }
            }

            if (_unappliedBuffer.Count > 0)
            {
                return _unappliedBuffer[Random.Range(0, _unappliedBuffer.Count)];
            }

            return possibleDebuffs[Random.Range(0, possibleDebuffs.Count)];
        }
    }
}