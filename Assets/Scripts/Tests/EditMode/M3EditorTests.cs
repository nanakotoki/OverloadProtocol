using System.Collections;
using NUnit.Framework;
using Overload.Core;
using Overload.Presentation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace Overload.Tests
{
    public class M3EditorTests
    {
        [UnityTest] public IEnumerator BossShortcutsInMainScene()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
            yield return new EnterPlayMode();
            var app=Object.FindObjectOfType<GameBootstrap>();
            Assert.NotNull(app);
            var start=app.EditorGame;
            start.Equip(0,Gun.Arc,4);
            start.Equip(1,Gun.Prism,4);
            start.Equip(2,Gun.Missile,4);
            start.Equip(3,Gun.Rail,4);
            int wave=5;
            foreach(var key in new[]{KeyCode.F5,KeyCode.F6,KeyCode.F7})
            {
                app.EditorShortcut(key);
                var g=app.EditorGame;
                Assert.AreEqual(wave,g.WaveNumber);
                int seen=0;
                for(int f=0;f<4500 && !g.Cleared && g.Player.Hp>0;f++)
                {
                    app.EditorTick(new PlayerInput { Move=Vec2.AtAngle(f*.012f), Pulse=true });
                    seen|=1<<g.BossPhase;
                }
                Debug.Log($"[M3] {key} W{wave} {g.PhaseState} HP={g.Player.Hp} phases={seen} time={g.Time}");
                Assert.AreEqual(wave==15?RunPhase.Complete:RunPhase.Draft,g.PhaseState);
                Assert.AreEqual(wave==15?14:wave==10?6:2,seen);
                Assert.AreEqual(wave==5?60:wave==10?90:0,g.BossReward);
                wave+=5;
            }
            for(int f=0;f<71;f++) app.EditorTick(default);
            Assert.False(app.EditorVictory);
            app.EditorTick(default);
            Assert.True(app.EditorVictory);
            yield return new ExitPlayMode();
        }
    }
}
