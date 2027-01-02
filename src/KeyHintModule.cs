using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using ValheimModCore;

namespace ValheimHUD
{
    internal sealed class KeyHintModule : IDisposable
    {
        private static KeyHintModule current;
        private static readonly FieldInfo[] Fields=typeof(KeyHints).GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
        private readonly ConfigEntry<bool> show,custom;
        private readonly ConfigEntry<int> scale;
        private readonly Action<List<Rect>> collect;
        private readonly Action<string> warn;
        private readonly Dictionary<RectTransform,HintRow> rows=new Dictionary<RectTransform,HintRow>();
        private readonly List<RectTransform> discovered=new List<RectTransform>(),removed=new List<RectTransform>();
        private readonly List<Rect> bounds=new List<Rect>();
        private readonly List<HintRect> obstacles=new List<HintRect>();
        private readonly List<RectTransform> inventoryPanels=new List<RectTransform>();
        private static readonly string[] InventoryNames={"ValheimInventory.Window","ValheimInventory.ContainerWindow",
            "ValheimInventory.CraftingWindow","ValheimInventory.CharacterWindow"};
        private Harmony harmony;
        private KeyHints native;
        private InventoryGui lastInventory;
        private float nextInventoryScan;
        private int frame=-1;
        private bool running,installed;
        private string lastWarning;
        private static string L(string en,string ru,string de)=>ModCore.Translate(en,ru,de);
        internal KeyHintModule(ConfigFile config,ModRegistration registration,Action<List<Rect>> collect,
            Action<string> info,Action<string> warn)
        {
            this.collect=collect;this.warn=warn;
            show=config.Bind("Key hints","Show key hints",true);
            custom=config.Bind("Key hints","Custom hint style",true);
            scale=config.Bind("Key hints","Hint scale",HintDockPolicy.DefaultPercent,
                new ConfigDescription("Scale of themed hints as a percentage of the original size.",
                    new AcceptableValueRange<int>(HintDockPolicy.MinPercent,HintDockPolicy.MaxPercent)));
            var section=registration.AddSection(()=>L("Control hints","Подсказки управления","Steuerungshinweise"));
            section.AddToggle(show,()=>L("Show control hints","Показывать подсказки управления","Steuerungshinweise anzeigen"));
            section.AddToggle(custom,()=>L("Custom hint style","Новый стиль подсказок","Eigenes Hinweisdesign"));
            section.AddSlider(scale,()=>L("Hint scale (%)","Масштаб подсказок (%)","Hinweisgröße (%)"),HintDockPolicy.MinPercent,HintDockPolicy.MaxPercent);
            try
            {
                var update=AccessTools.Method(typeof(KeyHints),"UpdateHints");
                if(update==null){warn("Native KeyHints.UpdateHints unavailable; leaving vanilla hints.");return;}
                harmony=new Harmony(HudPlugin.Guid+".keyhints");
                current=this;
                harmony.Patch(update,postfix:new HarmonyMethod(AccessTools.Method(typeof(KeyHintModule),nameof(Observe))));
                // Run after Unity's regular layout pass. The original hint
                // objects (including dynamic key labels) remain alive.
                Canvas.willRenderCanvases+=Render;
                installed=true;
                info("Control hints presentation hook installed.");
            }
            catch(Exception e)
            {
                current=null;warn("Key hints unavailable: "+e.Message);
            }
        }
        private static void Observe(KeyHints __instance)
        {
            if(current!=null)current.native=__instance;
        }
        internal void Tick(Player player)
        {
            running=installed&&ModCore.Ready&&player!=null;
            if(!running)RestoreRows();
        }
        private void Add(object value)
        {
            if(value is IList array){foreach(var item in array)Add(item);return;}
            var rect=value is GameObject go?go.transform as RectTransform:value is Component c?c.transform as RectTransform:null;
            if(rect==null||rect==native.transform||discovered.Contains(rect))return;
            discovered.Add(rect);
        }
        private void Resolve()
        {
            discovered.Clear();
            // The native row sets share the *Hints field suffix: combat,
            // build, fishing, barber, radial, inventory, container, and any
            // additional row fields added in future versions. Ignore bools,
            // non-UI values, and individual button objects.
            foreach(var field in Fields)
                if(field.Name.EndsWith("Hints",StringComparison.OrdinalIgnoreCase))Add(field.GetValue(native));
            // Avoid double styling a nested group. The outermost known
            // hint group is its presentation owner.
            for(int i=discovered.Count-1;i>=0;i--)
                for(int j=0;j<discovered.Count;j++)
                    if(i!=j&&discovered[i].IsChildOf(discovered[j]))
                    {discovered.RemoveAt(i);break;}
            removed.Clear();
            foreach(var p in rows)
                if(p.Key==null||!discovered.Contains(p.Key))removed.Add(p.Key);
            foreach(var key in removed){rows[key].Dispose();rows.Remove(key);}
            foreach(var root in discovered)
                if(!rows.ContainsKey(root))rows.Add(root,new HintRow(root));
        }
        private void InventoryBounds()
        {
            var gui=InventoryGui.instance;
            if(gui==null||!InventoryGui.IsVisible())return;
            if(gui!=lastInventory||Time.unscaledTime>=nextInventoryScan)
            {
                lastInventory=gui;nextInventoryScan=Time.unscaledTime+1f;inventoryPanels.Clear();
                foreach(var rect in gui.GetComponentsInChildren<RectTransform>(true))
                    if(Array.IndexOf(InventoryNames,rect.name)>=0)inventoryPanels.Add(rect);
                // Native inventory/crafting roots in case the Core-themed
                // replacement is disabled. Skip broad screen-size containers.
                foreach(var name in new[]{"m_player","m_container","m_crafting","m_info"})
                {
                    var value=AccessTools.Field(typeof(InventoryGui),name)?.GetValue(gui);
                    var rect=value is GameObject go?go.transform as RectTransform:value is Component c?c.transform as RectTransform:null;
                    if(rect!=null&&!inventoryPanels.Contains(rect))inventoryPanels.Add(rect);
                }
            }
            foreach(var r in inventoryPanels)
                if(HintScreenBounds.Try(r,out var b)&&b.width<Screen.width*.96f&&b.height<Screen.height*.90f)
                    bounds.Add(b);
        }
        private void Render()
        {
            if(!running||Time.frameCount==frame)return;
            frame=Time.frameCount;
            try
            {
                if(native==null||!native.isActiveAndEnabled){RestoreRows();return;}
                Resolve();
                if(rows.Count==0)
                {
                    Report("Native KeyHints row fields unavailable; leaving vanilla hints.");return;
                }
                if(!show.Value){foreach(var row in rows.Values)row.Hide();return;}
                if(!custom.Value){foreach(var row in rows.Values)row.Vanilla();return;}
                bounds.Clear();obstacles.Clear();collect?.Invoke(bounds);InventoryBounds();
                foreach(var b in bounds)
                    if(b.width>0&&b.height>0&&b.xMax>0&&b.xMin<Screen.width&&b.yMax>0&&b.yMin<Screen.height)
                        obstacles.Add(HintScreenBounds.DockRect(b));
                foreach(var root in discovered)
                    if(rows[root].Render(obstacles,scale.Value,out var used))obstacles.Add(used);
                lastWarning=null;
            }
            catch(Exception e)
            {
                Report("Control hints using vanilla fallback: "+e.Message);RestoreRows();
            }
        }
        private void Report(string message)
        {
            if(message!=lastWarning){lastWarning=message;warn(message);}
        }
        private void RestoreRows()
        {
            foreach(var row in rows.Values)row.Dispose();
            rows.Clear();discovered.Clear();removed.Clear();
        }
        internal void Suspend()
        {
            running=false;RestoreRows();inventoryPanels.Clear();lastInventory=null;nextInventoryScan=0;frame=-1;
        }
        public void Dispose()
        {
            Suspend();Canvas.willRenderCanvases-=Render;
            if(current==this)current=null;
            harmony?.UnpatchSelf();harmony=null;installed=false;native=null;
        }
    }
}
