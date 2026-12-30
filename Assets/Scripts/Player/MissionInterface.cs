using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Skybreak.LocalCombatLab;
using Skybreak.Player.UI;
using Skybreak.Presentation;
using Skybreak.AI.RiftWarden;
using Skybreak.AI.SawanIS.VaultHound;
using Skybreak.PhysicsInteraction;

namespace Skybreak.Player
{
    /// <summary>
    /// Builds every mission screen (menu, pause, field manual, defeat, victory, HUD, boss bar and
    /// cinematic bars) at runtime. Visual language: the vault itself. Slate and bronze plates, aether
    /// crystal gauges, a rune ring, and text that arrives as rift code (<see cref="RiftCodeText"/>).
    /// Art and typeface live in Resources/Interface and are drawn by Tools/Presentation/Interface.
    /// All motion uses unscaled time because the game is paused behind most of these pages.
    /// </summary>
    public sealed partial class MissionInterface : MonoBehaviour
    {
        MissionFlowController flow;
        Font font,bold;
        readonly Dictionary<string,Sprite> art=new Dictionary<string,Sprite>();
        RectTransform canvas;
        GameObject main,pause,controls,defeat,victory,hud,cinematic,bossPage;
        Text objective,health,ammunition,reload,view,captionTag,captionTitle,caption,time,pauseObjective,pauseTime,lockLabel,promptText,bossName,bossPhase,bossTitle,bossSubtitle;
        Text defeatGhost;
        Image fade,healthFill,healthChip,signalDot,scanline,defeatVignette,menuRune,logoGlow,hurtVignette,hurtArc,bossFill,bossChip,healthEmblem,ammoEmblem;
        Image[] pips,lockGems,beatGems,reticle,hitMarks;
        RectTransform letterTop,letterBottom,objectivePlate,objectiveGem,promptPlate,victoryRing,victoryRays,bossNotch,bossTop,bossBottom;
        CanvasGroup victoryGroup,promptGroup,bossGroup,bossTitleGroup,reticleGroup,lockGroup;
        Button mainStart,pauseResume,controlsBack,retry,playAgain,skip;
        readonly List<Text> volumeLabels=new List<Text>();
        Sprite gradientSprite,vignetteSprite,glowSprite;
        ChamberReleaseController chamber;
        DungeonHoldingDoor[] doors;
        PlayerInteractor interactor;
        LocalPlayerFeedback feedback;
        RiftBossIntro bossIntro;
        Transform hurtBy;
        float hurtAt=-9,markAt=-9,shownLock=-1,spread;
        int lastRounds=-1;
        float roundsPulse;
        /// <summary>True while this interface draws the play screen, so older debug labels stay out of the way.</summary>
        public static bool DrawsHud { get; private set; }
        readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();

        static readonly Color ink=new Color(.006f,.016f,.022f,.97f),
            cyan=new Color(.36f,.95f,.94f),
            aether=new Color(.62f,1f,.96f),
            white=new Color(.93f,.96f,.94f),
            muted=new Color(.60f,.70f,.71f),
            bronze=new Color(.93f,.70f,.42f),
            ember=new Color(1f,.42f,.24f),
            gold=new Color(1f,.78f,.4f),
            violet=new Color(.80f,.52f,1f);

