using System;
using UnityEngine;

namespace PatronesAplicados
{
    public class UIScreen : MonoBehaviour, IScreen
    {
        [Tooltip("Si está marcado, este panel se oculta cuando otra pantalla (ej. Opciones) se apila encima.")]
        [SerializeField] private bool hideOnDeactivate = true;

        [Tooltip("Si está marcado, el jugador puede cerrar esta pantalla o volver atrás con la tecla Escape (ej. Pausa, Opciones, Controles). Desmárcalo en Cofres, Mejoras, Victoria y Derrota.")]
        [SerializeField] private bool allowEscapeBack = true;

        [Tooltip("Paneles extra que deben prenderse y apagarse junto con esta pantalla (ej. el panel de inventario en Pausa).")]
        [SerializeField] private GameObject[] linkedPanels = Array.Empty<GameObject>();

        public bool CanCloseWithBack => allowEscapeBack;
        public event Action OnActivated;

        public void Activate()
        {
            SetScreenActive(true);
            OnActivated?.Invoke();
        }

        public void Deactivate()
        {
            if (hideOnDeactivate)
            {
                SetScreenActive(false);
            }
        }

        public void Free()
        {
            SetScreenActive(false);
        }

        private void SetScreenActive(bool isActive)
        {
            gameObject.SetActive(isActive);

            for (int i = 0; i < linkedPanels.Length; i++)
            {
                linkedPanels[i].SetActive(isActive);
            }
        }
    }
}