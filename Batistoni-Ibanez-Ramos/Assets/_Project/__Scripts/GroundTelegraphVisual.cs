using System.Collections.Generic;
using UnityEngine;

namespace PatronesAplicados.RealImplementation
{

    public class GroundTelegraphVisual : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int ChargeProgressId = Shader.PropertyToID("_ChargeProgress");

        private static readonly Dictionary<GameObject, GroundTelegraphVisual> PooledCache =
            new Dictionary<GameObject, GroundTelegraphVisual>(32);

        private Renderer _renderer;
        private MaterialPropertyBlock _propBlock;
        private Color _defaultColor = new Color(1.5f, 0.35f, 0.05f, 1f);
        private Color _currentColor;
        private float _currentProgress;
        private bool _isInitialized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticCache()
        {
            PooledCache.Clear();
        }
        
        private void Awake()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (_isInitialized) return;
            _isInitialized = true;

            _renderer = GetComponentInChildren<Renderer>(true);
            _propBlock = new MaterialPropertyBlock();

            if (_renderer != null && _renderer.sharedMaterial != null)
            {
                Material mat = _renderer.sharedMaterial;
                if (mat.HasProperty(BaseColorId))
                    _defaultColor = mat.GetColor(BaseColorId);
                else if (mat.HasProperty(ColorId))
                    _defaultColor = mat.GetColor(ColorId);
            }

            _currentColor = _defaultColor;
        }


        public static GroundTelegraphVisual SpawnPooled(
            GameObject prefab,
            Vector3 impactPoint,
            Vector3 impactNormal,
            float radius,
            float heightScale,
            Color color,
            float surfaceOffset = 0.05f)
        {
            if (prefab == null) return null;

            Vector3 normal = impactNormal.sqrMagnitude > 0.0001f ? impactNormal.normalized : Vector3.up;
            Vector3 pos = impactPoint + (normal * surfaceOffset);
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, normal);

            GameObject obj = VfxPoolManager.Instance.GetVfx(prefab, pos, rot, 0f);

            if (!PooledCache.TryGetValue(obj, out GroundTelegraphVisual visual) || visual == null)
            {
                if (!obj.TryGetComponent(out visual))
                {
                    visual = obj.AddComponent<GroundTelegraphVisual>();
                }
                PooledCache[obj] = visual;
            }

            visual.Configure(radius, heightScale, color, 0f);
            return visual;
        }

        public void ReleaseToPool()
        {
            if (VfxPoolManager.Instance != null)
            {
                VfxPoolManager.Instance.ReturnVfx(gameObject);
            }
        }

        public void Configure(float radius, float heightScale, Color color, float initialProgress = 0f)
        {
            EnsureInitialized();

            float diameter = Mathf.Max(0.1f, radius * 2f);
            transform.localScale = new Vector3(diameter, heightScale, diameter);

            _currentColor = color;
            _currentProgress = Mathf.Clamp01(initialProgress);
            ApplyProperties();
        }

        public void ConfigureWithDefaultColor(float radius, float heightScale, float initialProgress = 0f)
        {
            EnsureInitialized();
            Configure(radius, heightScale, _defaultColor, initialProgress);
        }

        public void PlaceOnGround(Vector3 groundPoint, Vector3 groundNormal, float surfaceOffset = 0.05f)
        {
            Vector3 normal = groundNormal.sqrMagnitude > 0.0001f ? groundNormal.normalized : Vector3.up;
            transform.position = groundPoint + (normal * surfaceOffset);
            transform.rotation = Quaternion.FromToRotation(Vector3.up, normal);
        }

        public void SetProgress(float normalizedProgress)
        {
            EnsureInitialized();

            float clamped = Mathf.Clamp01(normalizedProgress);
            if (Mathf.Approximately(_currentProgress, clamped)) return;

            _currentProgress = clamped;
            ApplyProperties();
        }

        public void SetColor(Color color)
        {
            EnsureInitialized();

            _currentColor = color;
            ApplyProperties();
        }

        public void SetVisible(bool visible)
        {
            if (gameObject.activeSelf != visible)
            {
                gameObject.SetActive(visible);
            }
        }

        private void ApplyProperties()
        {
            if (_renderer == null) return;

            _renderer.GetPropertyBlock(_propBlock);
            _propBlock.SetColor(BaseColorId, _currentColor);
            _propBlock.SetColor(ColorId, _currentColor);
            _propBlock.SetFloat(ChargeProgressId, _currentProgress);
            _renderer.SetPropertyBlock(_propBlock);
        }
    }
}