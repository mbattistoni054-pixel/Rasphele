using PatronesAplicados;
using PatronesAplicados.RealImplementation;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuPause : MonoBehaviour
{
    [Header("Pantallas del Menú de Pausa (UIScreen)")]
    [Tooltip("Arrastra aquí el UIScreen del objeto 'Panel Pause' (hijo de Canvas Pause).")]
    [SerializeField] private UIScreen pauseScreen;

    [Tooltip("Arrastra aquí el UIScreen del panel 'Options' (NO el botón).")]
    [SerializeField] private UIScreen optionsScreen;

    [Tooltip("Arrastra aquí el UIScreen del panel 'Controls' (NO el botón).")]
    [SerializeField] private UIScreen controlsScreen;

    public UIScreen PauseScreen => pauseScreen;

    private void Awake()
    {
        pauseScreen.Free();
        optionsScreen.Free();
        controlsScreen.Free();
    }

    public void OpenPause()
    {
        ScreenManager.Instance.Push(pauseScreen);
    }

    public void OpenOptions()
    {
        ScreenManager.Instance.Push(optionsScreen);
    }

    public void OpenControls()
    {
        ScreenManager.Instance.Push(controlsScreen);
    }

    public void Back()
    {
        ScreenManager.Instance.Pop();
    }

    public void ResumeGame()
    {
        ScreenManager.Instance.PopToBase();
    }

    public void ChangeScene()
    {
        ScreenManager.Instance.ClearStack(false);
        PauseManager.ClearAll();
        DamageableRegistry.Clear();
        SceneManager.LoadScene("Main Menu");
    }
}