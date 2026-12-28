using System.Collections;
using System.IO;
using Overload.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Overload.Presentation
{
    // Explicit -opSmoke invocation only. Exercise the same switch actions and draw path as play.
    public sealed partial class GameBootstrap
    {
        IEnumerator Snapshot(string name)
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            Canvas.ForceUpdateCanvases();
            int chinese=0, labels=0;
            foreach(var text in main.GetComponentsInChildren<UnityEngine.UI.Text>())
            {
                if(!text.isActiveAndEnabled || string.IsNullOrEmpty(text.text)) continue;
                int visible=Mathf.Max(0,text.cachedTextGenerator.characterCountVisible);
                if(visible==0 && !string.IsNullOrWhiteSpace(text.text))
                    Debug.LogError($"[SMOKE] Empty label on {name}: {text.text}");
                if(visible<text.text.TrimEnd().Length)
                {
                    foreach(char c in text.text.Substring(visible))
                        if(c>='\u4e00' && c<='\u9fff')
                        {
                            Debug.LogError($"[SMOKE] Truncated on {name} after {visible}: {text.text}");
                            break;
                        }
                }
                labels++;
                foreach(char c in text.text)
                {
                    if(c<'\u4e00' || c>'\u9fff') continue;
                    chinese++;
                    if(!text.font || !text.font.HasCharacter(c))
                        Debug.LogError($"[SMOKE] Missing glyph U+{(int)c:X4} on {name}");
                }
            }
            Debug.Log($"[TEXT] {name} labels={labels} Chinese={chinese}");
            var prior=RenderTexture.active;
            var surface=RenderTexture.GetTemporary(1280,720,24);
            main.targetTexture=surface;
            main.Render();
            RenderTexture.active=surface;
            var frame=new Texture2D(1280,720,TextureFormat.RGB24,false);
            frame.ReadPixels(new Rect(0,0,1280,720),0,0);
            frame.Apply();
            main.targetTexture=null;
            RenderTexture.active=prior;
            RenderTexture.ReleaseTemporary(surface);
            File.WriteAllBytes(Path.Combine("Logs/QA",name+".png"),frame.EncodeToPNG());
            Destroy(frame);
            Debug.Log("[SMOKE] "+name);
        }

        void DrawStep(PlayerInput input)
        {
            StepCombat(input);
            music.Update(GameSimulation.Tick);
            elapsed+=GameSimulation.Tick;
            DrainEvents();
            arena.Render(elapsed,game.Zone);
            entities.Render(game,elapsed);
            fx.Render(GameSimulation.Tick);
            hud.Render(game,campaign);
        }

        void Press(int x,int y)
        {
            Canvas.ForceUpdateCanvases();
            var pointer=new PointerEventData(EventSystem.current) { position=new Vector2(x,720-y) };
            var hits=new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer,hits);
            // A normal input module supplies both raycasts, including the world-space UI camera.
            if(hits.Count>0)
            {
                pointer.pointerPressRaycast=hits[0];
                pointer.pointerCurrentRaycast=hits[0];
            }
            if(hits.Count==0 || !ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,pointer,ExecuteEvents.pointerClickHandler))
                Debug.LogError($"[SMOKE] no button {x},{y}");
        }

        IEnumerator VerifyRun()
        {
            var run=new GameSimulation(game.Data,1,seed:10);
            run.Equip(0,Gun.Arc,4);
            run.Equip(1,Gun.Prism,4);
            run.Equip(2,Gun.Missile,4);
            run.Equip(3,Gun.Rail,4);
            StartGame(run);
            for(int w=0;w<5;w++)
            {
                for(int f=0;f<4500 && !run.Cleared && run.Player.Hp>0;f++)
                {
                    DrawStep(new PlayerInput { Move=Vec2.AtAngle(f*.012f), Pulse=true });
                    if(f%60==0) yield return null;
                }
                if(run.PhaseState!=RunPhase.Draft)
                {
                    Debug.LogError("[SMOKE] no draft W"+run.WaveNumber);
                    yield break;
                }
                RefreshIntermission();
                while(finaleLeft>0) AdvanceFinale(GameSimulation.Tick);
                yield return Snapshot("Draft"+run.WaveNumber);
                Press(278,536);
                if(run.PhaseState==RunPhase.Protocol)
                {
                    yield return Snapshot("Protocol");
                    Press(1002,536);
                }
                if(run.PhaseState!=RunPhase.Shop)
                {
                    Debug.LogError("[SMOKE] no shop");
                    yield break;
                }
                yield return Snapshot("Shop"+run.WaveNumber);
                if(w==0)
                {
                    Press(308,609);
                    var locked=run.Shop[0];
                    Press(820,84);
                    if(!locked.Locked || !run.Shop[0].Equals(locked)) Debug.LogError("[SMOKE] lock failed");
                    Press(185,198);
                    yield return Snapshot("Manage");
                    Press(798,402);
                }
                Debug.Log($"[SMOKE] W{run.WaveNumber}, HP {run.Player.Hp}, scrap {run.Player.Scrap}, kills {run.Kills}");
                if(w==4)
                {
                    // Real inventory, drops and shop prices. Sell one slot and lock a T1 until its pair appears.
                    Press(185,198);
                    yield return Snapshot("Sell");
                    Press(482,402);
                    if(run.SlotCount!=3) Debug.LogError("[SMOKE] sale failed");
                    Press(308,609);
                    if(run.Shop[0].Locked) Press(308,609);
                    int source=-1;
                    for(int attempt=0;attempt<6 && source<0;attempt++)
                    {
                        for(int i=0;i<4;i++) if(run.Shop[i].Tier==1) { source=i; break; }
                        if(source<0) Press(820,84);
                    }
                    if(source<0) { Debug.LogError("[SMOKE] no T1"); yield break; }
                    Gun gun=run.Shop[source].Gun;
                    Press(185+274*source,609);
                    int pair=-1;
                    for(int attempt=0;attempt<16 && pair<0;attempt++)
                    {
                        for(int i=0;i<4;i++)
                            if(run.Shop[i].Tier==1 && run.Shop[i].Gun==gun) { pair=i; break; }
                        if(pair<0) Press(820,84);
                    }
                    if(pair<0) { Debug.LogError("[SMOKE] pair not found"); yield break; }
                    yield return Snapshot("MergeOffer");
                    Press(185+274*pair,609);
                    if(run.SlotCount!=4 || run.Slots[3].Tier!=2) Debug.LogError("[SMOKE] merge failed");
                    yield return Snapshot("Merged");
                }
                Press(1045,84);
                if(run.PhaseState!=RunPhase.Playing) { Debug.LogError("[SMOKE] cannot continue"); yield break; }
            }
        }

        IEnumerator VerifyArenas()
        {
            foreach(int wave in new[]{7,9,13,5,10,15})
            {
                var g=new GameSimulation(game.Data,wave);
                g.Equip(0,Gun.Arc,4);
                g.Equip(1,Gun.Prism,4);
                g.Equip(2,Gun.Missile,4);
                g.Equip(3,Gun.Rail,4);
                StartGame(g);
                if(!g.BossWave)
                {
                    for(int f=0;f<(wave==7?145:330);f++)
                    {
                        Vec2 steer=wave==7?(g.Pads[0]-g.Player.Pos):default;
                        DrawStep(new PlayerInput { Move=steer });
                        if(f%60==0) yield return null;
                    }
                    yield return Snapshot("Arena"+wave);
                    if(wave!=7)
                    {
                        for(int f=0;f<36;f++) DrawStep(new PlayerInput { Move=new Vec2(0,1) });
                        yield return Snapshot("Fence"+wave);
                    }
                    continue;
                }
                int seen=0, phaseAge=0, oldPhase=1;
                for(int f=0;f<4500 && !g.Cleared && g.Player.Hp>0;f++)
                {
                    DrawStep(new PlayerInput { Move=Vec2.AtAngle(f*.012f), Pulse=true });
                    if(f%60==0) yield return null;
                    int phase=g.BossPhase;
                    if(phase!=oldPhase) { phaseAge=0; oldPhase=phase; }
                    phaseAge++;
                    if(g.Cleared || (seen & (1<<phase))!=0 || f<(wave==15?53:80) || (phase>1 && phaseAge<8)) continue;
                    if(wave==5 && g.Enemies[0].Warning<=0) continue;
                    if(wave==15 && phase>=2 && g.BeamCount==0) continue;
                    seen|=1<<phase;
                    yield return Snapshot("Boss"+wave+(phase==1?"":"P"+phase));
                }
                Debug.Log($"[SMOKE] Boss W{wave} / {g.PhaseState} / HP {g.Player.Hp} / phases {seen}");
                if(!g.Cleared || seen!=(wave==5?2:wave==10?6:14))
                    Debug.LogError("[SMOKE] boss phase check failed W"+wave);
                if(!g.Cleared) yield break;
                RefreshIntermission();
                if(wave<15) { while(finaleLeft>0) AdvanceFinale(GameSimulation.Tick); continue; }
                for(int f=0;f<72;f++)
                {
                    AdvanceFinale(GameSimulation.Tick);
                    if(f==23) yield return Snapshot("Shatter");
                }
                if(!victory.Visible) Debug.LogError("[SMOKE] missing victory");
                yield return Snapshot("Victory");
                Press(487,631);
                if(game.WaveNumber!=1 || victory.Visible || game.SlotCount!=1)
                    Debug.LogError("[SMOKE] replay failed");
            }
        }

        IEnumerator VerifyCampaign(bool demo=false)
        {
            campaign=true;
            // Exercise both routes with the campaign fixture and real uGUI intermission clicks.
            var run=new GameSimulation(game.Data,1,seed:10,demo:demo);
            string route=demo?"Demo":"Campaign";
            run.Equip(0,Gun.Arc,4);
            run.Equip(1,Gun.Prism,4);
            run.Equip(2,Gun.Missile,4);
            run.Equip(3,Gun.Rail,4);
            run.AddModule(16);
            run.AddModule(16);
            StartGame(run);
            for(int index=0;index<run.WaveCount;index++)
            {
                int wave=demo?run.Data.Meta.route[index]:index+1;
                for(int f=0;f<5000 && !run.Cleared && run.Player.Hp>0;f++)
                {
                    DrawStep(new PlayerInput { Move=Vec2.AtAngle(f*.012f), Pulse=true });
                    if(f%120==0) yield return null;
                }
                Debug.Log($"[SMOKE] {route} W{run.WaveNumber} HP={run.Player.Hp} kills={run.Kills} scrap={run.Player.Scrap} bosses={run.BossesKilled}");
                if(run.WaveNumber!=wave || !run.Cleared || run.BossesKilled!=wave/5)
                {
                    Debug.LogError("[SMOKE] campaign interrupted W"+wave);
                    yield break;
                }
                RefreshIntermission();
                if(run.LastWave) break;
                while(finaleLeft>0) AdvanceFinale(GameSimulation.Tick);
                yield return null;
                Press(278,536);
                if(run.PhaseState==RunPhase.Protocol) { yield return null; Press(1002,536); }
                yield return null;
                Press(1045,84);
            }
            for(int f=0;f<72;f++) AdvanceFinale(GameSimulation.Tick);
            if(!victory.Visible) Debug.LogError("[SMOKE] campaign victory missing");
            if(run.BossesKilled!=3 || run.PhaseState!=RunPhase.Complete ||
                (demo && (run.WaveReached!=8 || profile.progress[11]!=1)))
                Debug.LogError("[SMOKE] incomplete route "+route);
            yield return Snapshot(route+"Victory");
        }

        IEnumerator ClickReady(int x,int y)
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            Press(x,y);
        }
        IEnumerator VerifyProfile()
        {
            if(profile.shards!=255 || !profile.experiment || profile.progress[0]!=1 || profile.totalKills!=game.Kills || game.Kills<=0)
                Debug.LogError("[SMOKE] campaign rewards incorrect");
            yield return ClickReady(793,631);
            yield return Snapshot("M4Unlocked");
            yield return ClickReady(168,641);
            yield return null;
            yield return ClickReady(250,340);
            yield return Snapshot("M4Tech");
            yield return ClickReady(640,650);
            if(profile.shards!=255) Debug.LogError("[SMOKE] refund failed");
            yield return ClickReady(1030,340);
            yield return ClickReady(1030,340);
            if(profile.levels[2]!=2 || profile.shards!=165) Debug.LogError("[SMOKE] market purchase failed");
            yield return Snapshot("M4Market");
            yield return ClickReady(1129,57);
            yield return null;
            yield return ClickReady(418,641);
            yield return Snapshot("M4Weapons");
            yield return ClickReady(492,154);
            yield return Snapshot("M4Modules");
            yield return ClickReady(788,154);
            yield return ClickReady(1104,651);
            yield return Snapshot("M4Enemies");
            yield return ClickReady(1084,154);
            yield return Snapshot("M4Achievements");
            yield return ClickReady(1104,651);
            yield return Snapshot("M4Milestones");
            yield return ClickReady(1129,57);
            yield return null;
            yield return ClickReady(992,157);
            yield return ClickReady(1079,410);
            yield return ClickReady(1000,641);
            if(game.PilotIndex!=3 || game.Shop.Length!=6 || !game.Demo)
                { Debug.LogError("[SMOKE] experimental pilot not selected"); yield break; }
            KitForProfile();
            for(int f=0;f<4000 && !game.Cleared && game.Player.Hp>0;f++)
            {
                DrawStep(new PlayerInput { Move=Vec2.AtAngle(f*.012f), Pulse=true });
                if(f==194) yield return Snapshot("M4Experiment");
                if(f%120==0) yield return null;
            }
            if(!game.Cleared) { Debug.LogError("[SMOKE] no demo shop"); yield break; }
            RefreshIntermission();
            yield return null;
            yield return ClickReady(278,536);
            yield return Snapshot("M4Six");
            yield return ClickReady(1150,609);
            if(!game.Shop[5].Locked) Debug.LogError("[SMOKE] sixth lock failed");
            yield return ClickReady(820,84);
            if(!game.Shop[5].Locked || game.RefreshCost==0) Debug.LogError("[SMOKE] sixth lock retention failed");
            yield return ClickReady(1045,84);
            TogglePause();
            yield return Snapshot("M5Pause");
            yield return ClickReady(514,227);
            if(profile.sfxPercent!=0) Debug.LogError("[SMOKE] rail minimum failed");
            yield return ClickReady(796,227);
            if(profile.sfxPercent!=100) Debug.LogError("[SMOKE] rail maximum failed");
            yield return ClickReady(655,227);
            yield return ClickReady(843,307);
            yield return ClickReady(793,389);
            yield return ClickReady(487,389);
            yield return ClickReady(840,130);
            if(!profile.muted || profile.sfxPercent!=50 || profile.musicPercent!=30 ||
                !profile.autoPulse || juice.ShakeEnabled) Debug.LogError("[SMOKE] settings failed");
            Debug.Log($"[SMOKE] Settings SFX={profile.sfxPercent} BGM={profile.musicPercent} shake={profile.shake} auto={profile.autoPulse} mute={profile.muted}");
            yield return Snapshot("M5Settings");
            yield return ClickReady(793,569);
            yield return ClickReady(793,569);
            if(!title.Visible || profile.shards!=165) Debug.LogError("[SMOKE] abandon failed");
            yield return null;
            yield return ClickReady(786,410);
            yield return ClickReady(1000,641);
            game.Player.Energy=100;
            DrawStep(default);
            if(game.Pulses!=1) Debug.LogError("[SMOKE] auto pulse failed");
            yield return Snapshot("M5Overdrive");
            for(int f=0;f<540 && !game.Cleared && game.Player.Hp>0;f++)
            {
                DrawStep(new PlayerInput { Dash=f==80,Move=f==80?new Vec2(1,0):default });
                if(f==98) yield return Snapshot("M4Phantom");
                if(f%120==0) yield return null;
            }
            for(int f=0;f<80 && game.Player.Hp>0;f++) { game.Shoot(game.Player.Pos,default,1000); DrawStep(default); }
            if(game.Player.Hp>0) { Debug.LogError("[SMOKE] defeat unreachable"); yield break; }
            EndDefeat();
            yield return Snapshot("M4Defeat");
            yield return ClickReady(487,631);
            if(game.PilotIndex!=2 || !game.Demo || game.WaveNumber!=1) Debug.LogError("[SMOKE] replay failed");
            ReturnHome();
            File.WriteAllText("Logs/QA/M5Expected.json",JsonUtility.ToJson(profile));
            Debug.Log($"[SMOKE] Saved shards={profile.shards} market={profile.levels[2]} kills={profile.totalKills}");
        }
        void KitForProfile()
        {
            game.Equip(0,Gun.Arc,4);
            game.Equip(1,Gun.Prism,4);
            game.Equip(2,Gun.Missile,4);
            game.Equip(3,Gun.Rail,4);
            hud.Render(game,campaign);
        }
        IEnumerator VerifyReload()
        {
            if(File.ReadAllText("Logs/QA/M5Expected.json")!=JsonUtility.ToJson(profile))
                Debug.LogError("[SMOKE] profile changed during restart");
            Debug.Log($"[SMOKE] Loaded shards={profile.shards} market={profile.levels[2]} kills={profile.totalKills}");
            yield return Snapshot("M4Reload");
            yield return ClickReady(168,641);
            yield return Snapshot("M4TechReload");
            yield return ClickReady(1129,57);
            yield return ClickReady(418,641);
            yield return ClickReady(1084,154);
            yield return Snapshot("M4AchReload");
            yield return ClickReady(1129,57);
            yield return ClickReady(493,410);
            yield return ClickReady(1000,641);
            if(game.PilotIndex!=1 || game.Demo || game.Shop.Length!=5) Debug.LogError("[SMOKE] heavy pilot not selected");
            for(int i=0;i<112;i++) DrawStep(default);
            yield return Snapshot("M4Bastion");
            if(!profile.muted || !profile.autoPulse || profile.shake ||
                profile.sfxPercent!=50 || profile.musicPercent!=30) Debug.LogError("[SMOKE] settings reset");
            yield return ClickReady(1170,32);
            if(profile.muted) Debug.LogError("[SMOKE] HUD mute failed");
            yield return ClickReady(1236,32);
            Debug.Log($"[SMOKE] Restored SFX={profile.sfxPercent} BGM={profile.musicPercent} shake={profile.shake} auto={profile.autoPulse} HUD unmute={!profile.muted}");
            yield return Snapshot("M5Reload");
            yield return ClickReady(487,569);
            KitForProfile();
            for(int f=0;f<3000 && !game.Cleared;f++)
            {
                DrawStep(new PlayerInput { Pulse=true });
                if(f%120==0) yield return null;
            }
            RefreshIntermission();
            yield return null;
            yield return ClickReady(278,536);
            yield return Snapshot("M4Five");
        }

        bool failed;
        IEnumerator VerifyPlayer(UiFactory ui)
        {
            Application.logMessageReceived+=(message,stack,type)=>{
                if(type==LogType.Exception || type==LogType.Error || type==LogType.Assert) failed=true;
                if(type==LogType.Exception) Application.Quit(1);
            };
            Directory.CreateDirectory("Logs/QA");
            yield return null;
            var args=System.Environment.GetCommandLineArgs();
            if(System.Array.IndexOf(args,"-opItems")>=0)
            {
                yield return VerifyItems(ui);
                Debug.Log(failed?"[SMOKE] failed":"[SMOKE] complete");
                Application.Quit(failed?1:0);
                yield break;
            }
            if(System.Array.IndexOf(args,"-opWeapons")>=0)
            {
                yield return VerifyWeapons(ui);
                Debug.Log(failed?"[SMOKE] failed":"[SMOKE] complete");
                Application.Quit(failed?1:0);
                yield break;
            }
            bool full=System.Array.IndexOf(args,"-opAudioTest")>=0;
            if(full || System.Array.IndexOf(args,"-opAudioCheck")>=0)
            {
                yield return VerifyAudio(full);
                Debug.Log(failed?"[SMOKE] failed":"[SMOKE] complete");
                Application.Quit(failed?1:0);
                yield break;
            }
            if(System.Array.IndexOf(args,"-opDemo")>=0)
            {
                yield return ClickReady(992,157);
                yield return Snapshot("DemoTitle");
                yield return ClickReady(1000,641);
                if(!campaign || !game.Demo || game.WaveCount!=8)
                    Debug.LogError("[SMOKE] quick start failed");
                yield return VerifyCampaign(true);
                Debug.Log(failed?"[SMOKE] failed":"[SMOKE] complete");
                Application.Quit(failed?1:0);
                yield break;
            }
            if(System.Array.IndexOf(args,"-opReload")>=0)
            {
                yield return VerifyReload();
                Debug.Log(failed?"[SMOKE] failed":"[SMOKE] complete");
                Application.Quit(failed?1:0);
                yield break;
            }
            yield return Snapshot("M4Title");
            Press(1079,410);
            yield return Snapshot("M4Locked");
            Press(201,410);
            Press(654,641);
            yield return Snapshot("Loadout");
            ClosePanel();
            for(int i=0;i<10;i++)
            {
                QuickChange(i,false,i<8);
                for(int f=0;f<300;f++)
                {
                    DrawStep(default);
                    if(f%30==0) yield return null;
                    if(f==166) yield return Snapshot("Weapon"+i);
                }
                Debug.Log($"[SMOKE] {game.Slots[0].Gun} / {(Species)game.Practice}");
            }
            yield return VerifyRun();
            var firstWave=new GameSimulation(game.Data,1,seed:10);
            StartGame(firstWave);
            for(int f=0;f<3600 && !firstWave.Cleared && firstWave.Player.Hp>0;f++)
            {
                DrawStep(new PlayerInput { Move=Vec2.AtAngle(f*.022f), Pulse=true });
                if(f%60==0) yield return null;
            }
            Debug.Log($"[SMOKE] T1 / {firstWave.PhaseState}, HP {firstWave.Player.Hp}, scrap {firstWave.Player.Scrap}, kills {firstWave.Kills}");
            if(firstWave.Cleared)
            {
                RefreshIntermission();
                yield return Snapshot("FirstDraft");
                Press(278,536);
                if(firstWave.PhaseState!=RunPhase.Shop) Debug.LogError("[SMOKE] T1 draft failed");
                yield return Snapshot("FirstShop");
            }
            yield return VerifyArenas();
            yield return VerifyCampaign();
            yield return VerifyProfile();
            Debug.Log(failed ? "[SMOKE] failed":"[SMOKE] complete");
            Application.Quit(failed?1:0);
        }
    }
}
