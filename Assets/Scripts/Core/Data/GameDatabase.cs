using System;

namespace Overload.Core
{
    public sealed class GameDatabase
    {
        public readonly ItemDef[] Items;
        public readonly ModuleDef[] Modules;
        public readonly Protocol[] Protocols;
        public readonly Constants Rules;
        public readonly Character[] Pilots;
        public Character Pilot=>Pilots[0];
        public readonly MetaConfig Meta;
        public readonly Weapon Rifle;
        public readonly Enemy Target;
        public readonly Training Range;

        public readonly Weapon[] Weapons;
        public readonly Enemy[] Enemies;
        public readonly Wave[] Waves;
        public readonly Synergy[] Sets;
        public readonly float HpGrowth;

        // Enum indices also address wave weights. Reject reordered tables at load.
        public GameDatabase(Constants rules, Character[] pilots, MetaConfig meta, Weapon[] guns, EnemyTable table,
            Training range, Synergy[] sets, Wave[] waves, ModuleDef[] modules, Protocol[] protocols, ItemDef[] items)
        {
            string[] itemIds="item_coolant item_scrap_claw item_alloy_plate item_thruster item_lens item_glass_core item_mine_belt item_shield_cap item_combo_amp item_deflect_field item_med_injector item_pulse_magnet item_over_battery item_midas_chip item_phantom_cloak item_execution_lens".Split(' ');
            Require(items?.Length==itemIds.Length,"items");
            for(int i=0;i<items.Length;i++)
            {
                var item=items[i];
                Require(item!=null && item.id==itemIds[i] && item.rarity==i/4+1 && item.cap>0 && item.price>0 &&
                    !string.IsNullOrWhiteSpace(item.name) && !string.IsNullOrWhiteSpace(item.description) && !string.IsNullOrWhiteSpace(item.details) &&
                    item.ValidEffects((Gear)i),itemIds[i]);
            }
            Items=items;
            Modules=modules;
            Protocols=protocols;
            var keys="mod_chain_plus mod_shock_nova mod_dash_bolt mod_storm_crit mod_cluster_bomb mod_heavy_knock mod_shrapnel_kill mod_salvo_reload mod_afterimage_slash mod_quick_charge mod_vamp_pulse mod_overclock_ext mod_prism_split mod_turret_overload mod_pierce_mark mod_long_barrel mod_nano_armor mod_scrap_magnet mod_emergency_pulse mod_execute_chip".Split(' ');
            Require(modules?.Length==20 && protocols?.Length==6,"M2 tables");
            for(int i=0;i<20;i++)
            {
                var m=modules[i];
                Require(m.id==keys[i] && m.cap>0 && m.style==i/4 && m.a>0 &&
                    !string.IsNullOrWhiteSpace(m.description),keys[i]);
            }
            int[] lengths={3,3,5,4,3,4};
            for(int i=0;i<6;i++)
                Require(protocols[i].choices?.Length==3 && protocols[i].values?.Length==lengths[i],"protocol "+i);
            Require(rules.refreshBase>0 && rules.refreshStep>0 && rules.sellFraction>0 &&
                rules.sellFraction<1 && rules.tierWeights?.Length==3,"shop");
            Rules = rules;
            Pilots=pilots;
            Meta=meta;
            string[] pilotIds={"core_volt","core_bastion","core_phantom","core_overclock"};
            Require(pilots?.Length==4 && meta?.prices?.Length==3 && meta.tech?.Length==6 &&
                meta.achievements?.Length==12 && meta.route?.Length==8 && meta.demoHp>0 &&
                meta.route[0]==1 && meta.route[7]==15 && meta.slotBonusAt>0,"M4 meta");
            for(int i=1;i<meta.route.Length;i++) Require(meta.route[i]>meta.route[i-1],"demo route");
            foreach(var t in meta.tech) Require(t.values?.Length==3 && t.labels?.Length==3,"tech");
            foreach(var a in meta.achievements) Require(a.target>0 && a.name!=null,"achievement");
            for(int i=0;i<4;i++)
            {
                var p=pilots[i];
                Require(p.id==pilotIds[i] && p.hp>0 && p.dashes>0 && p.speed>0 &&
                    (p.randomModule || Array.Exists(guns,g=>g.id==p.weapon)),pilotIds[i]);
            }
            var pilot=Pilot;
            Weapons = guns;
            Enemies = table.items;
            HpGrowth = table.hpGrowth;
            Sets = sets;
            Waves = waves;
            string[] ids = "arc_rifle tesla_coil ion_railgun flak_cannon micro_missile gravity_mortar plasma_blade orbit_saw prism_laser auto_turret".Split(' ');
            string[] types = "swarmer sniper splitter charger shielder bomber turret_drone phaser boss_drill boss_twins boss_overseer".Split(' ');
            Require(guns?.Length == 10 && Enemies?.Length == types.Length && sets?.Length == 4 && waves?.Length == 15, "M3 tables");
            for (int i=0;i<ids.Length;i++)
            {
                var w=guns[i];
                Require(w.id==ids[i] && w.tags>0 && w.tags<16 && w.price?.Length==3 && w.damage?.Length==4 &&
                    w.cooldown?.Length==4 && w.range>0,ids[i]);
                for(int tier=0;tier<4;tier++) Require(w.damage[tier]>0 && w.cooldown[tier]>0,w.id);
                if(i==0||i==3||i==4||i==7||i==9) Require(w.count?.Length==4,w.id+".count");
                if(i==0||i==4||i==5) Require(w.radius?.Length==4,w.id+".radius");
            }
            Require(guns[3].wall?.Length==4 && table.hpGrowth>0,"wall/growth");
            for(int i=0;i<types.Length;i++)
                Require(Enemies[i].id==types[i] && Enemies[i].hp>0 && Enemies[i].radius>0 &&
                    Enemies[i].speed>0 && Enemies[i].damage>0,types[i]);
            for(int i=0;i<4;i++) Require(sets[i].name=="电弧 爆破 过载 光束".Split(' ')[i],"sets");
            for(int i=0;i<waves.Length;i++)
            {
                var w=waves[i];
                Require(w.wave==i+1 && w.Regular==((i+1)%5!=0),"wave index");
                if(!w.Regular)
                {
                    var boss=Enemies[8+i/5];
                    Require(boss.id==w.boss && boss.warning>0 && boss.interval>0 && boss.shots>0 &&
                        boss.bulletSpeed>0 && boss.finale>0,"boss wave "+w.wave);
                    continue;
                }
                Require(w.duration>0 && w.interval>0 && w.min>0 && w.max>=w.min &&
                    w.weights?.Length==8 && Array.Exists(w.weights,x=>x>0) &&
                    Array.TrueForAll(w.weights,x=>x>=0),"wave "+w.wave);
            }
            Require(rules.fenceWarning>0 && rules.fencePeriod>rules.fenceWarning+rules.fenceDuration &&
                rules.chargeSeconds>0 && rules.chargeRadius>0 && rules.beamRadius>0,"terrain");
            var last=Enemies[(int)Species.Overseer];
            Require(last.phase2>last.phase3 && last.phase3>0 && last.finale>0 && last.trackingInterval>0,"boss phases");
            var rifle=Rifle=guns[0];
            var target=Target=Enemies[(int)Species.Drone];
            Range = range;
            Require(rules != null && rules.width == 1280 && rules.height == 720 && rules.cell == 120 &&
                rules.hud == 64 && rules.left < rules.right && rules.bottom < rules.top &&
                rules.top <= rules.height - rules.hud && rules.playerRadius > 0, "arena");
            Require(rules.dashTime > 0 && rules.afterimages == 4 && rules.dashDistance > 0 &&
                rules.dashInvulnerability >= rules.dashTime && rules.dashCooldown >= rules.dashTime &&
                rules.phaseStop > 0 && rules.grazeRadius > 0 && rules.maxEnergy > 0 &&
                rules.overclock > 0 && rules.weaponCooldownFactor > 0 && rules.pulseRadius > 0, "movement");
            Require(pilot?.id == "core_volt" && pilot.hp > 0 && pilot.speed > 0 &&
                rifle?.id == pilot.weapon && rifle.id == "arc_rifle", "core_volt.weapon");
            Require(range?.positions?.Length == 3 && range.volleyDegrees?.Length == range.positions.Length &&
                range.targetRadius > 0 && range.bulletRadius > 0 &&
                range.pushDuration > 0 && range.respawn > 0 && range.wave == 1, "training");
            Require(target != null && target.id == range.target && target.hp > 0 && target.shots > 0 &&
                target.interval > 0 && target.bulletSpeed > 0 && target.damage > 0, "training.target");
            foreach (var pos in range.positions)
                Require((rules.Clamp(pos, range.targetRadius) - pos).Sqr == 0, "target outside arena");
        }

        static void Require(bool ok, string section)
        {
            if (!ok) throw new InvalidOperationException("Invalid Resources/Data section: " + section);
        }
    }
}
