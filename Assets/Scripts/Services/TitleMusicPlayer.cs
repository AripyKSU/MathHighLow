using System.Collections;
using UnityEngine;

namespace MathHighLow.Services
{
    [RequireComponent(typeof(AudioSource))]
    public class TitleMusicPlayer : MonoBehaviour
    {
        private IEnumerator Start()
        {
            AudioSource source = GetComponent<AudioSource>();
            if (source.clip != null && source.clip.loadState == AudioDataLoadState.Unloaded)
                source.clip.LoadAudioData();

            while (source.clip != null && source.clip.loadState == AudioDataLoadState.Loading)
                yield return null;

            yield return null;
            if (!source.isPlaying)
                source.Play();
        }
    }
}
