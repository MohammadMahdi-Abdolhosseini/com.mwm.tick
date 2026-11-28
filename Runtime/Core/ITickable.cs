namespace Mwm.Tick
{
    public interface ITickable
    {
        bool IsActive { get; }

        /// <param name="deltaTime">Elapsed simulation time in seconds since registration or the previous tick.</param>
        void Tick(float deltaTime);
    }
}
