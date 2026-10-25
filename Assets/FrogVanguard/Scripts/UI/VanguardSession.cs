using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace EmeraldFalls
{
    /// <summary>Single owner of menu state, gameplay time and persistent audio.</summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class VanguardSession : MonoBehaviour
    {
        public enum Page { Gameplay, Main, Pause, Settings, Controls, Complete, Defeat, Confirmation, Loading }
        public VanguardConfig config;
        public static VanguardSession Instance { get; private set; }
        public static bool GameplayBlocked => !Instance || Instance.CurrentPage != Page.Gameplay ||
            Time.unscaledTime < Instance.inputReadyAt || Time.unscaledTime < Instance.hitStopUntil;
        public Page CurrentPage { get; private set; } = Page.Loading;
        public bool IsPaused => CurrentPage != Page.Gameplay;
        public bool IsMainScene { get; private set; }
        public EmeraldPlayer Player { get; private set; }
        public VanguardAudio Audio { get; private set; }
        public string Notification { get; private set; }
        public float NotificationRemaining => Mathf.Max(0, notificationUntil - Time.unscaledTime);
        public string CompletionSummary => Player ? Player.Coins + " coins  ·  " + Player.Crystals + " crystals recovered" : "The grove is safe. The falls flow free.";

        Page returnPage = Page.Main;
        float inputReadyAt, hitStopUntil, notificationUntil;
        VanguardMenuView view;
        EventSystem eventSystem;
        bool transition, quitting;
        Action confirmedAction;
        Page confirmationParent;
        public string ConfirmationTitle {get;private set;}
        public string ConfirmationBody {get;private set;}
        public string DefeatReason {get;private set;}="The jungle has one more lesson to teach.";

        void Awake()
        {
            if (Instance && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            if (!config) config = Resources.Load<VanguardConfig>("VanguardConfig");
            if (!config) { Debug.LogError("Frog Vanguard requires a VanguardConfig asset."); enabled = false; return; }
            Audio = gameObject.AddComponent<VanguardAudio>();
            Audio.Initialize(config);
            var input = new GameObject("Vanguard menu navigation", typeof(EventSystem), typeof(InputSystemUIInputModule));
            input.transform.SetParent(transform, false);
            eventSystem = input.GetComponent<EventSystem>();
            input.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            view = gameObject.AddComponent<VanguardMenuView>();
            view.Initialize(this);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void Start() { if (Instance == this) EnterScene(SceneManager.GetActiveScene()); }
        void OnSceneLoaded(Scene scene, LoadSceneMode mode) { if (mode == LoadSceneMode.Single) EnterScene(scene); }
        void EnterScene(Scene scene)
        {
            transition = false;
            Player = FindFirstObjectByType<EmeraldPlayer>();
            IsMainScene = scene.path == config.menuScene || scene.name == Path.GetFileNameWithoutExtension(config.menuScene);
            // A persistent EventSystem keeps keyboard focus intact across scene loads.
            foreach (var system in FindObjectsByType<EventSystem>(FindObjectsSortMode.None))
                if (system != eventSystem)
                {
                    foreach (var module in system.GetComponents<BaseInputModule>()) module.enabled = false;
                    system.enabled = false;
                }
            hitStopUntil = 0;
            SetPage(IsMainScene ? Page.Main : Page.Gameplay);
            Audio.SetMenu(IsMainScene);
        }

        void Update()
        {
            if (Instance != this) return;
            if (!transition && VanguardControls.Pressed(VanguardControls.Pause))
            {
                if (CurrentPage == Page.Settings || CurrentPage == Page.Controls || CurrentPage==Page.Confirmation) Back();
                else if (CurrentPage == Page.Pause) ResumeGame();
                else if (CurrentPage == Page.Gameplay) PauseGame();
            }
            ApplyClock();
            if (!Player && !IsMainScene && !transition) Player = FindFirstObjectByType<EmeraldPlayer>();
            view.Tick();
        }

        void ApplyClock()
        {
            // Hit stop and a user pause never race to restore time. This is the only clock writer.
            Time.timeScale = IsPaused || Time.unscaledTime < hitStopUntil ? 0 : 1;
            AudioListener.pause = IsPaused;
        }
        void SetPage(Page next)
        {
            CurrentPage = next;
            inputReadyAt = Time.unscaledTime + .18f;
            ApplyClock();
            view.Show(next);
        }
        public void PauseGame()
        {
            if (CurrentPage != Page.Gameplay || transition) return;
            SetPage(Page.Pause); VanguardAudio.Play("UI", .5f, true);
        }
        public void ResumeGame()
        {
            if (IsMainScene || transition) return;
            hitStopUntil = 0; SetPage(Page.Gameplay);
        }
        public void OpenSettings()
        {
            if (transition) return;
            returnPage = CurrentPage; Audio.ReloadPreferences(); SetPage(Page.Settings);
        }
        public void OpenControls()
        {
            if (transition) return;
            returnPage = CurrentPage; SetPage(Page.Controls);
        }
        public void Back()
        {
            if(CurrentPage==Page.Confirmation){confirmedAction=null;SetPage(confirmationParent);return;}
            if (CurrentPage != Page.Settings && CurrentPage != Page.Controls) return;
            SetPage(returnPage);
        }
        public void StartGame() { if (!transition) StartCoroutine(LoadScene(config.gameplayScene)); }
        public void ReturnToMenu() { if (!transition) StartCoroutine(LoadScene(config.menuScene)); }
        public void RestartCheckpoint()
        {
            if (transition || !Player) return;
            hitStopUntil = 0;
            Player.Respawn();
            // Optional, bounded message keeps the UI independent of individual enemy subclasses.
            foreach (var enemy in FindObjectsByType<EmeraldEnemy>(FindObjectsSortMode.None))
                enemy.SendMessage("ResetThreat", SendMessageOptions.DontRequireReceiver);
            SetPage(Page.Gameplay); Notify("Checkpoint restarted");
        }
        public void ShowCompletion()
        {
            if (transition) return;
            hitStopUntil = 0; SetPage(Page.Complete); VanguardAudio.Play("Checkpoint", .8f, true);
        }
        public void ShowDefeat(string reason="The jungle has one more lesson to teach.")
        {
            if(transition)return;
            DefeatReason=reason;hitStopUntil=0;SetPage(Page.Defeat);VanguardAudio.Play("Hit",.5f,true);
        }
        public void ShowConfirmation(string title,string body,Action action)
        {
            if(transition)return;
            confirmationParent=CurrentPage;ConfirmationTitle=title;ConfirmationBody=body;confirmedAction=action;SetPage(Page.Confirmation);
        }
        public void Confirm()
        {var action=confirmedAction;confirmedAction=null;action?.Invoke();}
        public void ShowBoss(string name,float normalizedHealth){if(view)view.ShowBoss(name,normalizedHealth);}
        public void HideBoss(){if(view)view.HideBoss();}
        public void QuitGame()
        {
#if UNITY_EDITOR
            Notify("Quit is available in the standalone game.");
#elif UNITY_WEBGL
            Notify("This browser keeps the game open. Close its tab to leave.");
#else
            quitting = true; Time.timeScale = 1; AudioListener.pause = false; Application.Quit();
#endif
        }
        IEnumerator LoadScene(string path)
        {
            if (!Application.CanStreamedLevelBeLoaded(path)) { Notify("Scene unavailable: " + Path.GetFileNameWithoutExtension(path)); yield break; }
            transition = true; hitStopUntil = 0;
            SetPage(Page.Loading);
            // Clear all ability state before the old world is unloaded.
            if (Player) Player.Respawn();
            AsyncOperation load = null;
            try { load = SceneManager.LoadSceneAsync(path, LoadSceneMode.Single); }
            catch (Exception e) { Debug.LogException(e); }
            if (load == null)
            {
                transition = false; SetPage(IsMainScene ? Page.Main : Page.Pause); Notify("Could not open the trail."); yield break;
            }
            while (!load.isDone) yield return null;
        }
        public static void HitStop(float seconds)
        {
            if (!Instance || Instance.IsPaused) return;
            Instance.hitStopUntil = Mathf.Max(Instance.hitStopUntil, Time.unscaledTime + Mathf.Clamp(seconds, 0, .12f));
            Instance.ApplyClock();
        }
        public static void Notify(string text)
        {
            if (!Instance) return;
            Instance.Notification = text; Instance.notificationUntil = Time.unscaledTime + 3.4f;
        }
        void OnApplicationFocus(bool focused)
        {
            var args=Environment.GetCommandLineArgs();
            bool qa=Array.IndexOf(args,"--vanguard-qa")>=0||Array.IndexOf(args,"--vanguard-env-qa")>=0||Array.IndexOf(args,"--vanguard-route-qa")>=0;
            if(!focused&&Instance==this&&CurrentPage==Page.Gameplay&&!qa)PauseGame();
        }
        void OnApplicationQuit() { quitting = true; Time.timeScale = 1; AudioListener.pause = false; }
        void OnDestroy()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
            if (!quitting) { Time.timeScale = 1; AudioListener.pause = false; }
        }
    }
}
