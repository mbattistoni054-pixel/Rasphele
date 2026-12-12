using System.Collections;
using UnityEngine;
using PatronesAplicados.RealImplementation;

namespace PatronesAplicados
{
    public interface IBossOrbShooter
    {
        Vector3 GetFireOrigin();
        Transform TargetPlayer { get; }
        GameObject OrbPrefab { get; }
        float FinalOrbDamage { get; }
        bool CanContinueAttacking { get; }
        bool IsPausedState { get; }
        IEnumerator WaitPausable(float seconds);
        void TriggerShootAnimation();
    }

    public interface IBossOrbAttackStrategy
    {
        IEnumerator Execute(IBossOrbShooter shooter);
    }

    public sealed class DirectBurstOrbStrategy : IBossOrbAttackStrategy
    {
        private readonly int _orbCount;
        private readonly float _timeBetweenOrbs;

        public DirectBurstOrbStrategy(int orbCount, float timeBetweenOrbs)
        {
            _orbCount = Mathf.Max(1, orbCount);
            _timeBetweenOrbs = Mathf.Max(0.05f, timeBetweenOrbs);
        }

        public IEnumerator Execute(IBossOrbShooter shooter)
        {
            if (shooter == null) yield break;

            shooter.TriggerShootAnimation();
            float finalDamage = shooter.FinalOrbDamage;

            for (int i = 0; i < _orbCount; i++)
            {
                while (shooter.IsPausedState) yield return null;
                if (!shooter.CanContinueAttacking) break;

                Vector3 spawnOrigin = shooter.GetFireOrigin();
                Vector3 aimDirection = ((shooter.TargetPlayer.position + Vector3.up) - spawnOrigin).normalized;
                if (aimDirection == Vector3.zero) aimDirection = Vector3.forward;

                Quaternion rot = Quaternion.LookRotation(aimDirection);
                NEWBossOrb orbScript = ProjectilePoolManager.Instance.GetProjectile<NEWBossOrb>(shooter.OrbPrefab, spawnOrigin, rot);

                orbScript.Setup(finalDamage);

                if (i < _orbCount - 1)
                {
                    yield return shooter.WaitPausable(_timeBetweenOrbs);
                }
            }
        }
    }

    public sealed class ConeSpreadOrbStrategy : IBossOrbAttackStrategy
    {
        private readonly int _totalOrbs;
        private readonly int _maxOrbsPerCone;
        private readonly float _totalSpreadAngle;
        private readonly float _delayBetweenVolleys;

        public ConeSpreadOrbStrategy(int totalOrbs, int maxOrbsPerCone = 5, float totalSpreadAngle = 50f, float delayBetweenVolleys = 0.55f)
        {
            _totalOrbs = Mathf.Max(1, totalOrbs);
            _maxOrbsPerCone = Mathf.Max(1, maxOrbsPerCone);
            _totalSpreadAngle = Mathf.Clamp(totalSpreadAngle, 10f, 160f);
            _delayBetweenVolleys = Mathf.Max(0.15f, delayBetweenVolleys);
        }

        public IEnumerator Execute(IBossOrbShooter shooter)
        {
            if (shooter == null) yield break;

            int volleys = Mathf.CeilToInt((float)_totalOrbs / _maxOrbsPerCone);
            int remainingOrbs = _totalOrbs;
            float finalDamage = shooter.FinalOrbDamage;
            float halfAngle = _totalSpreadAngle * 0.5f;

            for (int v = 0; v < volleys; v++)
            {
                while (shooter.IsPausedState) yield return null;
                if (!shooter.CanContinueAttacking) break;

                int volleysLeft = volleys - v;
                int orbsInThisVolley = Mathf.CeilToInt((float)remainingOrbs / volleysLeft);
                remainingOrbs -= orbsInThisVolley;

                shooter.TriggerShootAnimation();

                Vector3 spawnOrigin = shooter.GetFireOrigin();
                Vector3 aimDirection = ((shooter.TargetPlayer.position + Vector3.up) - spawnOrigin).normalized;
                if (aimDirection == Vector3.zero) aimDirection = Vector3.forward;

                Quaternion baseRotation = Quaternion.LookRotation(aimDirection);

                for (int i = 0; i < orbsInThisVolley; i++)
                {
                    float yawOffset = orbsInThisVolley > 1
                        ? Mathf.Lerp(-halfAngle, halfAngle, (float)i / (orbsInThisVolley - 1))
                        : 0f;

                    Quaternion coneRotation = Quaternion.AngleAxis(yawOffset, Vector3.up) * baseRotation;

                    NEWBossOrb orbScript = ProjectilePoolManager.Instance.GetProjectile<NEWBossOrb>(shooter.OrbPrefab, spawnOrigin, coneRotation);

                    orbScript.Setup(finalDamage);
                }

                if (v < volleys - 1)
                {
                    yield return shooter.WaitPausable(_delayBetweenVolleys);
                }
            }
        }
    }
}