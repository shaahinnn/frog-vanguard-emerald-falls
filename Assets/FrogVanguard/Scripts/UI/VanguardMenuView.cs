using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EmeraldFalls
{
    /// <summary>Responsive runtime UI. No editor-only resources or hidden scene dependencies.</summary>
    public sealed class VanguardMenuView : MonoBehaviour
    {
        static readonly Color Ink = new Color(.025f,.075f,.07f,.96f);
        static readonly Color Gold = new Color(.97f,.81f,.43f,1);
        static readonly Color Pale = new Color(.9f,.96f,.88f,1);
        static readonly Color Muted = new Color(.57f,.76f,.69f,1);
        static readonly Color Emerald = new Color(.25f,.91f,.62f,1);
        readonly Dictionary<VanguardSession.Page, GameObject> pages = new Dictionary<VanguardSession.Page, GameObject>();
        readonly Dictionary<VanguardSession.Page, Selectable> focus = new Dictionary<VanguardSession.Page, Selectable>();
        readonly List<RectTransform> motes = new List<RectTransform>();
        readonly List<RawImage> streams = new List<RawImage>();
        readonly List<RectTransform> panels = new List<RectTransform>();
        VanguardSession session;
        VanguardConfig config;
        public VanguardUITheme Theme {get;private set;}
        RectTransform root, safe, backdrop, title, heroRect, hud, healthCard, energyCard, abilityCard, noticePanel;
        GameObject menuLayer, hudLayer, readabilityVeil;
        Font regular, heading;
        Image hero, energyFill,readyOrnament;
        Image[] hearts;
        readonly Image[] abilityIcons=new Image[6],abilityShades=new Image[6];
        readonly Text[] abilityTimes=new Text[6];
        readonly float[] heartPulse=new float[3],heartDamage=new float[3];
        RectTransform coinCard,crystalCard,abilityStrip,bossCard,tooltip;
        Image bossFill;
        Text coinCount,crystalCount,bossName,defeatText,confirmationTitle,confirmationBody;
        int previousHealth=-1,previousCoins=-1,previousCrystals=-1;
        float coinPulse,crystalPulse;
        Text healthText, energyText, powerText, dashText, blinkText, pickupText, areaText, statusText, notification, completeStats;
        Text musicLabel, musicValue, effectsValue;
        Toggle musicToggle;
        Slider musicSlider, effectsSlider;
        bool syncing;
        int screenWidth, screenHeight;
        Rect safeArea;
        Material flowMaterial;
        Texture2D flowTexture;
        Texture2D softenedTexture;
        RawImage softenedWorld;
        bool snapshotPending;
        VanguardSession.Page shownPage=VanguardSession.Page.Gameplay;
        float focusAt;

        public void Initialize(VanguardSession owner)
        {
            session=owner;config=owner.config;
            Theme=Resources.Load<VanguardUITheme>("VanguardUITheme");
            regular=Theme&&Theme.bodyFont?Theme.bodyFont:config.regularFont?config.regularFont:Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            heading=Theme&&Theme.displayFont?Theme.displayFont:config.titleFont?config.titleFont:regular;
            var canvasGo=new GameObject("Frog Vanguard UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform,false);
            var canvas=canvasGo.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=100;
            var scaler=canvasGo.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1600,900);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;scaler.matchWidthOrHeight=.5f;
            root=canvasGo.GetComponent<RectTransform>();
            BuildBackground();
            safe=Rect("Safe area",root);Stretch(safe);
            menuLayer=Rect("Menus",safe).gameObject;Stretch(menuLayer.GetComponent<RectTransform>());
            BuildTitle();BuildMain();BuildPause();BuildSettings();BuildControls();BuildComplete();BuildDefeat();BuildConfirmation();BuildLoading();BuildHUD();
            noticePanel=Card("Notification",safe,new Vector2(720,58));
            noticePanel.anchorMin=noticePanel.anchorMax=new Vector2(.5f,.12f);
            notification=Label("Message",noticePanel,"",21,Pale,TextAnchor.MiddleCenter);Stretch(notification.rectTransform,18,8);
            noticePanel.gameObject.SetActive(false);
            foreach(var page in pages.Values)page.SetActive(false);
            Layout();
        }

        void BuildBackground()
        {
            backdrop=Rect("Animated Emerald Falls",root);Stretch(backdrop);
            var image=backdrop.gameObject.AddComponent<Image>();image.sprite=Theme&&Theme.background?Theme.background:config.background;image.color=Color.white;image.raycastTarget=false;
            if(image.sprite)
            {
                var aspect=backdrop.gameObject.AddComponent<AspectRatioFitter>();aspect.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;
                aspect.aspectRatio=image.sprite.rect.width/image.sprite.rect.height;
            }
            if(config.waterfallMaterial)
            {flowMaterial=new Material(config.waterfallMaterial);image.material=flowMaterial;}
            // Thin soft flow layers supplement the illustrated falls without replacing its art.
            var texture=new Texture2D(32,128,TextureFormat.RGBA32,false);flowTexture=texture;texture.wrapMode=TextureWrapMode.Repeat;
            var pixels=new Color[32*128];
            for(int y=0;y<128;y++)for(int x=0;x<32;x++)
            {
                float side=Mathf.Pow(Mathf.Sin(Mathf.PI*x/31f),2);
                float stripe=.18f+.6f*Mathf.Pow(Mathf.Max(0,Mathf.Sin(y*.18f+x*.7f)),6);
                pixels[y*32+x]=new Color(.65f,.94f,1,side*stripe*.24f);
            }
            texture.SetPixels(pixels);texture.Apply();
            for(int i=0;i<5;i++)
            {
                var r=Rect("Flowing water "+i,backdrop);r.anchorMin=new Vector2(.53f+i*.021f,.18f);r.anchorMax=new Vector2(.55f+i*.021f,.91f);r.offsetMin=r.offsetMax=Vector2.zero;
                var stream=r.gameObject.AddComponent<RawImage>();stream.texture=texture;stream.raycastTarget=false;streams.Add(stream);
            }
            var softened=Rect("Softened paused world",root);Stretch(softened);softenedWorld=softened.gameObject.AddComponent<RawImage>();softenedWorld.raycastTarget=false;softened.gameObject.SetActive(false);
            var veil=Fill("Readability veil",root,new Color(.015f,.045f,.052f,.53f));readabilityVeil=veil.gameObject;Stretch(veil.rectTransform);veil.raycastTarget=false;
            for(int i=0;i<28;i++)
            {
                var mote=Fill("Forest light "+i,root,new Color(.6f,1,.65f,.12f+(i%4)*.05f));
                mote.raycastTarget=false;mote.rectTransform.sizeDelta=new Vector2(2+i%3,2+i%3);motes.Add(mote.rectTransform);
            }
        }

        void BuildTitle()
        {
            title=Rect("Game identity",menuLayer.transform);title.sizeDelta=new Vector2(670,280);
            if(Theme&&Theme.title){var titleArt=Fill("Illustrated title treatment",title,Color.white);titleArt.sprite=Theme.title;titleArt.type=Image.Type.Sliced;titleArt.pixelsPerUnitMultiplier=3;At(titleArt.rectTransform,.5f,.5f,670,240);titleArt.raycastTarget=false;}
            var overline=Label("Overline",title,"AN EMERALD JUNGLE ADVENTURE",18,Gold,TextAnchor.MiddleCenter);
            Place(overline.rectTransform,new Vector2(.5f,1),new Vector2(0,25),new Vector2(640,26));
            var name=Label("Frog Vanguard",title,config.gameTitle.ToUpperInvariant(),52,Pale,TextAnchor.MiddleCenter,true);
            At(name,.5f,.56f,540,75);name.resizeTextForBestFit=true;name.resizeTextMinSize=28;name.resizeTextMaxSize=52;
            At(Label("Emerald Falls",title,config.subtitle.ToUpperInvariant(),28,Emerald,TextAnchor.MiddleCenter,true),.5f,.30f,540,44);
            var motto=Label("Motto",title,"One small hero. A wild new power.",18,Muted,TextAnchor.MiddleCenter);
            Place(motto.rectTransform,new Vector2(.5f,0),new Vector2(0,-10),new Vector2(640,30));
            heroRect=Rect("Vanguard hero",menuLayer.transform);heroRect.sizeDelta=new Vector2(470,470);
            hero=heroRect.gameObject.AddComponent<Image>();hero.preserveAspect=true;hero.raycastTarget=false;
            if(config.powered.idle!=null&&config.powered.idle.Length>0)hero.sprite=config.powered.idle[0];
            else if(config.normal.idle!=null&&config.normal.idle.Length>0)hero.sprite=config.normal.idle[0];
        }
        void BuildMain()
        {
            var p=Page(VanguardSession.Page.Main,"Begin your journey",new Vector2(480,490));
            Header(p,"THE FALLS ARE CALLING","Choose your path",40);
            Button first=null;
            string[] labels={"Play","Settings","Controls","Quit"};
            UnityEngine.Events.UnityAction[] actions={session.StartGame,session.OpenSettings,session.OpenControls,RequestQuit};
            for(int i=0;i<labels.Length;i++)
            {
                var b=Button(p,labels[i],actions[i],i==0);Place(b.GetComponent<RectTransform>(),new Vector2(.5f,1),new Vector2(0,-162-i*72),new Vector2(400,64));
                if(i==0)first=b;
            }
            At(Label("Main help",p,"↑ ↓  Navigate     Enter  Select",15,Muted,TextAnchor.MiddleCenter),.5f,.11f,410,28);
            focus[VanguardSession.Page.Main]=first;
        }
        void BuildPause()
        {
            var p=Page(VanguardSession.Page.Pause,"Pause menu",new Vector2(580,680));
            Header(p,"TAKE A BREATH","Journey paused",40);
            string[] labels={"Resume","Settings","Controls","Restart checkpoint","Main menu","Quit game"};
            UnityEngine.Events.UnityAction[] actions={session.ResumeGame,session.OpenSettings,session.OpenControls,session.RestartCheckpoint,session.ReturnToMenu,RequestQuit};
            for(int i=0;i<labels.Length;i++)
            {
                var b=Button(p,labels[i],actions[i],i==0);Place(b.GetComponent<RectTransform>(),new Vector2(.5f,1),new Vector2(0,-164-i*72),new Vector2(480,64));
                if(i==0)focus[VanguardSession.Page.Pause]=b;
            }
            At(Label("Pause help",p,"Esc  Resume  ·  Your abilities are safely frozen",16,Muted,TextAnchor.MiddleCenter),.5f,.105f,500,28);
        }
        void BuildSettings()
        {
            var p=Page(VanguardSession.Page.Settings,"Audio settings",new Vector2(720,600));Header(p,"MAKE IT YOURS","Audio settings",40);
            var toggleRoot=Rect("Music On Off",p);Place(toggleRoot,new Vector2(.5f,1),new Vector2(0,-174),new Vector2(610,64));
            var bg=Fill("Toggle surface",toggleRoot,new Color(.10f,.2f,.17f,1));if(Theme&&Theme.buttonNormal){bg.sprite=Theme.buttonNormal;bg.color=Color.white;bg.type=Image.Type.Sliced;bg.pixelsPerUnitMultiplier=4;}Stretch(bg.rectTransform);
            musicToggle=toggleRoot.gameObject.AddComponent<Toggle>();musicToggle.targetGraphic=bg;musicToggle.navigation=new Navigation{mode=Navigation.Mode.Automatic};
            var check=Fill("Enabled light",toggleRoot,Emerald);if(Theme&&Theme.energyReadyOrnament){check.sprite=Theme.energyReadyOrnament;check.preserveAspect=true;}Place(check.rectTransform,new Vector2(1,.5f),new Vector2(-35,0),new Vector2(30,34));musicToggle.graphic=check;
            musicLabel=Label("Music state",toggleRoot,"Music On",23,Pale);Stretch(musicLabel.rectTransform,20,8);
            musicToggle.onValueChanged.AddListener(value=>{if(syncing)return;session.Audio.SetMusicEnabled(value);musicLabel.text=value?"Music On":"Music Off";});
            var feedback=toggleRoot.gameObject.AddComponent<VanguardButtonFeedback>();feedback.accent=check;feedback.face=toggleRoot;
            musicSlider=VolumeSlider(p,"Music volume",-280,out musicValue);musicSlider.onValueChanged.AddListener(value=>{if(!syncing)session.Audio.SetMusicVolume(value);musicValue.text=Mathf.RoundToInt(value*100)+"%";});
            effectsSlider=VolumeSlider(p,"Sound-effects volume",-392,out effectsValue);effectsSlider.onValueChanged.AddListener(value=>{if(!syncing)session.Audio.SetEffectsVolume(value);effectsValue.text=Mathf.RoundToInt(value*100)+"%";});
            var back=Button(p,"Back",session.Back);Place(back.GetComponent<RectTransform>(),new Vector2(.5f,0),new Vector2(0,75),new Vector2(610,58));
            At(Label("Saved preferences",p,"Saved automatically  ·  ← → to adjust  ·  Esc to go back",15,Muted,TextAnchor.MiddleCenter),.5f,.22f,610,27);
            focus[VanguardSession.Page.Settings]=musicToggle;
        }
        void BuildControls()
        {
            var p=Page(VanguardSession.Page.Controls,"Controls",new Vector2(920,790));Header(p,"KNOW YOUR ABILITIES","Controls",40);
            for(int i=0;i<VanguardControls.Rows.GetLength(0);i++)
            {
                var row=Rect("Control "+i,p);row.anchorMin=new Vector2(.08f,1);row.anchorMax=new Vector2(.92f,1);row.pivot=new Vector2(.5f,.5f);
                row.anchoredPosition=new Vector2(0,-164-i*53);row.sizeDelta=new Vector2(0,48);
                var surface=Fill("Row surface",row,new Color(.14f,.29f,.23f,i%2==0?.50f:.15f));Stretch(surface.rectTransform);surface.raycastTarget=false;
                var label=Label("Action",row,VanguardControls.Rows[i,0],22,Pale);label.rectTransform.anchorMin=new Vector2(0,0);label.rectTransform.anchorMax=new Vector2(.43f,1);label.rectTransform.offsetMin=new Vector2(15,0);label.rectTransform.offsetMax=Vector2.zero;
                var key=Label("Binding",row,VanguardControls.Rows[i,1],20,Gold);key.rectTransform.anchorMin=new Vector2(.43f,0);key.rectTransform.anchorMax=new Vector2(1,1);key.rectTransform.offsetMin=Vector2.zero;key.rectTransform.offsetMax=new Vector2(-10,0);
                key.resizeTextForBestFit=true;key.resizeTextMinSize=13;key.resizeTextMaxSize=20;
            }
            At(Label("Ability tip",p,"Face a gold anchor and hold E. Fill your energy through combat, then press Tab.",18,Muted,TextAnchor.MiddleCenter),.5f,.19f,810,54);
            var back=Button(p,"Back",session.Back);Place(back.GetComponent<RectTransform>(),new Vector2(.5f,0),new Vector2(0,68),new Vector2(760,58));
            focus[VanguardSession.Page.Controls]=back;
        }
        void BuildComplete()
        {
            var p=Page(VanguardSession.Page.Complete,"Journey complete",new Vector2(680,570));Header(p,"THE GROVE IS FREE","Trail complete",40);
            At(Label("Complete identity",p,config.Title,24,Gold,TextAnchor.MiddleCenter,true),.5f,.67f,610,58);
            completeStats=Label("Rewards",p,"",23,Pale,TextAnchor.MiddleCenter);At(completeStats,.5f,.54f,610,64);
            var again=Button(p,"Explore from checkpoint",session.RestartCheckpoint,true);At(again.GetComponent<RectTransform>(),.5f,.39f,560,60);
            var main=Button(p,"Main menu",session.ReturnToMenu);At(main.GetComponent<RectTransform>(),.5f,.255f,560,60);
            var quit=Button(p,"Quit game",RequestQuit);At(quit.GetComponent<RectTransform>(),.5f,.12f,560,52);
            focus[VanguardSession.Page.Complete]=again;
        }
        void BuildDefeat()
        {
            var p=Page(VanguardSession.Page.Defeat,"Defeat",new Vector2(700,570));Header(p,"THE GROVE STILL NEEDS YOU","Rise again, Vanguard",38);
            defeatText=Label("Defeat reason",p,"",23,Pale,TextAnchor.MiddleCenter);At(defeatText,.5f,.63f,590,90);
            var retry=Button(p,"Restart checkpoint",session.RestartCheckpoint,true);At(retry.GetComponent<RectTransform>(),.5f,.39f,570,64);
            var main=Button(p,"Main menu",session.ReturnToMenu);At(main.GetComponent<RectTransform>(),.5f,.24f,570,64);
            var quit=Button(p,"Quit game",RequestQuit);At(quit.GetComponent<RectTransform>(),.5f,.115f,570,55);
            focus[VanguardSession.Page.Defeat]=retry;
        }
        void BuildConfirmation()
        {
            var p=Page(VanguardSession.Page.Confirmation,"Confirmation",new Vector2(680,440));
            confirmationTitle=Label("Confirmation title",p,"",35,Pale,TextAnchor.MiddleCenter,true);At(confirmationTitle,.5f,.77f,570,80);
            confirmationBody=Label("Confirmation body",p,"",22,Muted,TextAnchor.MiddleCenter);At(confirmationBody,.5f,.52f,570,90);
            var confirm=Button(p,"Confirm",session.Confirm,true);At(confirm.GetComponent<RectTransform>(),.5f,.33f,560,62);
            var cancel=Button(p,"Cancel",session.Back);At(cancel.GetComponent<RectTransform>(),.5f,.16f,560,56);
            focus[VanguardSession.Page.Confirmation]=cancel;
        }
        void RequestQuit(){session.ShowConfirmation("Leave the falls?","Your audio preferences are saved.\nThe jungle will be waiting when you return.",session.QuitGame);}
        void BuildLoading()
        {
            var p=Page(VanguardSession.Page.Loading,"Loading",new Vector2(560,230));Header(p,"THE ADVENTURE CONTINUES","Opening the trail…",34);
            At(Label("Loading hint",p,"Beyond the mist, the emerald grove awaits.",19,Muted,TextAnchor.MiddleCenter),.5f,.22f,500,48);
        }

        void BuildHUD()
        {
            hud=Rect("Gameplay HUD",safe);Stretch(hud);hudLayer=hud.gameObject;
            healthCard=Card("Health and energy",hud,new Vector2(400,170));
            healthCard.GetComponent<Image>().pixelsPerUnitMultiplier=6;
            healthText=Label("Health title",healthCard,config.gameTitle.ToUpperInvariant(),14,Gold,TextAnchor.MiddleRight);At(healthText,.68f,.73f,205,30);
            hearts=new Image[3];
            for(int i=0;i<3;i++){var h=Fill("Heart "+i,healthCard,Color.white);h.sprite=Theme&&Theme.heartFull?Theme.heartFull:config.heart;h.preserveAspect=true;At(h.rectTransform,.12f+i*.12f,.73f,44,44);hearts[i]=h;}
            energyCard=Rect("Transformation energy",healthCard);At(energyCard,.5f,.42f,350,39);
            var track=Fill("Energy track",energyCard,new Color(.035f,.12f,.09f,1));Stretch(track.rectTransform,10,10);
            energyFill=Fill("Energy",track.transform,Emerald);Stretch(energyFill.rectTransform);energyFill.type=Image.Type.Simple;
            if(Theme&&Theme.energyFill){energyFill.sprite=Theme.energyFill;energyFill.color=Color.white;}
            energyFill.rectTransform.anchorMax=new Vector2(0,1);energyFill.enabled=false;
            var frame=Fill("Illustrated energy frame",energyCard,Color.white);if(Theme)frame.sprite=Theme.energyFrame;frame.type=Image.Type.Sliced;frame.pixelsPerUnitMultiplier=4;frame.enabled=frame.sprite;Stretch(frame.rectTransform);frame.raycastTarget=false;
            readyOrnament=Fill("Full-charge ornament",energyCard,Color.white);if(Theme)readyOrnament.sprite=Theme.energyReadyOrnament;readyOrnament.preserveAspect=true;At(readyOrnament.rectTransform,.96f,.5f,46,55);readyOrnament.enabled=false;readyOrnament.raycastTarget=false;
            energyText=Label("Energy caption",healthCard,"ENERGY  0%",15,Pale,TextAnchor.MiddleCenter);At(energyText,.5f,.42f,310,29);
            powerText=Label("Readiness",healthCard,"Charge through combat",15,Muted,TextAnchor.MiddleCenter);At(powerText,.5f,.18f,355,25);
            coinCard=Currency("Coin counter",Theme?Theme.coin:config.coin,hud,out coinCount);crystalCard=Currency("Diamond counter",Theme?Theme.crystal:config.crystal,hud,out crystalCount);
            abilityStrip=Rect("Six abilities",hud);abilityStrip.sizeDelta=new Vector2(620,115);
            string[] names={"DASH","TONGUE","DOUBLE","BLINK","SLAM","FORM"};string[] keys={"Shift","E","Space","Q","S / ↓","Tab"};
            Sprite[] icons=Theme?new[]{Theme.dash,Theme.grapple,Theme.doubleJump,Theme.teleport,Theme.slam,Theme.shapeshift}:new Sprite[6];
            for(int i=0;i<6;i++)
            {
                var slot=Rect("Ability "+names[i],abilityStrip);At(slot,(i+.5f)/6,.54f,89,89);
                var slotArt=Fill("Ability slot frame",slot,Color.white);if(Theme)slotArt.sprite=Theme.abilityFrame;slotArt.type=Image.Type.Sliced;slotArt.pixelsPerUnitMultiplier=4;Stretch(slotArt.rectTransform);
                var icon=Fill("Ability icon",slot,Color.white);icon.sprite=icons[i];icon.preserveAspect=true;Stretch(icon.rectTransform,12,12);icon.raycastTarget=false;abilityIcons[i]=icon;
                var shade=Fill("Cooldown overlay",slot,new Color(.015f,.03f,.025f,.78f));if(Theme)shade.sprite=Theme.cooldownOverlay;
                Stretch(shade.rectTransform,10,10);shade.type=Image.Type.Filled;shade.fillMethod=Image.FillMethod.Radial360;shade.fillOrigin=2;shade.raycastTarget=false;abilityShades[i]=shade;
                var cap=Fill("Key prompt",slot,Color.white);if(Theme)cap.sprite=Theme.keyPrompt;cap.type=Image.Type.Sliced;cap.pixelsPerUnitMultiplier=4;At(cap.rectTransform,.5f,.02f,66,28);cap.raycastTarget=false;
                var key=Label("Key binding",cap.transform,keys[i],15,Gold,TextAnchor.MiddleCenter,true);Stretch(key.rectTransform,3,1);
                var cooldown=Label("Cooldown text",slot,"",19,Pale,TextAnchor.MiddleCenter,true);Stretch(cooldown.rectTransform,4,19);abilityTimes[i]=cooldown;
                At(Label("Ability name",slot,names[i],12,Pale,TextAnchor.MiddleCenter,true),.5f,-.24f,99,24);
                var tip=slot.gameObject.AddComponent<VanguardTooltip>();tip.view=this;tip.caption=names[i]+"  ·  "+VanguardControls.Rows[i==0?3:i==1?4:i==2?1:i==3?5:i==4?6:7,1];
            }
            var pause=Button(hud,"Esc  Pause",session.PauseGame);At(pause.GetComponent<RectTransform>(),.5f,.5f,140,43);pause.GetComponentInChildren<Text>().fontSize=16;abilityCard=pause.GetComponent<RectTransform>();
            areaText=Label("Current area",hud,config.subtitle.ToUpperInvariant(),18,Pale,TextAnchor.MiddleCenter,true);
            statusText=Label("Status effect",hud,"",20,Gold,TextAnchor.MiddleCenter,true);
            Place(areaText.rectTransform,new Vector2(.5f,1),new Vector2(0,-28),new Vector2(480,34));
            Place(statusText.rectTransform,new Vector2(.5f,1),new Vector2(0,-78),new Vector2(650,44));
            bossCard=Rect("NAKA boss HUD",hud);bossCard.sizeDelta=new Vector2(630,82);Place(bossCard,new Vector2(.5f,1),new Vector2(0,-110),new Vector2(630,82));
            var bossTrack=Fill("Boss health track",bossCard,new Color(.08f,.025f,.02f,.9f));Stretch(bossTrack.rectTransform,27,27);
            bossFill=Fill("Boss live health",bossTrack.transform,new Color(.84f,.25f,.09f,1));Stretch(bossFill.rectTransform);
            if(Theme&&Theme.bossFill){bossFill.sprite=Theme.bossFill;bossFill.color=Color.white;}
            var bossArt=Fill("Dark serpent boss frame",bossCard,Color.white);if(Theme)bossArt.sprite=Theme.bossFrame;bossArt.type=Image.Type.Sliced;bossArt.pixelsPerUnitMultiplier=3;bossArt.enabled=bossArt.sprite;Stretch(bossArt.rectTransform);bossArt.raycastTarget=false;
            bossName=Label("Boss name",bossCard,"",17,Gold,TextAnchor.MiddleCenter,true);At(bossName,.5f,.9f,540,28);bossCard.gameObject.SetActive(false);
            tooltip=Card("Tooltip",safe,new Vector2(410,70));tooltip.anchorMin=tooltip.anchorMax=new Vector2(.5f,0);tooltip.anchoredPosition=new Vector2(0,205);tooltip.gameObject.SetActive(false);
            var tipText=Label("Tooltip text",tooltip,"",17,Pale,TextAnchor.MiddleCenter);Stretch(tipText.rectTransform,22,12);
        }
        RectTransform Currency(string name,Sprite sprite,Transform parent,out Text count)
        {
            var r=Card(name,parent,new Vector2(175,64));var icon=Fill("Currency icon",r,Color.white);icon.sprite=sprite;icon.preserveAspect=true;At(icon.rectTransform,.22f,.5f,48,48);icon.raycastTarget=false;
            count=Label("Live count",r,"00",27,Pale,TextAnchor.MiddleRight,true);At(count,.65f,.5f,87,42);return r;
        }
        public void ShowBoss(string name,float fraction)
        {bossCard.gameObject.SetActive(true);bossName.text=name;bossFill.rectTransform.anchorMax=new Vector2(Mathf.Clamp01(fraction),1);bossFill.enabled=fraction>0;}
        public void HideBoss(){if(bossCard)bossCard.gameObject.SetActive(false);}
        public void ShowTooltip(string caption){tooltip.GetComponentInChildren<Text>().text=caption;tooltip.gameObject.SetActive(true);}
        public void HideTooltip(){if(tooltip)tooltip.gameObject.SetActive(false);}

        public void Show(VanguardSession.Page page)
        {
            bool capture=(page==VanguardSession.Page.Pause||page==VanguardSession.Page.Defeat||page==VanguardSession.Page.Complete)&&shownPage==VanguardSession.Page.Gameplay;
            shownPage=page;
            foreach(var pair in pages)pair.Value.SetActive(pair.Key==page);
            bool menus=page!=VanguardSession.Page.Gameplay;
            menuLayer.SetActive(menus);hudLayer.SetActive(!menus);
            backdrop.gameObject.SetActive(session.IsMainScene||page==VanguardSession.Page.Loading);
            readabilityVeil.SetActive(menus);
            softenedWorld.gameObject.SetActive(menus&&!session.IsMainScene&&softenedTexture);
            title.gameObject.SetActive(page==VanguardSession.Page.Main);
            heroRect.gameObject.SetActive(page==VanguardSession.Page.Main&&root.rect.width>root.rect.height*1.2f);
            foreach(var mote in motes)mote.gameObject.SetActive(session.IsMainScene);
            if(page==VanguardSession.Page.Settings)SyncAudio();
            if(page==VanguardSession.Page.Complete)completeStats.text=session.CompletionSummary;
            if(page==VanguardSession.Page.Defeat)defeatText.text=session.DefeatReason;
            if(page==VanguardSession.Page.Confirmation){confirmationTitle.text=session.ConfirmationTitle;confirmationBody.text=session.ConfirmationBody;}
            HideTooltip();
            focusAt=Time.unscaledTime+.05f;
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
            Layout();
            if(capture&&!snapshotPending)StartCoroutine(CaptureSoftenedWorld());
        }
        IEnumerator CaptureSoftenedWorld()
        {
            snapshotPending=true;menuLayer.SetActive(false);hudLayer.SetActive(false);readabilityVeil.SetActive(false);softenedWorld.gameObject.SetActive(false);noticePanel.gameObject.SetActive(false);
            yield return new WaitForEndOfFrame();
            var screenshot=ScreenCapture.CaptureScreenshotAsTexture();
            if(screenshot)
            {
                int width=Mathf.Max(16,Screen.width/8),height=Mathf.Max(16,Screen.height/8);
                var downsample=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32);downsample.filterMode=FilterMode.Bilinear;
                Graphics.Blit(screenshot,downsample);var previous=RenderTexture.active;RenderTexture.active=downsample;
                if(softenedTexture)Destroy(softenedTexture);softenedTexture=new Texture2D(width,height,TextureFormat.RGBA32,false){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                softenedTexture.ReadPixels(new Rect(0,0,width,height),0,0);softenedTexture.Apply();RenderTexture.active=previous;RenderTexture.ReleaseTemporary(downsample);Destroy(screenshot);softenedWorld.texture=softenedTexture;
            }
            snapshotPending=false;
            bool modal=session.CurrentPage!=VanguardSession.Page.Gameplay;
            menuLayer.SetActive(modal);hudLayer.SetActive(!modal);readabilityVeil.SetActive(modal);softenedWorld.gameObject.SetActive(modal&&!session.IsMainScene&&softenedTexture);
        }
        public void Tick()
        {
            if(Screen.width!=screenWidth||Screen.height!=screenHeight||Screen.safeArea!=safeArea)Layout();
            if(focusAt>0&&Time.unscaledTime>=focusAt)
            {
                focusAt=0;
                if(EventSystem.current&&focus.TryGetValue(session.CurrentPage,out var selected))EventSystem.current.SetSelectedGameObject(selected.gameObject);
            }
            if(session.CurrentPage!=VanguardSession.Page.Gameplay&&EventSystem.current&&EventSystem.current.currentSelectedGameObject==null&&
               (VanguardControls.Pressed(UnityEngine.InputSystem.Key.UpArrow)||VanguardControls.Pressed(UnityEngine.InputSystem.Key.DownArrow)||VanguardControls.Pressed(UnityEngine.InputSystem.Key.Tab)))
                if(focus.TryGetValue(session.CurrentPage,out var selected))EventSystem.current.SetSelectedGameObject(selected.gameObject);
            float time=Time.unscaledTime;
            if(flowMaterial)
            {
                if(flowMaterial.HasProperty("_MenuTime"))flowMaterial.SetFloat("_MenuTime",time);
                if(flowMaterial.HasProperty("_FlowTime"))flowMaterial.SetFloat("_FlowTime",time);
            }
            for(int i=0;i<streams.Count;i++)streams[i].uvRect=new Rect(i*.17f,-time*(.4f+i*.07f),1,2.1f);
            for(int i=0;i<motes.Count;i++)
            {
                float x=Mathf.Repeat(i*.173f+Mathf.Sin(time*.16f+i)*.02f,1);
                float y=Mathf.Repeat(i*.337f+time*(.013f+(i%5)*.004f),1);
                motes[i].anchorMin=motes[i].anchorMax=new Vector2(x,y);motes[i].anchoredPosition=Vector2.zero;
            }
            if(hero&&hero.gameObject.activeInHierarchy&&config.powered.idle!=null&&config.powered.idle.Length>0)
            {hero.sprite=config.powered.idle[(int)(time*5)%config.powered.idle.Length];heroRect.localScale=Vector3.one*(1+Mathf.Sin(time*1.8f)*.008f);}
            noticePanel.gameObject.SetActive(!snapshotPending&&session.NotificationRemaining>0);
            notification.text=session.Notification;
            if(session.CurrentPage==VanguardSession.Page.Gameplay)UpdateHUD();
        }
        void UpdateHUD()
        {
            var player=session.Player;if(!player)return;
            float dt=Time.unscaledDeltaTime;
            if(previousHealth>=0&&previousHealth!=player.Health)
                for(int i=Mathf.Min(previousHealth,player.Health);i<Mathf.Max(previousHealth,player.Health)&&i<hearts.Length;i++)
                {heartPulse[i]=.45f;if(player.Health<previousHealth)heartDamage[i]=.28f;}
            previousHealth=player.Health;
            for(int i=0;i<hearts.Length;i++)
            {
                heartPulse[i]=Mathf.Max(0,heartPulse[i]-dt);heartDamage[i]=Mathf.Max(0,heartDamage[i]-dt);
                if(Theme)hearts[i].sprite=heartDamage[i]>0&&Theme.heartDamaged?Theme.heartDamaged:i<player.Health?Theme.heartFull:Theme.heartEmpty;
                hearts[i].color=Theme?Color.white:i<player.Health?Color.white:new Color(.25f,.36f,.32f,.5f);
                hearts[i].rectTransform.localScale=Vector3.one*(1+Mathf.Sin(Mathf.PI*(1-heartPulse[i]/.45f))*.12f);
            }
            if(previousCoins>=0&&previousCoins!=player.Coins)coinPulse=.38f;if(previousCrystals>=0&&previousCrystals!=player.Crystals)crystalPulse=.38f;
            previousCoins=player.Coins;previousCrystals=player.Crystals;coinCount.text=player.Coins.ToString("00");crystalCount.text=player.Crystals.ToString("00");
            coinPulse=Mathf.Max(0,coinPulse-dt);crystalPulse=Mathf.Max(0,crystalPulse-dt);
            coinCard.localScale=Vector3.one*(1+Mathf.Sin(Mathf.PI*(1-coinPulse/.38f))*.08f);crystalCard.localScale=Vector3.one*(1+Mathf.Sin(Mathf.PI*(1-crystalPulse/.38f))*.08f);
            // A sprite-free Image does not honor Filled geometry. Resize its anchored rect instead.
            float fraction=Mathf.Clamp01(player.Energy/100);
            energyFill.rectTransform.anchorMax=new Vector2(fraction,1);energyFill.enabled=fraction>.0001f;
            energyFill.color=player.IsPowered?Gold:player.EnergyReady?Color.Lerp(Color.white,Gold,.25f+.15f*Mathf.Sin(Time.unscaledTime*4)):Theme&&Theme.energyFill?Color.white:Emerald;
            energyText.text=player.IsPowered?"VANGUARD  "+player.PowerRemaining.ToString("0.0")+" / 6.0s":"ENERGY  "+Mathf.RoundToInt(player.Energy)+"%";
            powerText.text=player.IsPowered?"POWERED  ·  "+player.PowerRemaining.ToString("0.0")+" SECONDS":player.EnergyReady?"TAB — TRANSFORM":"Charge through combat + emerald energy";
            powerText.color=player.EnergyReady||player.IsPowered?Gold:Muted;
            readyOrnament.enabled=player.EnergyReady;readyOrnament.rectTransform.localScale=Vector3.one*(1+Mathf.Sin(Time.unscaledTime*4)*.055f);
            float[] cooldown={player.DashRemaining/Mathf.Max(.01f,config.dashCooldown),0,!player.IsGrounded&&player.JumpsUsed>=2?1:0,player.TeleportRemaining/Mathf.Max(.01f,config.blinkCooldown),0,player.IsPowered||player.EnergyReady?0:1};
            string[] timers={player.DashRemaining>0?player.DashRemaining.ToString("0.0"):"",player.Grappling?"HOLD":"",player.IsGrounded?"2×":player.JumpsUsed<2?"1×":"—",player.TeleportRemaining>0?player.TeleportRemaining.ToString("0.0"):"",player.IsSmashing?"SLAM":"",player.IsPowered?player.PowerRemaining.ToString("0.0"):player.EnergyReady?"READY":""};
            for(int i=0;i<6;i++){abilityShades[i].fillAmount=Mathf.Clamp01(cooldown[i]);abilityShades[i].enabled=cooldown[i]>.001f;abilityTimes[i].text=timers[i];abilityIcons[i].color=i==5&&player.IsPowered?Gold:Color.white;}
            areaText.text=player.transform.position.x<40?"01  /  CANOPY TRAIL":player.transform.position.x<78?"02  /  TEMPLE CROSSING":"03  /  THE EMERALD GATE";
            statusText.text=player.State==EmeraldPlayer.ActionState.Grabbed?"TRAPPED  ·  Tap Space or J twice  /  "+player.GrabRemaining.ToString("0.0")+"s":player.PoisonRemaining>0?"POISONED  ·  "+player.PoisonRemaining.ToString("0.0")+"s":"";
        }
        void SyncAudio()
        {
            syncing=true;musicToggle.SetIsOnWithoutNotify(session.Audio.MusicEnabled);musicSlider.SetValueWithoutNotify(session.Audio.MusicVolume);effectsSlider.SetValueWithoutNotify(session.Audio.EffectsVolume);
            musicLabel.text=session.Audio.MusicEnabled?"Music On":"Music Off";
            musicValue.text=Mathf.RoundToInt(session.Audio.MusicVolume*100)+"%";effectsValue.text=Mathf.RoundToInt(session.Audio.EffectsVolume*100)+"%";syncing=false;
        }

        void Layout()
        {
            screenWidth=Screen.width;screenHeight=Screen.height;safeArea=Screen.safeArea;
            if(screenWidth<1||screenHeight<1)return;
            safe.anchorMin=new Vector2(safeArea.xMin/screenWidth,safeArea.yMin/screenHeight);safe.anchorMax=new Vector2(safeArea.xMax/screenWidth,safeArea.yMax/screenHeight);safe.offsetMin=safe.offsetMax=Vector2.zero;
            Canvas.ForceUpdateCanvases();
            float w=safe.rect.width,h=safe.rect.height;bool wide=w>h*1.2f;
            foreach(var p in panels)
            {
                float nominal=p.name=="Controls"?920:p.name=="Audio settings"?720:p.name=="Journey complete"||p.name=="Confirmation"?680:p.name=="Defeat"?700:p.name=="Pause menu"?580:p.name=="Loading"?560:480;
                float scale=Mathf.Min(1,(w-48)/nominal,(h-54)/p.sizeDelta.y);
                p.localScale=Vector3.one*Mathf.Max(.45f,scale);
                p.anchorMin=p.anchorMax=new Vector2(.5f,.5f);p.anchoredPosition=Vector2.zero;
            }
            var main=pages[VanguardSession.Page.Main].GetComponent<RectTransform>();main.anchorMin=main.anchorMax=new Vector2(wide?.75f:.5f,wide?.46f:.37f);
            title.anchorMin=title.anchorMax=new Vector2(wide?.07f:.5f,wide?.73f:.83f);title.pivot=new Vector2(wide?0:.5f,.5f);title.anchoredPosition=Vector2.zero;
            title.localScale=Vector3.one*Mathf.Min(1,(wide?w*.53f:w-40)/670);
            heroRect.anchorMin=heroRect.anchorMax=new Vector2(.27f,.35f);heroRect.anchoredPosition=Vector2.zero;
            heroRect.gameObject.SetActive(wide&&session.CurrentPage==VanguardSession.Page.Main);
            Place(healthCard,new Vector2(0,1),new Vector2(218,-103),new Vector2(400,170));
            Place(coinCard,new Vector2(1,1),new Vector2(-295,-50),new Vector2(175,64));
            Place(crystalCard,new Vector2(1,1),new Vector2(-110,-50),new Vector2(175,64));
            Place(abilityCard,new Vector2(1,1),new Vector2(-95,-112),new Vector2(140,43));
            Place(abilityStrip,new Vector2(.5f,0),new Vector2(0,91),new Vector2(620,115));
            abilityStrip.localScale=Vector3.one*Mathf.Min(1,(w-36)/620);
            areaText.rectTransform.anchoredPosition=new Vector2(0,wide?-28:-196);
            statusText.rectTransform.anchoredPosition=new Vector2(0,wide?-78:-240);
            bossCard.anchoredPosition=new Vector2(0,wide?-116:-300);
            bossCard.localScale=Vector3.one*Mathf.Min(1,(w-48)/630);
            noticePanel.sizeDelta=new Vector2(Mathf.Min(720,w-48),58);
            noticePanel.anchorMin=noticePanel.anchorMax=new Vector2(.5f,.24f);
        }

        RectTransform Page(VanguardSession.Page id,string name,Vector2 size)
        {var p=Card(name,menuLayer.transform,size);pages[id]=p.gameObject;panels.Add(p);return p;}
        RectTransform Card(string name,Transform parent,Vector2 size)
        {
            var r=Rect(name,parent);r.sizeDelta=size;
            var image=r.gameObject.AddComponent<Image>();image.sprite=PanelArt(name);image.type=Image.Type.Sliced;image.pixelsPerUnitMultiplier=name=="Tooltip"||name=="Notification"?8:3;image.color=image.sprite?Color.white:Ink;
            if(!image.sprite)
            {
                var outline=r.gameObject.AddComponent<Outline>();outline.effectColor=new Color(.44f,.76f,.57f,.5f);outline.effectDistance=new Vector2(1,-1);outline.useGraphicAlpha=false;
                var stripe=Fill("Gold rule",r,Gold);stripe.rectTransform.anchorMin=new Vector2(.04f,1);stripe.rectTransform.anchorMax=new Vector2(.96f,1);stripe.rectTransform.anchoredPosition=new Vector2(0,-2);stripe.rectTransform.sizeDelta=new Vector2(0,2);stripe.raycastTarget=false;
            }
            return r;
        }
        Sprite PanelArt(string name)
        {
            if(!Theme)return null;
            switch(name)
            {
                case "Begin your journey":return Theme.mainPanel?Theme.mainPanel:Theme.pausePanel;
                case "Pause menu":return Theme.pausePanel;
                case "Audio settings":return Theme.settingsPanel;
                case "Controls":return Theme.controlsPanel;
                case "Journey complete":return Theme.victoryPanel;
                case "Defeat":return Theme.defeatPanel;
                case "Confirmation":return Theme.confirmPanel;
                case "Notification":return Theme.notificationPanel;
                case "Tooltip":return Theme.tooltipPanel;
                case "Health and energy":return Theme.healthContainer;
                case "Coin counter":return Theme.coinCounterBacking?Theme.coinCounterBacking:Theme.currencyBacking;
                case "Diamond counter":return Theme.crystalCounterBacking?Theme.crystalCounterBacking:Theme.currencyBacking;
                default:return Theme.tooltipPanel;
            }
        }
        void Header(RectTransform panel,string kicker,string caption,int size)
        {
            var over=Label("Kicker",panel,kicker,15,Gold,TextAnchor.MiddleCenter);Place(over.rectTransform,new Vector2(.5f,1),new Vector2(0,-50),new Vector2(panel.sizeDelta.x-72,24));
            var name=Label("Heading",panel,caption,size,Pale,TextAnchor.MiddleCenter,true);Place(name.rectTransform,new Vector2(.5f,1),new Vector2(0,-90),new Vector2(panel.sizeDelta.x-72,65));
        }
        Button Button(Transform parent,string caption,UnityEngine.Events.UnityAction action,bool primary=false)
        {
            var r=Rect(caption,parent);var image=r.gameObject.AddComponent<Image>();image.color=primary?new Color(.15f,.43f,.31f,1):new Color(.075f,.18f,.15f,1);
            var button=r.gameObject.AddComponent<Button>();button.targetGraphic=image;
            var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(1.2f,1.2f,1.12f,1);colors.selectedColor=colors.highlightedColor;colors.pressedColor=new Color(.7f,.85f,.74f,1);colors.disabledColor=new Color(.35f,.4f,.37f,.5f);colors.fadeDuration=.08f;button.colors=colors;
            if(Theme&&Theme.buttonNormal)
            {
                image.sprite=Theme.buttonNormal;image.type=Image.Type.Sliced;image.pixelsPerUnitMultiplier=4;image.color=Color.white;button.transition=Selectable.Transition.SpriteSwap;
                button.spriteState=new SpriteState{highlightedSprite=Theme.buttonHover,pressedSprite=Theme.buttonPressed,selectedSprite=Theme.buttonSelected,disabledSprite=Theme.buttonDisabled};
            }
            button.navigation=new Navigation{mode=Navigation.Mode.Automatic};button.onClick.AddListener(()=>VanguardAudio.Play("UI",.4f,true));button.onClick.AddListener(action);
            var edge=Fill("Focus edge",r,new Color(.28f,.62f,.47f,.4f));edge.raycastTarget=false;edge.rectTransform.anchorMin=new Vector2(0,0);edge.rectTransform.anchorMax=new Vector2(0,1);edge.rectTransform.pivot=new Vector2(0,.5f);edge.rectTransform.anchoredPosition=Vector2.zero;edge.rectTransform.sizeDelta=new Vector2(4,0);
            var text=Label("Label",r,caption,24,primary?Gold:Pale,TextAnchor.MiddleCenter,true);Stretch(text.rectTransform,14,3);
            var feedback=r.gameObject.AddComponent<VanguardButtonFeedback>();feedback.accent=edge;feedback.face=r;
            if(Theme&&Theme.buttonNormal)edge.enabled=false;
            return button;
        }
        Slider VolumeSlider(RectTransform parent,string caption,float y,out Text value)
        {
            var r=Rect(caption,parent);Place(r,new Vector2(.5f,1),new Vector2(0,y),new Vector2(610,83));
            var label=Label("Label",r,caption,22,Pale);Place(label.rectTransform,new Vector2(0,1),new Vector2(245,-3),new Vector2(490,32));
            value=Label("Percentage",r,"",21,Gold,TextAnchor.MiddleRight);Place(value.rectTransform,new Vector2(1,1),new Vector2(-40,-3),new Vector2(80,32));
            var track=Fill("Track",r,new Color(.15f,.29f,.24f,1));Place(track.rectTransform,new Vector2(.5f,0),new Vector2(0,15),new Vector2(590,12));
            var slider=r.gameObject.AddComponent<Slider>();slider.minValue=0;slider.maxValue=1;slider.direction=Slider.Direction.LeftToRight;
            var fill=Fill("Fill",track.transform,Emerald);if(Theme&&Theme.energyFill){fill.sprite=Theme.energyFill;fill.color=Color.white;}Stretch(fill.rectTransform);slider.fillRect=fill.rectTransform;
            var handleArea=Rect("Handle area",r);Place(handleArea,new Vector2(.5f,0),new Vector2(0,15),new Vector2(590,32));
            var handle=Fill("Handle",handleArea,Gold);if(Theme&&Theme.energyReadyOrnament){handle.sprite=Theme.energyReadyOrnament;handle.color=Color.white;handle.preserveAspect=true;}handle.rectTransform.sizeDelta=new Vector2(30,36);slider.handleRect=handle.rectTransform;slider.targetGraphic=handle;
            slider.navigation=new Navigation{mode=Navigation.Mode.Automatic};
            var feedback=r.gameObject.AddComponent<VanguardButtonFeedback>();feedback.accent=handle;feedback.face=r;
            return slider;
        }
        RectTransform Rect(string name,Transform parent)
        {var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);return go.GetComponent<RectTransform>();}
        Image Fill(string name,Transform parent,Color color)
        {var r=Rect(name,parent);var image=r.gameObject.AddComponent<Image>();image.color=color;return image;}
        Text Label(string name,Transform parent,string text,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft,bool bold=false)
        {
            var r=Rect(name,parent);var label=r.gameObject.AddComponent<Text>();label.text=text;label.font=bold?heading:regular;label.fontSize=size;label.color=color;label.alignment=align;label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            label.horizontalOverflow=HorizontalWrapMode.Wrap;label.verticalOverflow=VerticalWrapMode.Truncate;label.raycastTarget=false;return label;
        }
        static void Stretch(RectTransform r,float x=0,float y=0)
        {r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=new Vector2(x,y);r.offsetMax=new Vector2(-x,-y);}
        static void Place(RectTransform r,Vector2 anchor,Vector2 position,Vector2 size)
        {r.anchorMin=r.anchorMax=anchor;r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=position;r.sizeDelta=size;}
        static void At(Text label,float x,float y,float w,float h){At(label.rectTransform,x,y,w,h);}
        static void At(RectTransform r,float x,float y,float w,float h){Place(r,new Vector2(x,y),Vector2.zero,new Vector2(w,h));}
        void OnDestroy(){if(flowMaterial)Destroy(flowMaterial);if(flowTexture)Destroy(flowTexture);if(softenedTexture)Destroy(softenedTexture);}
    }
}
