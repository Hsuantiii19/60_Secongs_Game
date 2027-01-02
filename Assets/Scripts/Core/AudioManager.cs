using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatchUp
{
    public static class AudioKeys
    {
        public const string Menu = "bgm_menu";
        public const string Scavenge = "bgm_scavenge";
        public const string Classroom = "bgm_classroom";
        public const string Victory = "bgm_victory";
        public const string GameOver = "bgm_gameover";
        public const string Alarm = "sfx_alarm";
        public const string Click = "sfx_click";
        public const string Pickup = "sfx_pickup";
        public const string DrawerOpen = "sfx_drawer_open";
        public const string DrawerClose = "sfx_drawer_close";
        public const string FridgeOpen = "sfx_fridge_open";
        public const string FridgeClose = "sfx_fridge_close";
        public const string Drawer = DrawerOpen;
        public const string Fridge = FridgeOpen;
        public const string Heartbeat = "sfx_heartbeat";
        public const string DoorClose = "sfx_door_close";
        public const string Bus = "sfx_bus";
        public const string SchoolBell = "sfx_school_bell";
        public const string Chalk = "sfx_chalk";
        public const string Typing = "sfx_typing";
        public const string Success = "sfx_success";
        public const string Fail = "sfx_fail";
        public const string Stamp = "sfx_stamp";
        public const string CardFlip = "sfx_card_flip";
    }

    public sealed class AudioManager : MonoBehaviour
    {
        private const string BgmVolumePref = "CatchUp.BgmVolume";
        private const string SfxVolumePref = "CatchUp.SfxVolume";

        public static AudioManager Instance { get; private set; }
        public float BgmVolume => bgm.volume;
        public float SfxVolume => sfx.volume;

        private AudioSource bgm;
        private AudioSource sfx;
        private AudioListener activeListener;
        private AudioListener fallbackListener;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance == null)
                new GameObject(nameof(AudioManager)).AddComponent<AudioManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            bgm = CreateSource(BgmVolumePref);
            sfx = CreateSource(SfxVolumePref);
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        private void OnDestroy()
        {
            if (Instance != this)
                return;

            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            Instance = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => EnsureListener();
        private void OnSceneUnloaded(Scene scene) => EnsureListener();

        private void LateUpdate()
        {
            if (activeListener == null || !activeListener.isActiveAndEnabled)
                EnsureListener();
        }

        private void EnsureListener()
        {
            AudioListener[] listeners = FindObjectsByType<AudioListener>();
            AudioListener preferred = Camera.main != null ? Camera.main.GetComponent<AudioListener>() : null;
            if (preferred == null || !preferred.isActiveAndEnabled)
            {
                preferred = null;
                foreach (AudioListener listener in listeners)
                {
                    if (listener != fallbackListener && listener.isActiveAndEnabled)
                    {
                        preferred = listener;
                        break;
                    }
                }
            }

            if (preferred == null)
            {
                if (fallbackListener == null)
                    fallbackListener = gameObject.AddComponent<AudioListener>();
                preferred = fallbackListener;
            }

            foreach (AudioListener listener in listeners)
            {
                if (listener != preferred && listener.isActiveAndEnabled)
                    listener.enabled = false;
            }

            preferred.enabled = true;
            activeListener = preferred;
        }

        public void SetBgmVolume(float volume) => SetVolume(bgm, BgmVolumePref, volume);
        public void SetSfxVolume(float volume) => SetVolume(sfx, SfxVolumePref, volume);

        public void PlayBgm(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                return;

            AudioClip clip = Resources.Load<AudioClip>("Audio/BGM/" + key);
            if (clip == null || (bgm.clip == clip && bgm.isPlaying))
                return;

            bgm.pitch = 1f;
            bgm.clip = clip;
            bgm.loop = key == AudioKeys.Menu || key == AudioKeys.Scavenge || key == AudioKeys.Classroom;
            bgm.Play();
        }

        public void StopBgm() => bgm.Stop();

        internal void CueScavengingWarning()
        {
            if (bgm.isPlaying && bgm.clip.name == AudioKeys.Scavenge)
                bgm.pitch = 1.08f;

            PlaySfx(AudioKeys.Heartbeat);
        }

        public void PlaySfx(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                return;

            AudioClip clip = Resources.Load<AudioClip>("Audio/SFX/" + key);
            if (clip != null)
                sfx.PlayOneShot(clip);
        }

        private AudioSource CreateSource(string volumePref)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(volumePref, 1f));
            return source;
        }

        private static void SetVolume(AudioSource source, string pref, float volume)
        {
            source.volume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(pref, source.volume);
            PlayerPrefs.Save();
        }
    }
}
