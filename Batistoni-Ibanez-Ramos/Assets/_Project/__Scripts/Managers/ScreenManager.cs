using System.Collections.Generic;
using UnityEngine;

namespace PatronesAplicados
{
    public class ScreenManager : MonoBehaviour
    {
        public static ScreenManager Instance { get; private set; }

        [Header("Estado de la Pila (Solo Lectura)")]
        [SerializeField] private int stackCountDebug;
        [SerializeField] private string activeScreenDebug;

        private readonly Stack<IScreen> _screenStack = new Stack<IScreen>(8);

        public IScreen CurrentScreen => _screenStack.Count > 0 ? _screenStack.Peek() : null;
        public int StackCount => _screenStack.Count;
        public bool IsBaseScreenActive => _screenStack.Count <= 1;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                _screenStack.Clear();
                Instance = null;
            }
        }

        public void Push(IScreen newScreen)
        {
            if (newScreen == null) return;
            if (_screenStack.Count > 0 && ReferenceEquals(_screenStack.Peek(), newScreen)) return;

            if (_screenStack.Count > 0)
            {
                _screenStack.Peek().Deactivate();
            }

            _screenStack.Push(newScreen);
            newScreen.Activate();
            SyncDebug();
        }

        public void Pop()
        {
            if (_screenStack.Count <= 1) return;

            IScreen closedScreen = _screenStack.Pop();
            closedScreen.Free();

            _screenStack.Peek().Activate();
            SyncDebug();
        }

        public bool TryPopWithBack()
        {
            if (_screenStack.Count <= 1) return false;
            if (!_screenStack.Peek().CanCloseWithBack) return false;

            Pop();
            return true;
        }

        public void PushExclusive(IScreen newScreen)
        {
            if (newScreen == null) return;

            if (_screenStack.Count == 1)
            {
                _screenStack.Peek().Deactivate();
            }
            else
            {
                while (_screenStack.Count > 1)
                {
                    _screenStack.Pop().Free();
                }
            }

            _screenStack.Push(newScreen);
            newScreen.Activate();
            SyncDebug();
        }

        public void PopToBase()
        {
            if (_screenStack.Count <= 1) return;

            while (_screenStack.Count > 1)
            {
                IScreen closedScreen = _screenStack.Pop();
                closedScreen.Free();
            }

            _screenStack.Peek().Activate();
            SyncDebug();
        }

        public void ClearStack(bool freeScreens = true)
        {
            while (_screenStack.Count > 0)
            {
                IScreen screen = _screenStack.Pop();
                if (freeScreens)
                {
                    screen.Free();
                }
            }
            SyncDebug();
        }

        private void SyncDebug()
        {
            stackCountDebug = _screenStack.Count;
            activeScreenDebug = _screenStack.Count > 0 ? _screenStack.Peek().GetType().Name : "None";
        }
    }
}