namespace FeltHat.Spirecraft.Scripts.Application.Ports
{
    /// <summary>
    /// Deterministic RNG seam for application/domain policies.
    /// </summary>
    public interface IRngProvider
    {
        int Next(int minInclusive, int maxExclusive);
        double NextDouble();
        void Reseed(int seed);
    }
}