        public void Build(MissionFlowController controller)
        {
            flow=controller;var fallback=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            font=Resources.Load<Font>("Interface/SkybreakRift-Regular");if(font==null)font=fallback;bold=Resources.Load<Font>("Interface/SkybreakRift-Bold");if(bold==null)bold=fallback;
            CreateSprites();
            var root=new GameObject("Mission interface",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            root.transform.SetParent(transform,false);canvas=root.GetComponent<RectTransform>();
            var rootCanvas=root.GetComponent<Canvas>();rootCanvas.renderMode=RenderMode.ScreenSpaceOverlay;rootCanvas.sortingOrder=100;
            var scale=root.GetComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scale.referenceResolution=new Vector2(1280,720);scale.matchWidthOrHeight=.5f;
            SetUpEvents();

            BuildMainMenu();
            BuildPause();
            BuildControls();
            BuildDefeat();
            BuildVictory();
            BuildHud();
            BuildLance();
            BuildBoss();
            BuildCinematic();
            DrawsHud=true;AudioListener.volume=GameSettings.Volume;
            fade=Image("Extraction fade",canvas,Color.clear);Stretch(fade.rectTransform,Vector2.zero,Vector2.one);
        }

        void SetUpEvents()
        {
            var eventSystem=EventSystem.current;
            if(eventSystem==null)
            {
                var events=new GameObject("Mission UI events",typeof(EventSystem));events.transform.SetParent(transform,false);
                eventSystem=events.GetComponent<EventSystem>();
            }
            eventSystem.enabled=true;
            eventSystem.sendNavigationEvents=true;
            var inputModule=eventSystem.GetComponent<InputSystemUIInputModule>();
            if(inputModule==null)inputModule=eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            foreach(var module in eventSystem.GetComponents<BaseInputModule>())
                if(module!=inputModule)module.enabled=false;
            inputModule.enabled=true;
            inputModule.AssignDefaultActions();
        }

        // ───────────────────────────── Main menu ─────────────────────────────
        void BuildMainMenu()
        {
            main=Page("Main menu",false);
            var vignette=Image("Vignette",main.transform,new Color(0,0,0,.9f));vignette.sprite=vignetteSprite;Stretch(vignette.rectTransform,Vector2.zero,Vector2.one);
            Motes(main.transform,new Color(.55f,1,.95f,.55f),46,17);

            // The seal of the vault turns slowly behind the location plate.
            var halo=Image("Seal glow",main.transform,new Color(cyan.r,cyan.g,cyan.b,.13f));halo.sprite=glowSprite;Anchor(halo.rectTransform,new Vector2(1,0),new Vector2(-120,150),new Vector2(980,980));
            menuRune=Art("Rune ring","runering",main.transform,new Color(1,1,1,.92f));Anchor(menuRune.rectTransform,new Vector2(1,0),new Vector2(-120,150),new Vector2(640,640));

            var panel=Image("Menu shade",main.transform,ink);panel.sprite=gradientSprite;
            Stretch(panel.rectTransform,Vector2.zero,new Vector2(0,1));panel.rectTransform.pivot=new Vector2(0,.5f);panel.rectTransform.sizeDelta=new Vector2(900,0);

            var tag=Group("Tag",panel.transform,66,28,560,20,0);
            Gem(tag,0,0,18);Code(Label(tag,"AURORA RIFT   /   OPERATION DESCENT",13,bronze,28,1,520,20),.1f,70);

            var title=Group("Title",panel.transform,48,42,640,184,.05f);
            var glowBehind=Image("Logo light",title,new Color(cyan.r,cyan.g,cyan.b,.10f));glowBehind.sprite=glowSprite;Place(glowBehind.rectTransform,-60,-30,760,250);
            var logo=Art("Logo","logo",title,Color.white);Place(logo.rectTransform,0,0,640,183.5f);
            logoGlow=Art("Logo rift","logo_glow",title,cyan);Place(logoGlow.rectTransform,0,0,640,183.5f);

            var sub=Group("Subtitle",panel.transform,66,216,600,30,.14f);
            Rule(sub,0,14,54);Code(Label(sub,"T H E   D E S C E N T",21,aether,70,2,330,28),.35f,30);Rule(sub,300,14,220);

            var story=Group("Story",panel.transform,66,256,540,76,.2f);
            var tale=Code(Label(story,"An ancient vault. A fractured reality.\nDescend with Relay, awaken the Aether Core\nand seal the rift before it spreads.",17,new Color(.84f,.91f,.90f),0,0,540,84),.8f,58);tale.lineSpacing=1.22f;

            mainStart=Row(panel.transform,"01","START MISSION",60,342,420,56,flow.StartMission,cyan,true,.30f);
            Row(panel.transform,"02","FIELD MANUAL",60,402,420,48,flow.ShowControls,cyan,false,.36f);
            VolumeRow(panel.transform,"03",60,454,420,48,.42f);
            Row(panel.transform,"04","QUIT",60,506,420,48,flow.Quit,cyan,false,.48f);

            var hints=new GameObject("Hints",typeof(RectTransform)).GetComponent<RectTransform>();hints.SetParent(panel.transform,false);
            Anchor(hints,Vector2.zero,new Vector2(66,38),new Vector2(520,26));hints.pivot=Vector2.zero;hints.anchoredPosition=new Vector2(66,28);
            Reveal(hints.gameObject,.55f,new Vector2(0,-10));
            Keycap(hints,"ENTER",0,0,72,cyan);Label(hints,"SELECT",12,muted,82,5,80,18);
            Keycap(hints,"W / S",166,0,72,cyan);Label(hints,"NAVIGATE",12,muted,248,5,100,18);

            // Right-side status and location plate.
            var status=new GameObject("Status",typeof(RectTransform)).GetComponent<RectTransform>();status.SetParent(main.transform,false);
            Anchor(status,Vector2.one,new Vector2(-44,-40),new Vector2(320,40));status.pivot=Vector2.one;
            Reveal(status.gameObject,.4f,new Vector2(20,0));
            signalDot=Image("Signal dot",status,cyan);signalDot.sprite=glowSprite;Place(signalDot.rectTransform,302,0,18,18);
            var signal=Code(Label(status,"VAULT SIGNAL LIVE",13,cyan,0,1,294,18),.6f,40);signal.alignment=TextAnchor.UpperRight;
            var depth=Code(Label(status,"DEPTH 1,240 M   /   SECTOR 07",12,muted,0,22,320,18),.9f,50);depth.alignment=TextAnchor.UpperRight;

            var location=new GameObject("Location",typeof(RectTransform)).GetComponent<RectTransform>();location.SetParent(main.transform,false);
            Anchor(location,new Vector2(1,0),new Vector2(-44,44),new Vector2(420,96));location.pivot=new Vector2(1,0);location.anchoredPosition=new Vector2(-44,40);
            Reveal(location.gameObject,.5f,new Vector2(20,0));
            var locTag=Code(Label(location,"CURRENT LOCATION",12,bronze,0,0,420,18),.7f,40);locTag.alignment=TextAnchor.UpperRight;
            var locName=Code(Label(location,"AURORA VAULT",34,white,0,18,420,42,FontStyle.Bold),.9f,18);locName.alignment=TextAnchor.UpperRight;Glow(locName,Color.black,.75f);
            var locSub=Code(Label(location,"THE RIFT BENEATH THE WORLD",14,aether,0,62,420,20),1.3f,40);locSub.alignment=TextAnchor.UpperRight;

            scanline=Image("Scanline",main.transform,new Color(cyan.r,cyan.g,cyan.b,.04f));
            scanline.rectTransform.anchorMin=new Vector2(0,1);scanline.rectTransform.anchorMax=Vector2.one;scanline.rectTransform.pivot=new Vector2(.5f,.5f);scanline.rectTransform.sizeDelta=new Vector2(0,90);scanline.sprite=glowSprite;
        }

        // ───────────────────────────── Pause ─────────────────────────────
        void BuildPause()
        {
            pause=Page("Pause",true);
            Seal(pause.transform,.30f,cyan);
            Motes(pause.transform,new Color(.55f,1,.95f,.3f),24,31);
            var card=Card(pause,"THE RIFT HOLDS ITS BREATH","MISSION PAUSED",500,560,cyan);
            Label(card,"CURRENT OBJECTIVE",12,bronze,44,112,300,18);
            pauseObjective=Label(card,"",18,white,44,131,412,24,FontStyle.Bold);
            pauseTime=Label(card,"",12,muted,44,157,412,18);
            Rule(card,44,190,412);
            pauseResume=Row(card,"01","RESUME MISSION",40,206,420,54,flow.ResumeMission,cyan,true,.05f);
            Row(card,"02","FIELD MANUAL",40,264,420,46,flow.ShowControls,cyan,false,.1f);
            VolumeRow(card,"03",40,314,420,46,.15f);
            Row(card,"04","RESTART MISSION",40,364,420,46,flow.RestartMission,cyan,false,.2f);
            Row(card,"05","MAIN MENU",40,414,420,46,flow.MainMenu,cyan,false,.25f);
            Row(card,"06","QUIT",40,464,420,46,flow.Quit,cyan,false,.3f);
            Keycap(card,"ESC",316,520,52,cyan);Label(card,"RESUME",12,muted,376,525,90,18);
        }

        // ───────────────────────────── Field manual ─────────────────────────────
        void BuildControls()
        {
            controls=Page("Controls",true);
            Seal(controls.transform,.30f,cyan);
            var card=Card(controls,"ARC   /   PATHFINDER","FIELD MANUAL",760,616,cyan);
            string[] keys={"W A S D","MOUSE","LEFT CLICK","RIGHT CLICK","R","SPACE  x2","LEFT SHIFT","V","F","E","Q","ESC"};
            string[] actions={"Move","Look and aim","Fire the aether carbine","Look through the scope (first person)","Recharge the energy cell","Jump, then jump again in the air","Sprint","Switch first / third person","Use a gate or pick up a crate","Dawn beam (Sunlance, when it is full)","Place a sound decoy","Pause"};
            for(int i=0;i<keys.Length;i++)
            {
                float y=112+i*34;
                var row=Group("Binding "+keys[i],card,48,y,664,34,.04f+i*.03f);
                Keycap(row,keys[i],0,2,150,cyan,28);
                Code(Label(row,actions[i],17,white,176,6,470,24),.1f+i*.05f,70);
                if(i<keys.Length-1){var line=Image("Line",row,new Color(bronze.r,bronze.g,bronze.b,.10f));Place(line.rectTransform,176,34,488,1);}
            }
            controlsBack=Row(card,"<","BACK",44,530,672,52,flow.CloseControls,cyan,true,.4f);
        }

        // ───────────────────────────── Defeat ─────────────────────────────
        void BuildDefeat()
        {
            defeat=Page("Defeat",true);
            defeatVignette=Image("Ember vignette",defeat.transform,new Color(ember.r*.6f,ember.g*.2f,ember.b*.1f,.7f));defeatVignette.sprite=vignetteSprite;Stretch(defeatVignette.rectTransform,Vector2.zero,Vector2.one);
            Seal(defeat.transform,.26f,ember);
            Motes(defeat.transform,new Color(1,.5f,.3f,.45f),34,53);
            var card=Card(defeat,"ARC DOWN","",560,420,ember);
            var title=Group("Defeat title",card,44,62,480,64,.05f);
            defeatGhost=Label(title,"SIGNAL LOST",50,new Color(ember.r,ember.g,ember.b,.4f),0,0,480,64,FontStyle.Bold);
            var name=Code(Label(title,"SIGNAL LOST",50,white,0,0,480,64,FontStyle.Bold),.1f,16,ember);Glow(name,ember,.18f);
            Code(Label(card,"Pathfinder vitals flatlined. The rift still grows.\nRise again and finish the descent.",16,new Color(.93f,.86f,.80f),44,136,480,50),.7f,60,ember).lineSpacing=1.2f;
            Rule(card,44,202,472);
            retry=Row(card,"01","RETRY MISSION",40,218,480,56,flow.RestartMission,ember,true,.15f);
            Row(card,"02","MAIN MENU",40,280,480,48,flow.MainMenu,ember,false,.22f);
            Row(card,"03","QUIT",40,332,480,48,flow.Quit,ember,false,.29f);
        }

        // ───────────────────────────── Victory ─────────────────────────────
        void BuildVictory()
        {
            victory=Page("Victory",true);victoryGroup=victory.AddComponent<CanvasGroup>();
            var glow=Image("Core glow",victory.transform,new Color(cyan.r,cyan.g,cyan.b,.26f));glow.sprite=glowSprite;Center(glow.rectTransform,0,110,960,960);
            var rays=Image("Rays",victory.transform,Color.clear);victoryRays=rays.rectTransform;Center(victoryRays,0,110,900,900);
            for(int i=0;i<12;i++)
            {
                var ray=Image("Ray",victoryRays,new Color(cyan.r,cyan.g,cyan.b,.10f));ray.sprite=glowSprite;Center(ray.rectTransform,0,0,10,900);ray.rectTransform.localRotation=Quaternion.Euler(0,0,i*15);
            }
            var rune=Art("Return seal","runering",victory.transform,new Color(1,1,1,.85f));victoryRing=rune.rectTransform;Center(victoryRing,0,110,600,600);
            var shade=Image("Title shade",victory.transform,new Color(0,.01f,.015f,.72f));shade.sprite=glowSprite;Center(shade.rectTransform,0,110,900,420);
            Motes(victory.transform,new Color(.6f,1,.96f,.7f),60,71);

            CenterLabel(victory.transform,"AETHER CORE AWAKENED",16,bronze,0,212,750,24,.1f,30);
            var title=CenterLabel(victory.transform,"MISSION\nCOMPLETE",76,white,0,122,900,160,.2f,14);title.font=bold;title.lineSpacing=.92f;Glow(title,cyan,.2f);
            CenterLabel(victory.transform,"RIFT SEALED   ·   SKY RECLAIMED",20,aether,0,22,750,30,1.3f,34);

            var stats=Art("Stats","plate",victory.transform,Color.white,true);Center(stats.rectTransform,0,-46,600,66);Reveal(stats.gameObject,.45f,new Vector2(0,-10));
            StatCell(stats.transform,0,"MISSION TIME",out time);
            StatCell(stats.transform,1,"WARDEN",out var warden);warden.text="DEFEATED";
            StatCell(stats.transform,2,"RELAY",out var relay);relay.text="EXTRACTED";

            playAgain=Row(victory.transform,"01","PLAY AGAIN",0,0,380,54,flow.RestartMission,cyan,true,.55f);CenterRow(playAgain,-132);
            CenterRow(Row(victory.transform,"02","MAIN MENU",0,0,380,46,flow.MainMenu,cyan,false,.6f),-188);
            CenterRow(Row(victory.transform,"03","QUIT",0,0,380,46,flow.Quit,cyan,false,.65f),-240);
        }

        void StatCell(Transform parent,int column,string heading,out Text value)
        {
            float w=600f/3;
            var h=Label(parent,heading,11,bronze,column*w,12,w,16);h.alignment=TextAnchor.UpperCenter;
            value=Label(parent,"",18,white,column*w,30,w,24,FontStyle.Bold);value.alignment=TextAnchor.UpperCenter;
            if(column>0){var sep=Image("Sep",parent,new Color(bronze.r,bronze.g,bronze.b,.3f));Place(sep.rectTransform,column*w,14,1,38);}
        }

        // ───────────────────────────── HUD ─────────────────────────────
        void BuildHud()
        {
            hud=Page("Mission HUD",false);
            hurtVignette=Image("Hurt vignette",hud.transform,Color.clear);hurtVignette.sprite=vignetteSprite;Stretch(hurtVignette.rectTransform,Vector2.zero,Vector2.one);

            var plate=Art("Objective plate","plate",hud.transform,Color.white,true);objectivePlate=plate.rectTransform;Place(objectivePlate,24,22,344,72);
            var gem=Gem(objectivePlate,18,16,38);objectiveGem=gem.rectTransform;objectiveGem.pivot=new Vector2(.5f,.5f);objectiveGem.anchoredPosition=new Vector2(37,-36);
            Label(objectivePlate,"CURRENT OBJECTIVE",11,bronze,68,14,300,18);
            objective=Code(Label(objectivePlate,"",19,white,68,32,268,30,FontStyle.Bold),.15f,26);
            var locks=new GameObject("Chamber lock",typeof(RectTransform)).GetComponent<RectTransform>();locks.SetParent(objectivePlate,false);Place(locks,68,64,304,26);lockGroup=locks.gameObject.AddComponent<CanvasGroup>();
            lockLabel=Label(locks,"CHAMBER LOCK",12,muted,0,4,150,18);
            lockGems=new Image[6];for(int i=0;i<lockGems.Length;i++){Art("Seal "+i,"gem_off",locks,Color.white).rectTransform.Square(118+i*22,2,20);lockGems[i]=Art("Seal lit "+i,"gem_on",locks,Color.white);lockGems[i].rectTransform.Square(118+i*22,2,20);}

            // Vitals: a cracked-crystal heart and a crystal gauge. The ember strip shows what the last hit took.
            var vitals=new GameObject("Vitals",typeof(RectTransform)).GetComponent<RectTransform>();vitals.SetParent(hud.transform,false);Bottom(vitals,20,16,380,96);
            var gauge=Art("Gauge","bar_frame",vitals,Color.white,true);Place(gauge.rectTransform,74,52,276,32);
            healthChip=Gauge(gauge.transform,ember);healthFill=Gauge(gauge.transform,cyan);
            healthEmblem=Art("Vitals emblem","emblem_health",vitals,Color.white);Place(healthEmblem.rectTransform,0,4,90,90);
            health=Label(vitals,"",32,white,98,16,90,38,FontStyle.Bold);Glow(health,Color.black,.6f);
            var who=Label(vitals,"ARC",12,bronze,176,33,160,18);who.alignment=TextAnchor.UpperRight;Glow(who,Color.black,.6f);

            var magazine=new GameObject("Magazine",typeof(RectTransform)).GetComponent<RectTransform>();magazine.SetParent(hud.transform,false);BottomRight(magazine,20,16,380,96);
            var rack=Art("Shard rack","bar_frame",magazine,Color.white,true);Place(rack.rectTransform,30,52,276,32);
            pips=new Image[20];
            for(int i=0;i<pips.Length;i++){Shard(rack.transform,"shard_off",i);pips[i]=Shard(rack.transform,"shard_on",i);}
            ammoEmblem=Art("Cell emblem","emblem_ammo",magazine,Color.white);Place(ammoEmblem.rectTransform,290,4,90,90);
            ammunition=Label(magazine,"",32,white,152,16,130,38,FontStyle.Bold);ammunition.alignment=TextAnchor.UpperRight;Glow(ammunition,Color.black,.6f);
            reload=Label(magazine,"",13,gold,42,32,180,18);Glow(reload,Color.black,.6f);
            view=Label(magazine,"",12,muted,42,32,200,18);Glow(view,Color.black,.6f);

            var tip=new GameObject("Pause hint",typeof(RectTransform)).GetComponent<RectTransform>();tip.SetParent(hud.transform,false);tip.anchorMin=tip.anchorMax=new Vector2(1,1);tip.pivot=Vector2.one;tip.anchoredPosition=new Vector2(-24,-24);tip.sizeDelta=new Vector2(120,24);
            Keycap(tip,"ESC",20,0,44,cyan,22);Label(tip,"PAUSE",12,muted,72,4,60,18);

            promptPlate=Art("Prompt","plate",hud.transform,Color.white,true).rectTransform;promptPlate.anchorMin=promptPlate.anchorMax=new Vector2(.5f,0);promptPlate.pivot=new Vector2(.5f,0);promptPlate.anchoredPosition=new Vector2(0,128);promptPlate.sizeDelta=new Vector2(300,46);promptGroup=promptPlate.gameObject.AddComponent<CanvasGroup>();promptGroup.alpha=0;
            Keycap(promptPlate,"F",14,10,34,cyan,26);promptText=Code(Label(promptPlate,"",16,white,60,13,230,24),0,60);

            var aim=new GameObject("Reticle",typeof(RectTransform)).GetComponent<RectTransform>();aim.SetParent(hud.transform,false);Center(aim,0,0,2,2);reticleGroup=aim.gameObject.AddComponent<CanvasGroup>();
            reticle=new Image[5];for(int i=0;i<4;i++){reticle[i]=Art("Tick","tick",aim,Color.white);reticle[i].rectTransform.localRotation=Quaternion.Euler(0,0,i*90);Edge(reticle[i]);}
            reticle[4]=Image("Dot",aim,Color.white);Center(reticle[4].rectTransform,0,0,2.4f,2.4f);reticle[4].rectTransform.localRotation=Quaternion.Euler(0,0,45);Edge(reticle[4]);
            hitMarks=new Image[4];for(int i=0;i<4;i++){hitMarks[i]=Art("Hit mark","tick",aim,Color.clear);hitMarks[i].rectTransform.localRotation=Quaternion.Euler(0,0,45+i*90);}
            hurtArc=Art("Hit direction","hit_arc",hud.transform,Color.clear);Center(hurtArc.rectTransform,0,0,430,430);
        }

        static void Edge(Graphic g){var o=g.gameObject.AddComponent<Outline>();o.effectColor=new Color(0,0,0,.55f);o.effectDistance=new Vector2(1,-1);}

        Image Gauge(Transform frame,Color color)
        {
            var fill=Art("Gauge fill","bar_fill",frame,color);Place(fill.rectTransform,17,10,242,12);
            fill.type=UnityEngine.UI.Image.Type.Filled;fill.fillMethod=UnityEngine.UI.Image.FillMethod.Horizontal;fill.fillOrigin=0;return fill;
        }

        Image Shard(Transform rack,string name,int i){var s=Art("Cell "+i,name,rack,Color.white);Place(s.rectTransform,17.5f+i*12.1f,5.5f,11.8f,21);return s;}

        // ───────────────────────────── Boss ─────────────────────────────
        void BuildBoss()
        {
            bossPage=Page("Rift Warden",false);
            bossTop=Bar("Top letterbox",true,78,out _);bossTop.SetParent(bossPage.transform,false);
            bossBottom=Bar("Bottom letterbox",false,78,out _);bossBottom.SetParent(bossPage.transform,false);

            var name=new GameObject("Boss title",typeof(RectTransform)).GetComponent<RectTransform>();name.SetParent(bossPage.transform,false);Center(name,0,-146,1100,170);bossTitleGroup=name.gameObject.AddComponent<CanvasGroup>();
            var shade=Image("Title shade",name,new Color(.03f,0,.05f,.78f));shade.sprite=glowSprite;Center(shade.rectTransform,0,0,1200,220);
            bossTitle=Code(Label(name,"",82,new Color(.97f,.93f,1f),0,0,1100,100,FontStyle.Bold),0,13,violet);bossTitle.alignment=TextAnchor.MiddleCenter;Center(bossTitle.rectTransform,0,16,1100,100);Glow(bossTitle,violet,.3f);
            bossSubtitle=Code(Label(name,"",20,violet,0,0,1100,30),.9f,34,violet);bossSubtitle.alignment=TextAnchor.MiddleCenter;Center(bossSubtitle.rectTransform,0,-52,1100,30);

            var bar=new GameObject("Boss health",typeof(RectTransform)).GetComponent<RectTransform>();bar.SetParent(bossPage.transform,false);bar.anchorMin=bar.anchorMax=new Vector2(.5f,1);bar.pivot=new Vector2(.5f,1);bar.anchoredPosition=new Vector2(0,-20);bar.sizeDelta=new Vector2(520,66);bossGroup=bar.gameObject.AddComponent<CanvasGroup>();
            bossName=Label(bar,"",20,new Color(.96f,.91f,1f),20,0,340,26,FontStyle.Bold);Glow(bossName,Color.black,.7f);
            bossPhase=Code(Label(bar,"",14,cyan,220,6,280,20),0,40);bossPhase.alignment=TextAnchor.UpperRight;Glow(bossPhase,Color.black,.7f);
            var frame=Art("Boss gauge","bar_frame",bar,new Color(.92f,.82f,1f),true);Place(frame.rectTransform,0,26,520,34);
            bossChip=Gauge(frame.transform,new Color(1,.86f,.70f));bossFill=Gauge(frame.transform,violet);
            foreach(var fill in new[]{bossChip,bossFill})Place(fill.rectTransform,17,10.5f,486,13);
            var notch=Image("Core notch",frame.transform,new Color(1,1,1,.8f));bossNotch=notch.rectTransform;Place(bossNotch,17,7,2,20);
        }

        // ───────────────────────────── Cinematic ─────────────────────────────
        RectTransform Bar(string name,bool top,float height,out RectTransform strip)
        {
            var bar=Image(name,canvas,Color.black);var r=bar.rectTransform;
            if(top){Stretch(r,new Vector2(0,1),Vector2.one);r.pivot=new Vector2(.5f,1);}else{Stretch(r,Vector2.zero,new Vector2(1,0));r.pivot=new Vector2(.5f,0);}
            r.sizeDelta=new Vector2(0,height);
            var frieze=Art("Frieze","frieze",r,Color.white);frieze.type=UnityEngine.UI.Image.Type.Tiled;strip=frieze.rectTransform;
            Stretch(strip,top?Vector2.zero:new Vector2(0,1),top?new Vector2(1,0):Vector2.one);strip.pivot=new Vector2(.5f,top?1:0);strip.sizeDelta=new Vector2(0,20);strip.anchoredPosition=Vector2.zero;
            return r;
        }

        void BuildCinematic()
        {
            cinematic=Page("Mission cinematic",false);
            letterTop=Bar("Top letterbox",true,56,out _);letterTop.SetParent(cinematic.transform,false);
            letterBottom=Bar("Bottom letterbox",false,140,out _);letterBottom.SetParent(cinematic.transform,false);
            captionTag=Code(Label(letterBottom,"",12,bronze,0,0,0,0),0,46,bronze);captionTag.alignment=TextAnchor.UpperCenter;CaptionLine(captionTag,12,18);
            captionTitle=Code(Label(letterBottom,"",32,white,0,0,0,0,FontStyle.Bold),.15f,24);captionTitle.alignment=TextAnchor.UpperCenter;CaptionLine(captionTitle,30,40);Glow(captionTitle,cyan,.12f);
            caption=Code(Label(letterBottom,"",19,new Color(.80f,.92f,.92f),0,0,0,0),.75f,46);caption.alignment=TextAnchor.UpperCenter;CaptionLine(caption,74,54);caption.lineSpacing=1.15f;
            beatGems=new Image[MissionFlowController.IntroBeats.Length-1];
            for(int i=0;i<beatGems.Length;i++)
            {
                var off=Art("Beat "+i,"gem_off",letterTop,Color.white);beatGems[i]=Art("Beat lit "+i,"gem_on",letterTop,Color.white);
                foreach(var g in new[]{off,beatGems[i]})Center(g.rectTransform,(i-(beatGems.Length-1)*.5f)*30,0,22,22);
            }
            skip=Row(cinematic.transform,">>","SKIP  /  SPACE",0,0,230,46,flow.SkipIntroduction,cyan,false,.6f);
            BottomRight(skip.GetComponent<RectTransform>(),26,172,230,46);
        }
        static void CaptionLine(Text t,float y,float h){var r=t.rectTransform;r.anchorMin=new Vector2(0,1);r.anchorMax=Vector2.one;r.pivot=new Vector2(.5f,1);r.offsetMin=new Vector2(60,-y-h);r.offsetMax=new Vector2(-60,-y);}

        // ───────────────────────────── State ─────────────────────────────
        public void Show(MissionState state)
        {
            MenuRowButton.PageOpened();
            main.SetActive(state==MissionState.MainMenu);pause.SetActive(state==MissionState.Paused);controls.SetActive(state==MissionState.Controls);
            defeat.SetActive(state==MissionState.Defeat);victory.SetActive(state==MissionState.Victory);hud.SetActive(state==MissionState.Playing);bossPage.SetActive(state==MissionState.Playing);
            if(state==MissionState.Introduction||state==MissionState.Ending){captionTag.text=captionTitle.text=caption.text="";}
            cinematic.SetActive(state==MissionState.Introduction||state==MissionState.Ending);skip.gameObject.SetActive(state==MissionState.Introduction);
            fade.color=Color.clear;
            Button selected=state==MissionState.MainMenu?mainStart:state==MissionState.Paused?pauseResume:state==MissionState.Controls?controlsBack:state==MissionState.Defeat?retry:state==MissionState.Victory?playAgain:null;
            if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(selected!=null?selected.gameObject:null);
        }

        static readonly string[,] intro={
            {"RIFT LOG   01","AURORA VAULT","A fractured core is tearing reality apart."},
            {"RIFT LOG   02","THE RIFT WARDEN","It broke the core. Now it guards the breach."},
            {"RIFT LOG   03","ARC AND RELAY","Descend into the vault. Defeat the Warden.\nAwaken the Aether Core. Seal the breach."}};

        void Speak(string tag,string title,string line)
        {
            Say(captionTag,tag);Say(captionTitle,title);Say(caption,line);
        }
        static void Say(Text label,string text){if(label.text==text)return;label.text=text;var code=label.GetComponent<RiftCodeText>();if(code!=null&&label.isActiveAndEnabled)code.Play();}

        public void Tick(MissionFlowController mission,LocalCombatDriver driver)
        {
            float t=mission.StateSeconds,now=Time.unscaledTime,dt=Time.unscaledDeltaTime;
            foreach(var label in volumeLabels)label.text=GameSettings.VolumeLabel;
            if(main.activeSelf)
            {
                menuRune.rectTransform.localRotation=Quaternion.Euler(0,0,now*2.2f);
                signalDot.color=new Color(cyan.r,cyan.g,cyan.b,.4f+.6f*Mathf.Abs(Mathf.Sin(now*2.2f)));
                scanline.rectTransform.anchoredPosition=new Vector2(0,-Mathf.Repeat(now*.12f,1.3f)*canvas.rect.height);
                // The wound in the logo breathes, and now and then it flares.
                float flare=Mathf.Pow(Mathf.Max(0,Mathf.Sin(now*.9f)*Mathf.Sin(now*2.3f+1)),6);
                logoGlow.color=new Color(cyan.r,1,1,.10f+.14f*(1+Mathf.Sin(now*1.7f))+.6f*flare);
            }
            if(defeat.activeSelf)
            {
                defeatVignette.color=new Color(.42f,.05f,.02f,.42f+.12f*Mathf.Sin(now*2));
                Glitch(defeatGhost,null,now,6f);
            }
            if(mission.State==MissionState.Paused)
            {
                pauseObjective.text=mission.Objective.ToUpperInvariant();
                pauseTime.text="MISSION TIME   "+TimeSpan.FromSeconds(mission.MissionSeconds).ToString(@"mm\:ss");
            }
            if(mission.State==MissionState.Playing)
            {
                bool introduction=mission.BossIntroPlaying;
                hud.SetActive(!introduction);
                if(!introduction)TickHud(mission,driver,now,dt);
                TickBoss(driver,introduction);
            }
            if(mission.State==MissionState.Introduction||mission.State==MissionState.Ending)
            {
                float bars=1-Mathf.Pow(1-Mathf.Clamp01(t/.6f),3);
                letterTop.sizeDelta=new Vector2(0,56*bars);letterBottom.sizeDelta=new Vector2(0,140*bars);
                foreach(var g in beatGems){g.gameObject.SetActive(mission.State==MissionState.Introduction);}
            }
            if(mission.State==MissionState.Introduction)
            {
                int beat=mission.IntroBeat;Speak(intro[beat,0],intro[beat,1],intro[beat,2]);
                for(int i=0;i<beatGems.Length;i++)beatGems[i].color=new Color(1,1,1,Mathf.MoveTowards(beatGems[i].color.a,i<=beat?1:0,dt*3));
            }
            if(mission.State==MissionState.Ending)
            {
                if(t<3)Speak("THE BREACH FALLS SILENT","RIFT WARDEN DEFEATED","");
                else if(t<5.8f)Speak("RIFT LOG   04","AETHER CORE AWAKENING","The breach is sealed. Reality is stabilizing.");
                else Speak("RIFT LOG   05","RETURN GATE ACTIVE","Arc and Relay: passage secured.");
                fade.color=new Color(.7f,1,1,Mathf.InverseLerp(8.1f,9.4f,t));
            }
            if(mission.State==MissionState.Victory)
            {
                victoryGroup.alpha=Mathf.Clamp01(t/.6f);
                victoryRing.localRotation=Quaternion.Euler(0,0,now*3);
                victoryRing.localScale=Vector3.one*(1+Mathf.Sin(now*1.5f)*.015f);
                victoryRays.localRotation=Quaternion.Euler(0,0,-now*2);
                time.text=TimeSpan.FromSeconds(mission.MissionSeconds).ToString(@"mm\:ss");
            }
        }

        void TickHud(MissionFlowController mission,LocalCombatDriver driver,float now,float dt)
        {
            if(feedback==null&&driver.Feedback!=null)
            {
                feedback=driver.Feedback;feedback.WasHurt+=Hurt;feedback.HitConfirmed+=Marked;
                chamber=FindAnyObjectByType<ChamberReleaseController>();doors=FindObjectsByType<DungeonHoldingDoor>();interactor=driver.GetComponent<PlayerInteractor>();
            }
            Say(objective,mission.Objective);
            objectiveGem.localScale=Vector3.one*(1+.06f*Mathf.Sin(now*3));

            // Chamber lock: one gem per guardian of the first court. The plate folds away once the lock is broken.
            bool locked=chamber!=null&&chamber.isActiveAndEnabled&&!chamber.Released&&chamber.TotalEnemies>0;
            shownLock=shownLock<0?(locked?1:0):Mathf.MoveTowards(shownLock,locked?1:0,dt*1.6f);
            objectivePlate.sizeDelta=new Vector2(344,Mathf.Lerp(72,100,Mathf.SmoothStep(0,1,shownLock)));lockGroup.alpha=Mathf.Clamp01(shownLock*2-1);
            if(locked)
            {
                bool gems=chamber.TotalEnemies<=lockGems.Length;
                lockLabel.text=gems?"CHAMBER LOCK":"CHAMBER LOCK   "+chamber.DefeatedEnemies+" / "+chamber.TotalEnemies;
                for(int i=0;i<lockGems.Length;i++)
                {
                    bool used=gems&&i<chamber.TotalEnemies;lockGems[i].transform.parent.GetChild(1+i*2).gameObject.SetActive(used);lockGems[i].gameObject.SetActive(used);
                    lockGems[i].color=new Color(1,1,1,Mathf.MoveTowards(lockGems[i].color.a,i<chamber.DefeatedEnemies?1:0,dt*2));
                }
            }

            float hp=driver.vitals.Health,max=Mathf.Max(1,driver.vitals.MaximumHealth),fraction=Mathf.Clamp01(hp/max);
            health.text=Mathf.CeilToInt(hp).ToString();
            healthFill.fillAmount=Mathf.MoveTowards(Mathf.Lerp(healthFill.fillAmount,fraction,1-Mathf.Exp(-14*dt)),fraction,dt*.05f);
            healthChip.fillAmount=healthChip.fillAmount<fraction?fraction:now-hurtAt>.5f?Mathf.MoveTowards(healthChip.fillAmount,fraction,dt*.45f):healthChip.fillAmount;
            bool low=fraction<=.35f;float beat=Mathf.Pow(Mathf.Abs(Mathf.Sin(now*4.2f)),3);
            healthFill.color=low?Color.Lerp(ember,gold,beat):cyan;health.color=low?Color.Lerp(ember,white,beat):white;
            healthEmblem.color=low?Color.Lerp(Color.white,ember,.55f):Color.white;healthEmblem.rectTransform.localScale=Vector3.one;

            var mag=driver.Magazine;
            if(mag.Rounds!=lastRounds){if(lastRounds>=0)roundsPulse=1;lastRounds=mag.Rounds;}
            roundsPulse=Mathf.MoveTowards(roundsPulse,0,dt*7);
            bool dry=mag.Rounds<=5&&!mag.IsReloading;
            ammunition.text=mag.IsReloading?"--":mag.Rounds.ToString();ammunition.color=dry?gold:white;ammunition.rectTransform.localScale=Vector3.one*(1+.07f*roundsPulse);
            reload.text=mag.IsReloading?"RECHARGING  "+((1-mag.ReloadProgress)*mag.reloadDuration).ToString("0.0")+"s":dry?"R   RECHARGE":"";
            view.text=mag.IsReloading||dry?"":driver.IsFirstPerson?"V   FIRST PERSON":"V   THIRD PERSON";
            int lit=mag.IsReloading?Mathf.FloorToInt(mag.ReloadProgress*pips.Length):mag.Rounds;
            for(int i=0;i<pips.Length;i++){var c=mag.IsReloading?gold:dry?gold:cyan;pips[i].color=new Color(c.r,c.g,c.b,Mathf.MoveTowards(pips[i].color.a,i<lit?1:0,dt*9));}

            // Aim: the ticks open with recoil and movement, and turn amber when a wall is in the way of the muzzle.
            bool scoped=feedback!=null&&feedback.IsScopeActive;reticleGroup.alpha=scoped?0:1;
            float want=feedback==null?0:feedback.FireStrength*9+(feedback.Grounded?0:5)+feedback.SprintAmount*9+Mathf.Clamp01(driver.PlanarSpeed/7)*4;
            spread=Mathf.Lerp(spread,want,1-Mathf.Exp(-22*dt));
            var tint=driver.ShotBlocked?new Color(1,.55f,.18f):new Color(.88f,1,.98f);float strength=.92f-.5f*(feedback!=null?feedback.SprintAmount:0);
            for(int i=0;i<4;i++){var r=reticle[i].rectTransform;r.sizeDelta=new Vector2(4.6f,9.2f);r.anchoredPosition=(Vector2)(r.localRotation*new Vector3(0,9+spread));reticle[i].color=new Color(tint.r,tint.g,tint.b,strength);}
            reticle[4].color=new Color(tint.r,tint.g,tint.b,strength);
            float mark=1-Mathf.Clamp01((now-markAt)/.22f);
            for(int i=0;i<4;i++){var r=hitMarks[i].rectTransform;r.sizeDelta=new Vector2(5,11);r.anchoredPosition=(Vector2)(r.localRotation*new Vector3(0,15+6*(1-mark)));hitMarks[i].color=new Color(1,.93f,.72f,mark);}

            // Being hit: ember light from the edges and an arc that points at the attacker.
            float hurt=1-Mathf.Clamp01((now-hurtAt)/.55f);
            hurtVignette.color=new Color(.72f,.07f,.02f,Mathf.Max(hurt*.40f,low?.16f+.16f*beat:0));
            float arc=1-Mathf.Clamp01((now-hurtAt)/1.3f);
            if(arc>0&&hurtBy!=null&&driver.cameraView!=null)
            {
                Vector3 to=hurtBy.position-driver.transform.position;var look=driver.cameraView.transform.forward;
                hurtArc.rectTransform.localRotation=Quaternion.Euler(0,0,-Vector2.SignedAngle(new Vector2(to.x,to.z),new Vector2(look.x,look.z)));
            }
            hurtArc.color=new Color(1,.36f,.18f,hurtBy!=null?arc*.95f:0);

            TickLance(mission,driver,now,dt);
            string prompt=Prompt(driver);
            if(prompt.Length>0)Say(promptText,prompt);
            promptGroup.alpha=Mathf.MoveTowards(promptGroup.alpha,prompt.Length>0?1:0,dt*6);
        }

        void Hurt(Transform source){hurtBy=source;hurtAt=Time.unscaledTime;}
        void Marked(){markAt=Time.unscaledTime;}

        string Prompt(LocalCombatDriver driver)
        {
            string text=interactor!=null&&interactor.isActiveAndEnabled?interactor.CurrentPrompt:"";
            if(string.IsNullOrEmpty(text)&&doors!=null)foreach(var door in doors)if(door!=null&&door.InRange(driver.transform)){text=door.Prompt;break;}
            if(string.IsNullOrEmpty(text))return "";
            int cut=text.IndexOf('/');return (cut>=0&&cut<6?text.Substring(cut+1):text).Trim();
        }

        void TickBoss(LocalCombatDriver driver,bool introduction)
        {
            if(bossIntro==null)bossIntro=driver.boss.GetComponent<RiftBossIntro>();
            if(bossIntro==null){bossPage.SetActive(false);return;}
            float t=bossIntro.IntroTime,length=bossIntro.introSeconds;
            float bars=introduction?Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.5f,t))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(length-.2f,length+bossIntro.blendBackSeconds,t))):0;
            bossTop.sizeDelta=bossBottom.sizeDelta=new Vector2(0,78*bars);bossTop.gameObject.SetActive(bars>0);bossBottom.gameObject.SetActive(bars>0);
            bool named=introduction&&t>1.2f;
            bossTitleGroup.alpha=named?1-Mathf.InverseLerp(length-.5f,length,t):0;
            if(named){Say(bossTitle,bossIntro.bossName);Say(bossSubtitle,bossIntro.subtitle.ToUpperInvariant());}else if(!introduction)bossTitle.text=bossSubtitle.text="";
            var bloom=MissionFlowController.Instance!=null?MissionFlowController.Instance.Bloom:null;
            if(bloom!=null&&bloom.Playing)
            {
                bossTop.sizeDelta=bossBottom.sizeDelta=new Vector2(0,78*bloom.Bars);bossTop.gameObject.SetActive(bloom.Bars>0);bossBottom.gameObject.SetActive(bloom.Bars>0);
                bossTitleGroup.alpha=bloom.TitleAlpha;Say(bossTitle,bloom.Title);Say(bossSubtitle,bloom.Subtitle);bossGroup.alpha=0;return;
            }
            bossGroup.alpha=bossIntro.HudAlpha;if(bossIntro.HudAlpha<=0)return;
            // On narrow screens the bar drops below the objective plate instead of covering it.
            ((RectTransform)bossGroup.transform).anchoredPosition=new Vector2(0,canvas.rect.width<1260?-134:-20);
            bossName.text=bossIntro.bossName;Say(bossPhase,bossIntro.PhaseText);
            bossFill.fillAmount=bossIntro.ShownHealth;bossChip.fillAmount=bossIntro.ChipHealth;
            bossFill.color=driver.boss.CoreExposed?Color.Lerp(cyan,Color.white,.2f+.2f*Mathf.Sin(Time.unscaledTime*6)):violet;
            bossNotch.anchoredPosition=new Vector2(16+486*bossIntro.CoreShare,-7);
        }

        // Brief split on a title every few seconds.
        static void Glitch(Text a,Text b,float now,float period)
        {
            float phase=Mathf.Repeat(now,period);
            bool burst=phase<.18f||phase>1.1f&&phase<1.16f;
            float jitter=burst?Mathf.Sin(now*90)*6:0;
            if(a!=null)a.rectTransform.anchoredPosition=new Vector2(-2-jitter,burst?1:0);
            if(b!=null)b.rectTransform.anchoredPosition=new Vector2(2+jitter*.7f,burst?-1:0);
        }

        // ───────────────────────────── Builders ─────────────────────────────
        GameObject Page(string name,bool dim)
        {
            var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(canvas,false);Stretch(go.GetComponent<RectTransform>(),Vector2.zero,Vector2.one);
            if(dim)
            {
                var bg=go.AddComponent<Image>();bg.color=new Color(.004f,.014f,.02f,.82f);
                var vignette=Image("Vignette",go.transform,new Color(0,0,0,.9f));vignette.sprite=vignetteSprite;Stretch(vignette.rectTransform,Vector2.zero,Vector2.one);
            }
            go.SetActive(false);return go;
        }

        Transform Card(GameObject page,string tag,string title,float width,float height,Color accent)
        {
            var panel=Art("Card","panel",page.transform,accent==ember?new Color(1,.86f,.78f):Color.white,true);Center(panel.rectTransform,0,0,width,height);
            Reveal(panel.gameObject,0,new Vector2(0,-18));
            var sheen=Image("Sheen",panel.transform,new Color(accent.r,accent.g,accent.b,.07f));sheen.sprite=glowSprite;Place(sheen.rectTransform,40,-60,width-80,240);
            Code(Label(panel.transform,tag,12,bronze,44,34,width-88,18),.05f,60);
            if(!string.IsNullOrEmpty(title)){var t=Code(Label(panel.transform,title,38,white,44,54,width-88,48,FontStyle.Bold),.12f,26,accent);Glow(t,accent,.14f);}
            return panel.transform;
        }

        void Seal(Transform page,float alpha,Color color)
        {
            var glow=Image("Seal glow",page,new Color(color.r,color.g,color.b,.10f));glow.sprite=glowSprite;Center(glow.rectTransform,0,0,1200,1200);
            var ring=Art("Rune seal","runering",page,new Color(color==ember?1:.8f,color==ember?.6f:1,color==ember?.5f:1,alpha));Center(ring.rectTransform,0,0,860,860);ring.gameObject.AddComponent<SlowSpin>().degreesPerSecond=1.6f;
        }

        void VolumeRow(Transform parent,string number,float x,float y,float w,float h,float delay)
        {
            var row=Row(parent,number,"SOUND",x,y,w,h,GameSettings.StepVolume,cyan,false,delay);volumeLabels.Add(row.GetComponent<MenuRowButton>().label);
        }

        Button Row(Transform parent,string number,string text,float x,float y,float w,float h,Action action,Color accent,bool primary,float delay)
        {
            var root=Image(text,parent,new Color(0,0,0,0));root.raycastTarget=true;Place(root.rectTransform,x,y,w,h);
            var bg=Art("Plate","button",root.transform,primary?Color.white:new Color(.78f,.80f,.82f,.92f),true);Stretch(bg.rectTransform,Vector2.zero,Vector2.one);
            var sweep=Image("Sweep",root.transform,new Color(accent.r,accent.g,accent.b,.30f));sweep.sprite=gradientSprite;Stretch(sweep.rectTransform,Vector2.zero,Vector2.one);sweep.rectTransform.pivot=new Vector2(0,.5f);sweep.rectTransform.offsetMin=new Vector2(7,8);sweep.rectTransform.offsetMax=new Vector2(-7,-8);
            var glow=Art("Lit edge","button_glow",root.transform,Color.clear,true);Stretch(glow.rectTransform,Vector2.zero,Vector2.one);
            float size=primary?30:26;
            var off=Art("Gem","gem_off",root.transform,Color.white);var on=Art("Gem lit","gem_on",root.transform,Color.clear);
            foreach(var g in new[]{off,on}){var r=g.rectTransform;r.anchorMin=r.anchorMax=new Vector2(0,.5f);r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(30,0);r.sizeDelta=new Vector2(size,size);}
            var label=Label(root.transform,text,primary?21:18,white,56,0,w-96,h,FontStyle.Bold);label.alignment=TextAnchor.MiddleLeft;
            var chevron=Label(root.transform,">",18,accent,0,0,20,h,FontStyle.Bold);chevron.alignment=TextAnchor.MiddleRight;
            chevron.rectTransform.anchorMin=chevron.rectTransform.anchorMax=new Vector2(1,.5f);chevron.rectTransform.pivot=new Vector2(1,.5f);chevron.rectTransform.anchoredPosition=new Vector2(-22,0);
            Code(label,delay+.1f,46,accent).GetComponent<RiftCodeText>().retypeOnChange=text!="SOUND";

            var button=root.gameObject.AddComponent<Button>();button.targetGraphic=root;button.transition=Selectable.Transition.None;
            button.onClick.AddListener(()=>action());
            var fx=root.gameObject.AddComponent<MenuRowButton>();
            fx.sweep=sweep.rectTransform;fx.glow=glow;fx.gem=on;fx.label=label;fx.chevron=chevron;
            fx.accent=accent;fx.idleLabel=primary?new Color(.92f,.98f,.97f):new Color(.80f,.86f,.86f);fx.activeLabel=Color.white;fx.labelX=56;fx.idleSweep=0;
            Reveal(root.gameObject,delay,new Vector2(-24,0));
            return button;
        }

        static void CenterRow(Button button,float y){var r=button.GetComponent<RectTransform>();var size=r.sizeDelta;Center(r,0,y,size.x,size.y);}

        Transform Group(string name,Transform parent,float x,float y,float w,float h,float delay)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);Place(rect,x,y,w,h);
            Reveal(rect.gameObject,delay,new Vector2(-24,0));return rect;
        }

        Text CenterLabel(Transform parent,string text,int size,Color color,float x,float y,float w,float h,float delay,float speed)
        {
            var label=Label(parent,text,size,color,0,0,w,h);Center(label.rectTransform,x,y,w,h);label.alignment=TextAnchor.MiddleCenter;
            Code(label,delay,speed);return label;
        }

        // Rift code: the label types itself in as runes that settle into letters.
        static Text Code(Text label,float delay,float speed) => Code(label,delay,speed,new Color(.35f,1f,.97f));
        static Text Code(Text label,float delay,float speed,Color spark)
        {
            var code=label.gameObject.AddComponent<RiftCodeText>();code.delay=delay;code.lettersPerSecond=speed;code.spark=spark;code.Play();return label;
        }

        void Keycap(Transform parent,string key,float x,float y,float w,Color accent,float h=26)
        {
            var cap=Art("Key "+key,"key",parent,Color.white,true);Place(cap.rectTransform,x,y,w,h);
            var text=Label(cap.transform,key,12,accent,0,0,w,h,FontStyle.Bold);Stretch(text.rectTransform,Vector2.zero,Vector2.one);text.rectTransform.offsetMin=new Vector2(0,3);text.alignment=TextAnchor.MiddleCenter;
        }

        // Bronze rule with a small diamond at its start.
        void Rule(Transform parent,float x,float y,float w)
        {
            var line=Image("Rule",parent,new Color(bronze.r,bronze.g,bronze.b,.55f));Place(line.rectTransform,x,y,w,1.4f);
            var d=Image("Rule diamond",parent,bronze);var r=d.rectTransform;r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,-y-.7f);r.sizeDelta=new Vector2(6,6);r.localRotation=Quaternion.Euler(0,0,45);
        }

        Image Gem(Transform parent,float x,float y,float size){var g=Art("Gem","gem_on",parent,Color.white);Place(g.rectTransform,x,y,size,size);return g;}

        void Motes(Transform parent,Color color,int count,int seed)
        {
            var go=new GameObject("Aether motes",typeof(RectTransform));go.transform.SetParent(parent,false);Stretch((RectTransform)go.transform,Vector2.zero,Vector2.one);
            go.AddComponent<MenuMotes>().Build(glowSprite,color,count,seed);
        }

        static void Glow(Text text,Color color,float alpha)
        {
            var near=text.gameObject.AddComponent<Outline>();near.effectColor=new Color(color.r,color.g,color.b,alpha);near.effectDistance=new Vector2(2,-2);
            var far=text.gameObject.AddComponent<Shadow>();far.effectColor=new Color(color.r,color.g,color.b,alpha*.6f);far.effectDistance=new Vector2(0,-4);
        }

        static void Reveal(GameObject go,float delay,Vector2 offset)
        {
            if(go.GetComponent<CanvasGroup>()==null)go.AddComponent<CanvasGroup>();
            var reveal=go.AddComponent<MenuReveal>();reveal.delay=delay;reveal.offset=offset;
        }

        /// <summary>An image from Resources/Interface; sliced for plates that stretch. Falls back to a flat tint if the art is missing.</summary>
        Image Art(string name,string file,Transform parent,Color color,bool sliced=false)
        {
            if(!art.TryGetValue(file,out var sprite)){sprite=Resources.Load<Sprite>("Interface/"+file);art[file]=sprite;if(sprite==null)Debug.LogWarning("Interface art is missing: "+file,this);}
            var image=Image(name,parent,color);image.sprite=sprite;if(sliced)image.type=UnityEngine.UI.Image.Type.Sliced;return image;
        }

        Image Image(string name,Transform parent,Color color)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);var result=go.GetComponent<Image>();result.color=color;result.raycastTarget=false;return result;
        }

        Text Label(Transform parent,string text,int size,Color color,float x,float y,float w,float h,FontStyle style=FontStyle.Normal)
        {
            var go=new GameObject(text.Length>25?text.Substring(0,25):text,typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);
            var result=go.GetComponent<Text>();result.font=style==FontStyle.Bold?bold:font;result.text=text;result.fontSize=size;result.color=color;result.raycastTarget=false;
            result.verticalOverflow=VerticalWrapMode.Overflow;result.horizontalOverflow=HorizontalWrapMode.Wrap;
            Place(result.rectTransform,x,y,w,h);return result;
        }

        static void Stretch(RectTransform rect,Vector2 min,Vector2 max){rect.anchorMin=min;rect.anchorMax=max;rect.offsetMin=rect.offsetMax=Vector2.zero;}
        static void Place(RectTransform rect,float x,float y,float w,float h){rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(w,h);}
        static void Center(RectTransform rect,float x,float y,float w,float h){rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=new Vector2(x,y);rect.sizeDelta=new Vector2(w,h);}
        static void Anchor(RectTransform rect,Vector2 anchor,Vector2 position,Vector2 size){rect.anchorMin=rect.anchorMax=anchor;rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=position;rect.sizeDelta=size;}
        static void Bottom(RectTransform rect,float x,float y,float w,float h){rect.anchorMin=rect.anchorMax=Vector2.zero;rect.pivot=Vector2.zero;rect.anchoredPosition=new Vector2(x,y);rect.sizeDelta=new Vector2(w,h);}
        static void BottomRight(RectTransform rect,float x,float y,float w,float h){rect.anchorMin=rect.anchorMax=new Vector2(1,0);rect.pivot=new Vector2(1,0);rect.anchoredPosition=new Vector2(-x,y);rect.sizeDelta=new Vector2(w,h);}

        // ───────────────────────────── Procedural sprites ─────────────────────────────
        void CreateSprites()
        {
            // Solid on the left, easing out to transparent: glass panels that melt into the scene.
            gradientSprite=MakeSprite(256,4,(u,v)=>{float a=u<.42f?1:1-Mathf.SmoothStep(0,1,(u-.42f)/.58f);return a;});
            vignetteSprite=MakeSprite(128,128,(u,v)=>{float d=Vector2.Distance(new Vector2(u,v),new Vector2(.5f,.5f))/.7071f;return Mathf.SmoothStep(0,1,Mathf.InverseLerp(.45f,1.05f,d));});
            glowSprite=MakeSprite(64,64,(u,v)=>{float d=Mathf.Clamp01(Vector2.Distance(new Vector2(u,v),new Vector2(.5f,.5f))*2);return (1-d)*(1-d);});
        }

        Sprite MakeSprite(int w,int h,Func<float,float,float> alpha)
        {
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var pixels=new Color[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)pixels[y*w+x]=new Color(1,1,1,Mathf.Clamp01(alpha((x+.5f)/w,(y+.5f)/h)));
            texture.SetPixels(pixels);texture.Apply();
            var sprite=Sprite.Create(texture,new Rect(0,0,w,h),new Vector2(.5f,.5f));
            owned.Add(texture);owned.Add(sprite);return sprite;
        }

        void OnDestroy(){DrawsHud=false;if(feedback!=null){feedback.WasHurt-=Hurt;feedback.HitConfirmed-=Marked;}foreach(var o in owned)if(o!=null)Destroy(o);}
    }

    static class RectShortcuts
    {
        public static void Square(this RectTransform r,float x,float y,float size){r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(size,size);}
    }
}
