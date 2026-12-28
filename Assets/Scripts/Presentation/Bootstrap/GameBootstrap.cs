using Overload.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Overload.Presentation
{
    public sealed partial class GameBootstrap : MonoBehaviour
    {
        GameSimulation game;
        Camera main;
        CameraJuice juice;
        readonly UnityInputBridge input = new UnityInputBridge();
        EntityRenderer entities;
        ArenaRenderer arena;
        VfxPool fx;
        HudView hud;
        PauseAndEndView victory;
        TitleAndMetaView title;
        SaveData profile;
        SaveManager saves;
        bool campaign,readOnly;
        float finaleLeft;
        LoadoutView loadout;
        DraftAndEventView draft;
        ShopModalView station;
        ItemPreview itemPreview;
        ProceduralSfx sound;
        ProceduralBgm music;
        float accumulator, elapsed;
        bool paused;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            new GameObject("Overload Protocol").AddComponent<GameBootstrap>();
        }

        void Awake()
        {
            main=Camera.main;
            juice=new CameraJuice(main);
            var db=ConfigLoader.Load();
            var font=FontResolver.Resolve();
            game=new GameSimulation(db,1,seed:unchecked((uint)System.Environment.TickCount));
            var art=new ProceduralSprites(transform);
            arena=new ArenaRenderer(art,db.Rules);
            entities=new EntityRenderer(art,game);
            new GameObject("Input",typeof(EventSystem),typeof(StandaloneInputModule));
            var ui=new UiFactory(main,font);
            fx=new VfxPool(art,ui,db);
            sound=new ProceduralSfx(gameObject);
            music=new ProceduralBgm(gameObject);
            hud=new HudView(ui,art,db,TogglePause,ToggleMute,OpenPanel);
            loadout=new LoadoutView(ui,db,()=>StartGame(loadout.Create()),ClosePanel);
            draft=new DraftAndEventView(ui,art,RefreshIntermission);
            void Preview(GameSimulation g,Gear gear)=>itemPreview.Show(g,gear,art);
            station=new ShopModalView(ui,art,RefreshIntermission,Preview);
            bool smoke=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-opSmoke")>=0;
            LoadProfile(smoke);
            title=new TitleAndMetaView(ui,art,db,profile,BeginCampaign,()=>{
                campaign=false;
                StartGame(new GameSimulation(db,1));
                OpenPanel();
            },Persist,()=>Application.Quit());
            victory=new PauseAndEndView(ui,art,Replay,ReturnHome,TogglePause,profile,SettingsChanged,Preview);
            itemPreview=new ItemPreview(ui,art);
            ApplySettings();
            music.Select(false);
            title.Show();
            if(saves?.Backup!=null) victory.Notify("原存档已备份为 .bak，已建立新档");
            if(readOnly) victory.Notify("存档不可用，本次进度仅在当前会话保留");
            hud.Render(game,campaign);
            if(smoke)
            {
                Debug.Log($"[M7] Player {Application.version} mode={Screen.fullScreenMode} background={Application.runInBackground}");
                Application.runInBackground=true;
                enabled=false;
                StartCoroutine(VerifyPlayer(ui));
            }
            Debug.Log($"[M7] Ready {Screen.width}x{Screen.height} / {db.Weapons.Length} weapons / {db.Enemies.Length} species");
        }

        void LoadProfile(bool smoke)
        {
            string folder=null;
            if(smoke)
            {
                string[] args=System.Environment.GetCommandLineArgs();
                int key=System.Array.IndexOf(args,"-opProfile");
                if(key<0 || key+1>=args.Length || !System.Guid.TryParse(args[key+1],out var id))
                    id=System.Guid.NewGuid();
                folder=System.IO.Path.Combine(Application.persistentDataPath,"QA",id.ToString("N"));
            }
            else if(Application.isBatchMode)
            {
                profile=new SaveData();
                return;
            }
            saves=new SaveManager(folder);
            try { profile=saves.Load(); }
            catch(System.Exception e) when(e is System.IO.IOException || e is System.UnauthorizedAccessException)
            {
                Debug.LogWarning("Profile unavailable: "+e.Message);
                saves=null;
                profile=new SaveData();
                readOnly=true;
            }
        }
        void Persist()
        {
            if(saves==null)
            {
                if(readOnly) victory.Notify("存档不可用，本次进度仅在当前会话保留");
                return;
            }
            try { saves.Write(profile); }
            catch(System.Exception e) when(e is System.IO.IOException || e is System.UnauthorizedAccessException)
            {
                Debug.LogWarning("Profile not saved: "+e.Message);
                victory.Notify("存档写入失败，请检查磁盘空间和权限");
            }
        }
        void Checkpoint(bool finish)
        {
            if(!campaign || game.Achievements.Settled) return;
            int unlocked=game.Achievements.Checkpoint(game,profile,finish);
            if(unlocked!=0)
            {
                string names="";
                for(int i=0;i<12;i++) if((unlocked & (1<<i))!=0)
                    names+=game.Data.Meta.achievements[i].name+"    ";
                victory.Notify("成就解锁    /    "+names);
            }
            Persist();
        }
        void BeginCampaign()
        {
            if(!profile.Available(title.Pilot)) return;
            campaign=true;
            StartGame(new GameSimulation(game.Data,1,seed:unchecked((uint)System.Environment.TickCount),
                pilot:title.Pilot,demo:title.Demo,profile:profile));
        }
        void Replay()
        {
            if(campaign) BeginCampaign();
            else StartGame(new GameSimulation(game.Data,1));
        }
        void ReturnHome()
        {
            Checkpoint(false);
            campaign=false;
            if(paused) TogglePause();
            victory.Hide();
            victory.Dismiss();
            draft.Hide();
            station.Hide();
            loadout.Hide();
            fx.Clear();
            sound.Stop();
            music.Select(false);
            title.Show();
        }
        void OnApplicationQuit()
        {
            if(campaign && game!=null) Checkpoint(game.Player.Hp<=0 || game.PhaseState==RunPhase.Complete);
        }
        void EndDefeat()
        {
            Checkpoint(true);
            music.Select(false);
            victory.Show(game,campaign);
        }

        void ApplySettings()
        {
            hud.SetMuted(profile.muted);
            victory.RefreshSettings();
            juice.ShakeEnabled=profile.shake;
            sound.SetVolume(profile.muted?0:profile.sfxPercent*.01f);
            music.SetVolume(profile.muted?0:profile.musicPercent*.01f);
            if(profile.muted || profile.sfxPercent==0) sound.Stop();
        }
        void ToggleMute()
        {
            profile.muted=!profile.muted;
            SettingsChanged(false);
        }
        void SettingsChanged(bool preview)
        {
            ApplySettings();
            if(preview) sound.Play(Cue.Pickup);
            Persist();
        }
        void OnDestroy()
        {
            music?.Dispose();
            sound?.Dispose();
        }
        void TogglePause()
        {
            paused=!paused;
            input.Consume();
            hud.Pause(paused);
            victory.Pause(paused,campaign,game);
        }
        void StartGame(GameSimulation next)
        {
            if(paused) TogglePause();
            loadout.Hide();
            draft.Hide();
            station.Hide();
            victory.Hide();
            if(next!=game) victory.Dismiss();
            finaleLeft=0;
            title.Hide();
            game=next;
            sound.Stop();
            music.Select(game.BossWave);
            fx.PilotIndex=game.PilotIndex;
            fx.Clear();
            accumulator=elapsed=0;
            input.Consume();
            hud.Render(game,campaign);
        }
        void RefreshIntermission()
        {
            DrainEvents();
            input.Consume();
            if(game.Cleared || game.PhaseState==RunPhase.Playing)
                Checkpoint(game.PhaseState==RunPhase.Complete);
            if(game.PhaseState==RunPhase.Playing)
            {
                StartGame(game);
                return;
            }
            if(game.BossWave && game.BossAlive==0 && !draft.Visible && !station.Visible)
            {
                finaleLeft=game.BossData.finale;
                return;
            }
            ShowIntermission();
        }
        void ShowIntermission()
        {
            music.Select(false);
            if(game.PhaseState==RunPhase.Draft || game.PhaseState==RunPhase.Protocol)
                draft.Show(game);
            else if(game.PhaseState==RunPhase.Shop)
            {
                draft.Hide();
                station.Show(game);
            }
            else if(game.PhaseState==RunPhase.Complete)
                victory.Show(game,campaign);
            else OpenPanel();
        }
        void OpenPanel() { if(!paused && !loadout.Open) loadout.Show(game); }
        void ClosePanel()
        {
            if(game.Player.Hp<=0 || game.Cleared) Restart();
            else loadout.Hide();
        }
        void Restart() => QuickChange(-1,false,false);
        void QuickChange(int gun,bool tier,bool enemy)
        {
            int type=enemy ? (game.Practice+1)%8 : game.Practice;
            var next=new GameSimulation(game.Data,game.TrainingMode && !enemy ? 0:game.WaveNumber,type);
            for(int i=0;i<game.SlotCount;i++)
            {
                var s=game.Slots[i];
                next.Equip(i,i==0 && gun>=0?(Gun)gun:s.Gun,tier && i==0?s.Tier%4+1:s.Tier);
            }
            StartGame(next);
        }
        void AdvanceFinale(float dt)
        {
            float slow=Mathf.Min(dt,finaleLeft)*.32f;
            elapsed+=slow;
            juice.Update(dt);
            arena.Render(elapsed,game.Zone);
            entities.Render(game,elapsed);
            fx.Render(slow);
            finaleLeft-=dt;
            if(finaleLeft<=.00001f)
            {
                finaleLeft=0;
                ShowIntermission();
            }
        }

#if UNITY_EDITOR
        public GameSimulation EditorGame=>game;
        public bool EditorVictory=>victory.Visible;
        public void EditorShortcut(KeyCode key)
        {
            int wave=key==KeyCode.F5?5:key==KeyCode.F6?10:key==KeyCode.F7?15:0;
            if(wave==0) return;
            campaign=false;
            var next=new GameSimulation(game.Data,wave);
            for(int i=0;i<game.SlotCount;i++)
                next.Equip(i,game.Slots[i].Gun,game.Slots[i].Tier);
            StartGame(next);
        }
        public void EditorTick(PlayerInput controls)
        {
            if(finaleLeft>0) AdvanceFinale(GameSimulation.Tick);
            else if(!game.Cleared)
            {
                DrawStep(controls);
                if(game.Cleared) RefreshIntermission();
            }
        }
#endif

        void Update()
        {
#if UNITY_EDITOR
            if(Input.GetKeyDown(KeyCode.F5)) EditorShortcut(KeyCode.F5);
            if(Input.GetKeyDown(KeyCode.F6)) EditorShortcut(KeyCode.F6);
            if(Input.GetKeyDown(KeyCode.F7)) EditorShortcut(KeyCode.F7);
#endif
            music.Update(Time.unscaledDeltaTime);
            victory.Tick();
            if(title.Visible)
            {
                title.Tick(Time.unscaledTime);
                if(Input.GetKeyDown(KeyCode.Escape)) title.Back();
                return;
            }
            if(itemPreview.Visible)
            {
                if(Input.GetKeyDown(KeyCode.Escape)) itemPreview.Hide();
                return;
            }
            if(victory.Visible) return;
            if(finaleLeft>0) { AdvanceFinale(Time.unscaledDeltaTime); return; }
            if(draft.Visible || station.Visible) return;
            if(!campaign && Input.GetKeyDown(KeyCode.R)) Restart();
            if(loadout.Open)
            {
                if(Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.Escape)) ClosePanel();
                return;
            }
            if(Input.GetKeyDown(KeyCode.Escape)) TogglePause();
            if(paused) return;
            if(!campaign)
            {
                if(Input.GetKeyDown(KeyCode.Tab)) { OpenPanel(); return; }
                for(int i=0;i<10;i++)
                    if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0+(i+1)%10))) QuickChange(i,false,false);
                if(Input.GetKeyDown(KeyCode.T)) QuickChange(-1,true,false);
                if(Input.GetKeyDown(KeyCode.Q)) QuickChange(-1,false,true);
            }
            input.Sample(main,game.Player.Pos);
            float dt=Mathf.Min(Time.unscaledDeltaTime,.1f);
            float active=Mathf.Max(0,dt-juice.Freeze);
            juice.Update(dt);
            accumulator+=active;
            while (accumulator>=GameSimulation.Tick && juice.Freeze<=0)
            {
                accumulator-=GameSimulation.Tick;
                elapsed+=GameSimulation.Tick;
                StepCombat(input.Consume());
                DrainEvents();
                if(game.Player.Hp<=0 || game.Cleared)
                {
                    if(game.TrainingMode) Restart();
                    else if(game.Cleared) RefreshIntermission();
                    else if(campaign) EndDefeat();
                    else OpenPanel();
                    break;
                }
            }
            arena.Render(elapsed,game.Zone);
            entities.Render(game,elapsed);
            fx.Render(active);
            hud.Render(game,campaign);
        }

        void StepCombat(PlayerInput controls)
        {
            controls.Pulse|=profile.autoPulse;
            game.Step(controls);
        }

        void DrainEvents()
        {
            while(game.Events.TryPop(out var e))
            {
                if(e.Emitter>0) e.Pos=EntityRenderer.FiringPoint(game,e.Emitter-1);
                fx.Feed(e,game.Player.Overclock>0);
                juice.Feed(e.Kind,game.Data.Rules.phaseStop);
                sound.Feed(e,game.Data);
            }
        }
    }
}
