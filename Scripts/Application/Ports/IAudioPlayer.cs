namespace FeltHat.Spirecraft.Scripts.Application.Ports
{
    /// <summary>
    /// Audio playback seam for one-shot cues.
    /// </summary>
    public interface IAudioPlayer
    {
        void PlayOneShot(string cueIdOrPath);
    }
}
