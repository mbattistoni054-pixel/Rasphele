using System;
using System.Collections.Generic;
using PatronesAplicados.RealImplementation;

namespace PatronesAplicados
{
    public readonly struct DoTProfile
    {
        public readonly int EffectTypeId;
        public readonly DamageType DamageType;
        public readonly float Duration;
        public readonly float TickInterval;
        public readonly bool ScalesWithCurrentHealth;
        public readonly bool IsBleedVisual;

        public DoTProfile(int effectTypeId, DamageType damageType, float duration = 3f, float tickInterval = 1f, bool scalesWithCurrentHealth = false, bool isBleedVisual = false)
        {
            EffectTypeId = effectTypeId;
            DamageType = damageType;
            Duration = duration;
            TickInterval = tickInterval;
            ScalesWithCurrentHealth = scalesWithCurrentHealth;
            IsBleedVisual = isBleedVisual;
        }

        public static readonly DoTProfile Burn = new DoTProfile(1, DamageType.Fuego, 3f, 1f, false, false);
        public static readonly DoTProfile Bleed = new DoTProfile(2, DamageType.Fisico, 3f, 1f, true, true);
        public static readonly DoTProfile Poison = new DoTProfile(3, DamageType.Veneno, 3f, 1f, false, false);
    }

    public readonly struct StatusEffectContext
    {
        public readonly float CurrentHealth;
        public readonly Action<float, bool, DamageType, bool> DealDamageCallback;
        public readonly Action RecalculateSpeedCallback;
        public readonly Action<bool> StunStateChangedCallback;

        public StatusEffectContext(float currentHealth, Action<float, bool, DamageType, bool> dealDamageCallback, Action recalculateSpeedCallback, Action<bool> stunStateChangedCallback)
        {
            CurrentHealth = currentHealth;
            DealDamageCallback = dealDamageCallback;
            RecalculateSpeedCallback = recalculateSpeedCallback;
            StunStateChangedCallback = stunStateChangedCallback;
        }
    }

    public static class StatusEffectPool<T> where T : class, IStatusEffect, new()
    {
        private static readonly Stack<T> _pool = new Stack<T>(64);

        public static T Get() => _pool.Count > 0 ? _pool.Pop() : new T();

        public static void Release(T instance)
        {
            if (instance != null) _pool.Push(instance);
        }
    }

    public class DamageOverTimeEffect : IStatusEffect
    {
        public int EffectTypeId => _profile.EffectTypeId;
        public int SourceId { get; private set; }
        public bool IsExpired => _timeLeft <= 0f;

        private DoTProfile _profile;
        private float _value;
        private float _timeLeft;
        private float _tickTimer;

        public DamageOverTimeEffect Setup(in DoTProfile profile, int sourceWeaponId, float value)
        {
            _profile = profile;
            SourceId = sourceWeaponId;
            _value = value;
            _timeLeft = profile.Duration;
            _tickTimer = profile.TickInterval;
            return this;
        }

        public void Refresh(float newValue, float newDuration)
        {
            _value = newValue;
            _timeLeft = newDuration;
        }

        public void OnApply(in StatusEffectContext context) { }

        public void Tick(float deltaTime, in StatusEffectContext context)
        {
            _timeLeft -= deltaTime;
            _tickTimer -= deltaTime;

            if (_tickTimer <= 0f)
            {
                _tickTimer += _profile.TickInterval;
                float dmg = _profile.ScalesWithCurrentHealth
                    ? context.CurrentHealth * (_value / 100f)
                    : _value;

                context.DealDamageCallback?.Invoke(dmg, false, _profile.DamageType, _profile.IsBleedVisual);
            }
        }

        public void OnExpire(in StatusEffectContext context) { }

        public void ModifySpeed(ref float currentSpeed, float baseSpeed) { }

        public void ReleaseToPool() => StatusEffectPool<DamageOverTimeEffect>.Release(this);
    }

    public class SlowStatusEffect : IStatusEffect
    {
        public const int TypeId = 100;

        public int EffectTypeId => TypeId;
        public int SourceId { get; private set; }
        public bool IsExpired => _timeLeft <= 0f;

        private float _speedReduction;
        private float _timeLeft;

        public SlowStatusEffect Setup(int stackInstanceId, float speedReduction, float duration)
        {
            SourceId = stackInstanceId;
            _speedReduction = speedReduction;
            _timeLeft = duration;
            return this;
        }

        public void OnApply(in StatusEffectContext context)
        {
            context.RecalculateSpeedCallback?.Invoke();
        }

        public void Tick(float deltaTime, in StatusEffectContext context)
        {
            _timeLeft -= deltaTime;
        }

        public void OnExpire(in StatusEffectContext context)
        {
            context.RecalculateSpeedCallback?.Invoke();
        }

        public void ModifySpeed(ref float currentSpeed, float baseSpeed)
        {
            currentSpeed -= _speedReduction;
        }

        public void ReleaseToPool() => StatusEffectPool<SlowStatusEffect>.Release(this);
    }

    public class StunStatusEffect : IStatusEffect
    {
        public const int TypeId = 200;

        public int EffectTypeId => TypeId;
        public int SourceId => 0;
        public bool IsExpired => _timeLeft <= 0f;

        private float _timeLeft;

        public StunStatusEffect Setup(float duration)
        {
            _timeLeft = duration;
            return this;
        }

        public void OnApply(in StatusEffectContext context)
        {
            context.StunStateChangedCallback?.Invoke(true);
        }

        public void Tick(float deltaTime, in StatusEffectContext context)
        {
            _timeLeft -= deltaTime;
        }

        public void OnExpire(in StatusEffectContext context)
        {
            context.StunStateChangedCallback?.Invoke(false);
        }

        public void ModifySpeed(ref float currentSpeed, float baseSpeed) { }

        public void ReleaseToPool() => StatusEffectPool<StunStatusEffect>.Release(this);
    }
}