using UnityEngine;
using UnityEngine.SceneManagement;

namespace MathHighLow.Services
{
    [RequireComponent(typeof(AudioSource))]
    public class PersistentGameMusic : MonoBehaviour
    {
        private static PersistentGameMusic instance;
        private AudioSource musicSource;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            musicSource = GetComponent<AudioSource>();
            SceneManager.sceneLoaded += HandleSceneLoaded;

            if (!musicSource.isPlaying)
                musicSource.Play();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "MainMenu")
                Destroy(gameObject);
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (instance == this)
                instance = null;
        }
    }
}
