namespace FeltHat.Spirecraft.Scripts.Domain.Multiplayer
{
    /// <summary>
    /// Domain rule for command ownership.
    /// </summary>
    public static class RunOwnershipPolicy
    {
        public static bool ShouldExecuteLocally(bool isMultiplayer, bool isHostAuthority)
        {
            if (!isMultiplayer)
            {
                return true;
            }

            return isHostAuthority;
        }
    }
}

