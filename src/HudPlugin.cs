using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;
using ValheimModCore;

namespace ValheimHUD
{
    [BepInPlugin(Guid, "ValheimHUD", Version)]
    [BepInDependency(ModCore.Guid,"0.2.4")]
    public sealed class HudPlugin : BaseUnityPlugin
    {
        public const string Guid = "asboldyrev.valheim.hud";
        public const string Version = "0.4.0";
        private ModRegistration registration;
        private PlayerHudModule playerHud;
        private StatusEffectModule effects;
        private EnemyHudModule enemies;
        private KeyHintModule keyHints;
        private ConfigEntry<bool> show;
        private ConfigEntry<int> size,gap,x,y;
        private ConfigEntry<ShieldDisplay> shield;
        private ConfigEntry<SummonPlacement> placement;
        private readonly SummonTracker tracker = new SummonTracker();
        private readonly HudAnchor anchor = new HudAnchor();
        private readonly SummonView view = new SummonView();
        private IReadOnlyList<SummonState> states = Array.Empty<SummonState>();
        private Player lastPlayer;
        private float nextScan;
        private bool warned;
        internal bool CustomBuffsActive => effects?.Active == true;
        private static string L(string en,string ru,string de) => ModCore.Translate(en,ru,de);
        private void Awake()
        {
            if (Application.isBatchMode || !ModCore.Ready) { enabled = false; return; }
            show = Config.Bind("Summons","Enabled",true);
            size = Range("Icon size",SummonPolicy.DefaultSize,SummonPolicy.MinSize,SummonPolicy.MaxSize);
            gap = Range("Spacing",SummonPolicy.DefaultGap,1,12);
            x = Range("Horizontal offset",SummonPolicy.DefaultX,-180,180);
            y = Range("Vertical offset",SummonPolicy.DefaultY,-180,80);
            shield = Config.Bind("Summons","Shield indicator",ShieldDisplay.Bar);
            placement = Config.Bind("Summons","Placement",SummonPlacement.Auto);
            registration = ModCore.RegisterMod(Guid,"ValheimHUD");
            var section = registration.AddSection(()=>L("Summons","Призванные существа","Beschworene Kreaturen"));
            section.AddToggle(show,()=>L("Show summons","Показывать призванных существ","Beschworene Kreaturen anzeigen"));
            section.AddSlider(size,()=>L("Icon size","Размер иконок","Symbolgröße"),SummonPolicy.MinSize,SummonPolicy.MaxSize);
            section.AddSlider(gap,()=>L("Spacing","Расстояние между иконками","Symbolabstand"),1,12);
            section.AddSlider(x,()=>L("Horizontal offset","Смещение по горизонтали","Horizontaler Versatz"),-180,180);
            section.AddSlider(y,()=>L("Vertical offset","Смещение по вертикали","Vertikaler Versatz"),-180,80);
            section.AddChoice(shield,()=>L("Magic shield","Магический щит","Magischer Schild"),
                new[]{ShieldDisplay.Bar,ShieldDisplay.Frame,ShieldDisplay.Off},v=>
                v==ShieldDisplay.Bar?L("Bar","Полоска","Balken"):
                v==ShieldDisplay.Frame?L("Frame","Рамка","Rahmen"):L("Off","Не показывать","Aus"));
            section.AddChoice(placement,()=>L("Position","Положение","Position"),
                new[]{SummonPlacement.Auto,SummonPlacement.Top},v=>
                v==SummonPlacement.Auto?L("Automatic (avoid effects)","Автоматически (учитывать эффекты)","Automatisch (Effekte berücksichtigen)"):
                    L("Top (buff area)","Сверху (место эффектов)","Oben (Effektbereich)"));
            playerHud = new PlayerHudModule(Config, registration, m=>Logger.LogInfo(m), m=>Logger.LogWarning(m));
            effects = new StatusEffectModule(Config, registration, m=>Logger.LogInfo(m), m=>Logger.LogWarning(m));
            enemies = new EnemyHudModule(Config, registration, ()=>effects?.Bounds, m=>Logger.LogInfo(m), m=>Logger.LogWarning(m));
            keyHints = new KeyHintModule(Config, registration, CollectHintBounds, m=>Logger.LogInfo(m), m=>Logger.LogWarning(m));
            Logger.LogInfo("ValheimHUD "+Version+": client-only player, effects, enemy, summon HUD and control hints.");
        }
        private ConfigEntry<int> Range(string label,int def,int min,int max) => Config.Bind("Summons",label,def,
            new ConfigDescription(label,new AcceptableValueRange<int>(min,max)));

        private void LateUpdate()
        {
            try
            {
                var player = Player.m_localPlayer;
                playerHud?.Tick(player);
                effects?.Tick(player);
                enemies?.Tick(player);
                keyHints?.Tick(player);
                if (player != lastPlayer)
                {
                    Reset();
                    lastPlayer = player;
                }
                if (show == null || !show.Value || player == null || player.IsDead() || !ModCore.Ready)
                { Reset(); return; }
                float now = Time.unscaledTime;
                if (now >= nextScan)
                {
                    states = tracker.Scan(player,now);
                    nextScan = now+.2f;
                }
                bool useVanilla = placement.Value == SummonPlacement.Auto && !CustomBuffsActive;
                if (!anchor.TryGet(useVanilla,out var map,out var buffBottom))
                { view.Hide(); return; }
                view.Render(states,map,buffBottom,useVanilla,size.Value,gap.Value,x.Value,y.Value,shield.Value,CustomBuffsActive?effects.Bounds:null);
                warned = false;
            }
            catch (Exception e)
            {
                view.Hide();
                if (!warned) { warned = true; Logger.LogWarning("Summon HUD unavailable: "+e); }
            }
        }
        private void CollectHintBounds(List<Rect> bounds)
        {
            playerHud?.CollectHintBounds(bounds);
            if(effects?.Bounds is Rect effectBounds)bounds.Add(effectBounds);
            view.CollectHintBounds(bounds);
            enemies?.CollectHintBounds(bounds);
        }
        private void Reset()
        {
            tracker.Clear(); states = Array.Empty<SummonState>(); nextScan = 0; view.Reset();
        }
        private void OnDisable() { keyHints?.Suspend(); enemies?.Suspend(); effects?.Reset(); playerHud?.Reset(); Reset(); }
        private void OnDestroy() { keyHints?.Dispose(); enemies?.Dispose(); effects?.Dispose(); playerHud?.Dispose(); registration?.Dispose(); view.Dispose(); tracker.Clear(); }
    }
}
