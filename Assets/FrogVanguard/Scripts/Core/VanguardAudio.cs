using UnityEngine;
namespace EmeraldFalls
{
    public sealed class VanguardAudio : MonoBehaviour
    {
        public static VanguardAudio Instance {get;private set;}
        public bool MusicEnabled {get;private set;}
        public float MusicVolume {get;private set;}
        public float EffectsVolume {get;private set;}
        public AudioSource MusicSource {get;private set;}
        AudioSource ambience,world,ui;
        VanguardConfig config;
        const string Prefix="FrogVanguard.Audio.";
        public void Initialize(VanguardConfig value)
        {
            Instance=this;config=value;
            MusicSource=gameObject.AddComponent<AudioSource>();MusicSource.loop=true;MusicSource.ignoreListenerPause=true;MusicSource.clip=config.music;
            ambience=gameObject.AddComponent<AudioSource>();ambience.loop=true;ambience.clip=config.ambience;
            world=gameObject.AddComponent<AudioSource>();ui=gameObject.AddComponent<AudioSource>();ui.ignoreListenerPause=true;
            ReloadPreferences();
            if(MusicSource.clip)MusicSource.Play();
            if(ambience.clip)ambience.Play();
        }
        public void ReloadPreferences()
        {
            MusicEnabled=PlayerPrefs.GetInt(Prefix+"Enabled",1)==1;
            MusicVolume=Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix+"Music",.55f));
            EffectsVolume=Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix+"Effects",.65f));Apply();
        }
        public void SetMusicEnabled(bool value){MusicEnabled=value;Save();}
        public void SetMusicVolume(float value){MusicVolume=Mathf.Clamp01(value);Save();}
        public void SetEffectsVolume(float value){EffectsVolume=Mathf.Clamp01(value);Save();}
        void Save(){PlayerPrefs.SetInt(Prefix+"Enabled",MusicEnabled?1:0);PlayerPrefs.SetFloat(Prefix+"Music",MusicVolume);PlayerPrefs.SetFloat(Prefix+"Effects",EffectsVolume);PlayerPrefs.Save();Apply();}
        void Apply()
        {
            if(!MusicSource)return;
            MusicSource.volume=MusicEnabled?MusicVolume*.7f:0;
            ambience.volume=EffectsVolume*.22f;world.volume=EffectsVolume;ui.volume=EffectsVolume*.55f;
        }
        public void SetMenu(bool menu){if(ambience)ambience.volume=menu?EffectsVolume*.12f:EffectsVolume*.22f;}
        public static void Play(string name,float volume=.7f,bool menu=false)
        {
            if(!Instance||Instance.config.eventSounds==null)return;
            foreach(var clip in Instance.config.eventSounds)
                if(clip&&clip.name==name){(menu?Instance.ui:Instance.world).PlayOneShot(clip,volume);return;}
        }
    }
}
