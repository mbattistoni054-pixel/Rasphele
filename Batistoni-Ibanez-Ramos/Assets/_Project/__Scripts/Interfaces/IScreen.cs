namespace PatronesAplicados
{
    public interface IScreen
    {
        bool CanCloseWithBack { get; }
        void Activate();
        void Deactivate();
        void Free();
    }
}