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
        int Phase1OrbCount { get; }
        int Phase2OrbCount { get; }
        float TimeBetweenOrbs { get; }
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
        public IEnumerator Execute(IBossOrbShooter shooter)
        {
            if (shooter == null) yield break;

            shooter.TriggerShootAnimation();

            int orbsToShoot = Mathf.Max(1, shooter.Phase1OrbCount);
            float finalDamage = shooter.FinalOrbDamage;

            for (int i = 0; i < orbsToShoot; i++)
            {
                while (shooter.IsPausedState) yield return null;
                if (!shooter.CanContinueAttacking) break;

                Vector3 spawnOrigin = shooter.GetFireOrigin();
                Vector3 aimDirection = ((shooter.TargetPlayer.position + Vector3.up) - spawnOrigin).normalized;
                if (aimDirection == Vector3.zero) aimDirection = Vector3.forward;

                Quaternion rot = Quaternion.LookRotation(aimDirection);
                NEWBossOrb orbScript = ProjectilePoolManager.Instance.GetProjectile<NEWBossOrb>(
                    shooter.OrbPrefab,
                    spawnOrigin,
                    rot);

                orbScript.Setup(finalDamage);

                yield return shooter.WaitPausable(shooter.TimeBetweenOrbs);
            }
        }
    }


    public sealed class ConeSpreadOrbStrategy : IBossOrbAttackStrategy
    {
        private readonly int _orbsPerCone;
        private readonly float _totalSpreadAngle;
        private readonly float _delayBetweenVolleys;

        public ConeSpreadOrbStrategy(int orbsPerCone = 5, float totalSpreadAngle = 50f, float delayBetweenVolleys = 0.55f)
        {
            _orbsPerCone = Mathf.Max(3, orbsPerCone);
            _totalSpreadAngle = Mathf.Clamp(totalSpreadAngle, 10f, 160f);
            _delayBetweenVolleys = Mathf.Max(0.15f, delayBetweenVolleys);
        }

        public IEnumerator Execute(IBossOrbShooter shooter)
        {
            if (shooter == null) yield break;

            int volleys = Mathf.Max(2, Mathf.CeilToInt((float)shooter.Phase2OrbCount / _orbsPerCone));
            float finalDamage = shooter.FinalOrbDamage;
            float halfAngle = _totalSpreadAngle * 0.5f;

            for (int v = 0; v < volleys; v++)
            {
                while (shooter.IsPausedState) yield return null;
                if (!shooter.CanContinueAttacking) break;

                shooter.TriggerShootAnimation();

                Vector3 spawnOrigin = shooter.GetFireOrigin();
                Vector3 aimDirection = ((shooter.TargetPlayer.position + Vector3.up) - spawnOrigin).normalized;
                if (aimDirection == Vector3.zero) aimDirection = Vector3.forward;

                Quaternion baseRotation = Quaternion.LookRotation(aimDirection);

                for (int i = 0; i < _orbsPerCone; i++)
                {
                    float t = (float)i / (_orbsPerCone - 1);
                    float yawOffset = Mathf.Lerp(-halfAngle, halfAngle, t);
                    Quaternion coneRotation = Quaternion.AngleAxis(yawOffset, Vector3.up) * baseRotation;

                    NEWBossOrb orbScript = ProjectilePoolManager.Instance.GetProjectile<NEWBossOrb>(
                        shooter.OrbPrefab,
                        spawnOrigin,
                        coneRotation);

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