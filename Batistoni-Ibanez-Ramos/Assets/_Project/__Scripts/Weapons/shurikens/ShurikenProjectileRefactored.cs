using System.Collections.Generic;
using UnityEngine;

namespace PatronesAplicados.RealImplementation
{
    public class ShurikenProjectileRefactored : MonoBehaviour, IPausable
    {
        public enum State { Orbiting, Attacking, Returning }
        public State currentState = State.Orbiting;

        [Header("Visuales")]
        public Transform visualTransform;
        public Vector3 rotationSpeed = new Vector3(0f, 1000f, 0f);
        [Tooltip("Velocidad con la que el shader SG_ShurikenArcane pasa de acero normal a energía arcana.")]
        [SerializeField] private float magicBlendSpeed = 4f;

        private static readonly int MagicModeId = Shader.PropertyToID("_MagicMode");

        private Vector3 _targetOrbitPos;
        private Transform _targetEnemy;
        private IDamageable _targetDamageable;

        private float _damage;
        private WeaponData.ImpactEffects _effects;
        private int _weaponID;
        private DamageType _damageType;
        private float _speed = 20f;
        private bool _isPaused;

        private readonly List<Renderer> _meshRenderers = new List<Renderer>(2);
        private MaterialPropertyBlock _propBlock;
        private float _targetMagicBlend;
        private float _currentMagicBlend;

        public bool IsIdle => currentState == State.Orbiting;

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
            _isPaused = PauseManager.IsPaused;
            PauseManager.Register(this);
            ApplyMagicShaderValue(_currentMagicBlend);
        }

        private void OnDisable()
        {
            PauseManager.Unregister(this);
        }

        public void ForceIdleState()
        {
            currentState = State.Orbiting;
            _targetEnemy = null;
            _targetDamageable = null;
        }

        public void SetMagicMode(bool active, bool instant = false)
        {
            _targetMagicBlend = active ? 1f : 0f;

            if (instant)
            {
                _currentMagicBlend = _targetMagicBlend;
                ApplyMagicShaderValue(_currentMagicBlend);
            }
        }

        public void UpdateOrbitPosition(Vector3 pos)
        {
            _targetOrbitPos = pos;
        }

        public void Fire(Transform enemy, IDamageable targetDamageable, float dmg, WeaponData.ImpactEffects fx, int wID, DamageType dType, float flightSpeed)
        {
            _targetEnemy = enemy;
            _targetDamageable = targetDamageable;

            _damage = dmg;
            _effects = fx;
            _weaponID = wID;
            _damageType = dType;
            _speed = flightSpeed > 0f ? flightSpeed : 20f;

            currentState = State.Attacking;
        }

        private void Update()
        {
            if (_isPaused) return;

            float dt = Time.deltaTime;

            if (!Mathf.Approximately(_currentMagicBlend, _targetMagicBlend))
            {
                _currentMagicBlend = Mathf.MoveTowards(_currentMagicBlend, _targetMagicBlend, magicBlendSpeed * dt);
                ApplyMagicShaderValue(_currentMagicBlend);
            }

            visualTransform.Rotate(rotationSpeed * dt);

            switch (currentState)
            {
                case State.Orbiting:
                    transform.position = Vector3.Lerp(transform.position, _targetOrbitPos, 15f * dt);
                    break;

                case State.Attacking:
                    if (_targetEnemy == null || !_targetEnemy.gameObject.activeInHierarchy)
                    {
                        currentState = State.Returning;
                        return;
                    }

                    Vector3 aimPoint = _targetEnemy.position + Vector3.up;
                    Vector3 toTarget = aimPoint - transform.position;
                    if (toTarget.sqrMagnitude <= 1.0f)
                    {
                        ApplyDamage(_targetDamageable);
                        currentState = State.Returning;
                        return;
                    }

                    transform.position += toTarget.normalized * (_speed * dt);
                    break;

                case State.Returning:
                    Vector3 toOrbit = _targetOrbitPos - transform.position;
                    float returnDist = _speed * dt;

                    if (toOrbit.sqrMagnitude <= returnDist * returnDist)
                    {
                        transform.position = _targetOrbitPos;
                        currentState = State.Orbiting;
                    }
                    else
                    {
                        transform.position += toOrbit.normalized * returnDist;
                    }
                    break;
            }
        }

        private void ApplyMagicShaderValue(float value)
        {
            if (_propBlock == null || _meshRenderers.Count == 0) return;

            for (int i = 0; i < _meshRenderers.Count; i++)
            {
                Renderer r = _meshRenderers[i];
                r.GetPropertyBlock(_propBlock);
                _propBlock.SetFloat(MagicModeId, value);
                r.SetPropertyBlock(_propBlock);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isPaused || currentState != State.Attacking) return;

            if (DamageableRegistry.TryGet(other, out IDamageable dmg, out _))
            {
                ApplyDamage(dmg);
                currentState = State.Returning;
            }
        }

        private void ApplyDamage(IDamageable dmg)
        {
            bool isCrit = Random.Range(0f, 100f) <= _effects.critChance;
            dmg.TakeDamage(_damage, isCrit, _damageType);
            dmg.ApplyEffects(_effects, _weaponID);
        }

        public void OnPause() => _isPaused = true;
        public void OnResume() => _isPaused = false;
    }
}