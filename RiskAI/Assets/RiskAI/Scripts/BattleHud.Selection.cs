using RiskAI.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiskAI
{
    public sealed partial class BattleHud
    {
        sealed class RankingRow
        {
            public VisualElement Root,Chip;
            public Label Name,Cities,Units,Income,Countries;
        }

        static Label AddMetric(VisualElement parent,RtsGlyph glyph,string value,string tooltip, System.Action action=null, string name=null)
        {
            var row=action==null?new VisualElement():ResourceButton(action,name);row.tooltip=GameText.Localize(tooltip);RtsUiStyle.Row(row);
            row.style.flexGrow=0;row.style.minWidth=0;row.style.marginRight=22;
            var icon=new RtsIcon(glyph);icon.style.width=20;icon.style.height=20;
            row.Add(icon);
            var label=RtsUiStyle.Label(value,null,UiViewport.IsCompact?12:14);label.style.marginLeft=UiViewport.IsCompact?3:6;label.style.minWidth=0;label.pickingMode=PickingMode.Ignore;
            label.style.whiteSpace=WhiteSpace.NoWrap;label.style.overflow=Overflow.Hidden;label.style.textOverflow=TextOverflow.Ellipsis;
            if(UiViewport.IsCompact){row.style.flexGrow=0;row.style.flexShrink=1;row.style.marginRight=3;icon.style.width=icon.style.height=18;}
            row.Add(label);parent.Add(row);return label;
        }

        void AddPopulationDisplay(VisualElement parent)
        {
            populationLabel=AddMetric(parent,RtsGlyph.Sword,PopulationText,"Unidades totales. Límite de reclutamiento: incluye encargos; los defensores y barcos no consumen plazas.",ShowPopulation,"HUD units button");
            populationLabel.name="HUD unit population";
        }

        /// <summary>A unit command. With <paramref name="strip"/> it is an icon-only square for the collapsed
        /// one-row footer: centred, sized to the cell, the name in the tooltip.</summary>
        static Button ActionButton(string title,RtsGlyph glyph,System.Action action,string hotkey=null,float strip=0)
        {
            var button=RtsUiStyle.Button("",action,"HUD action "+title);
            button.tooltip=GameText.Localize(title);
            if(strip>0)
            {
                SquareCell(button,strip);button.style.alignItems=Align.Center;button.style.justifyContent=Justify.Center;
                button.Add(new RtsIcon(glyph,Mathf.Round(strip*.6f)));
                return button;
            }
            button.style.flexBasis=0;button.style.flexGrow=1;button.style.minWidth=0;
            button.style.marginLeft=0;button.style.marginTop=0;button.style.marginRight=2;button.style.marginBottom=5;
            button.style.paddingLeft=1;button.style.paddingRight=1;button.style.paddingTop=3;button.style.paddingBottom=3;
            button.style.height=48;button.style.minHeight=48;button.style.flexShrink=0;button.style.alignItems=Align.Center;
            bool cell=!UiViewport.IsCompact;
            // Desktop: the same square command-cell language as the production grid.
            if(cell){SquareCell(button,CommandCellSize);button.style.alignItems=Align.Center;}
            // Icon and caption sit together as one group, centred vertically in the button.
            button.style.flexDirection=FlexDirection.Column;button.style.justifyContent=Justify.Center;
            var icon=new RtsIcon(glyph,cell?28:26);icon.style.marginTop=0;icon.style.marginBottom=0;button.Add(icon);
            var label=RtsUiStyle.Label(title,null,9);label.pickingMode=PickingMode.Ignore;
            label.style.marginTop=1;label.style.marginBottom=0;label.style.paddingTop=0;label.style.paddingBottom=0;
            label.style.unityTextAlign=TextAnchor.MiddleCenter;
            label.style.maxWidth=Length.Percent(100);label.style.overflow=Overflow.Hidden;label.style.textOverflow=TextOverflow.Ellipsis;
            button.Add(label);
            if(cell&&ShowGridHotkeys&&!string.IsNullOrEmpty(hotkey))button.Add(Badge(hotkey,RtsUiStyle.Gold,true,true,10));
            return button;
        }

        // A polynomial hash can collide for different, valid army selections.
        // Compare ordered identities exactly, without allocating during refresh.
        bool RosterChanged()
        {
            if (retainedSoldierCount != controller.Selection.Count ||
                retainedRosterIds.Count != controller.Selection.Count) return true;
            int index = 0;
            foreach (var unit in controller.Selection)
                if (retainedRosterIds[index++] != RosterIdentity(unit)) return true;
            return false;
        }

        void RememberRoster()
        {
            retainedSoldierCount = controller.Selection.Count;
            retainedRosterIds.Clear();
            foreach (var unit in controller.Selection) retainedRosterIds.Add(RosterIdentity(unit));
        }

        static int RosterIdentity(CombatTarget actor) => actor ? actor.EntityId : 0;

        // The same roster lives in the desktop selection column and compact panel.
        // Its parent ScrollView handles overflow; no selected units are omitted.
        void BuildSelectionRoster(VisualElement root)
        {
            var roster = new VisualElement { name = "HUD selection roster" };
            roster.style.flexDirection = FlexDirection.Row;
            roster.style.flexWrap = Wrap.Wrap;
            roster.style.flexShrink = 0;
            foreach (var unit in controller.Selection) AddSelectionCard(roster, unit);
            root.Add(roster);
        }

        void AddSelectionCard(VisualElement roster, CombatTarget actor)
        {
            if (!actor) return;
            int entityId = actor.EntityId;
            var soldier = actor as Soldier;
            var ship = actor as Ship;
            string name = actor.Type.Name;
            bool SameLiveActor() => actor && actor.EntityId == entityId && actor.IsAlive &&
                actor.isActiveAndEnabled && actor.Team == 0;

            var button = RtsUiStyle.Button("", () =>
            {
                // A pooled view may represent a new actor before this UI rebuilds.
                if (!SameLiveActor()) return;
                // Membership is checked only when acting. Refreshing every card's
                // health must stay linear in roster size, without nested scans.
                if (!controller.Selection.Contains(actor)) return;
                if (soldier) controller.SelectOnly(soldier);
                else controller.SelectShip(ship);
            });
            button.name = "HUD selected actor " + entityId;
            button.AddToClassList("riskai-selection-card");
            button.style.width = button.style.minWidth = UiViewport.IsCompact?44:52;
            button.style.height = button.style.minHeight = UiViewport.IsCompact?50:60;
            button.style.flexShrink = 0;
            button.style.paddingLeft = button.style.paddingRight = 4;
            button.style.paddingTop = button.style.paddingBottom = 4;
            button.style.marginRight = button.style.marginBottom = 4;
            button.Add(PortraitFrame(UnitVariantViews.PortraitResource(UnitCatalog.KindAt(actor.Type.Index)),UiViewport.IsCompact?32:40));
            var track = new VisualElement { pickingMode = PickingMode.Ignore };
            track.style.width = Length.Percent(100);
            track.style.height = 5; track.style.flexShrink = 0;
            track.style.backgroundColor = new Color(.09f, .06f, .04f);
            var health = new VisualElement { name = "HUD selection health", pickingMode = PickingMode.Ignore };
            health.style.height = Length.Percent(100);
            health.style.backgroundColor = new Color(.48f, .85f, .3f);
            track.Add(health); button.Add(track); roster.Add(button);

            System.Action refresh = () =>
            {
                bool valid = SameLiveActor();
                button.SetEnabled(valid);
                health.style.width = Length.Percent(valid && actor.MaxHealth > 0 ? Mathf.Clamp01(actor.Health / actor.MaxHealth) * 100 : 0);
                button.tooltip = valid ? GameText.Format("{0} · {1} / {2} vida", name, Mathf.CeilToInt(actor.Health), actor.MaxHealth) : GameText.Localize("Unidad retirada");
            };
            liveContext.Add(refresh); refresh();
        }

        void BuildCargoRoster(VisualElement root,Ship transport)
        {
            var label=RtsUiStyle.Label(GameText.Format("A BORDO · {0} / {1} · pulsa para desembarcar",transport.CargoCount,transport.CargoCapacity),null,11);
            label.style.color=RtsUiStyle.Bronze;label.style.whiteSpace=WhiteSpace.Normal;root.Add(label);
            var cargo=new VisualElement { name="HUD transport cargo" };cargo.style.flexDirection=FlexDirection.Row;cargo.style.flexWrap=Wrap.Wrap;
            foreach(var passenger in transport.Cargo)
            {
                var soldier=passenger;
                if(!soldier)continue;
                var button=RtsUiStyle.Button("",()=>controller.UnloadCargo(transport,soldier),"Unload cargo "+soldier.EntityId);
                button.tooltip=GameText.Format("{0} · desembarcar esta unidad",UnitCatalog.Get(soldier.Kind).Name);
                button.style.width=button.style.minWidth=UiViewport.IsCompact?44:52;
                button.style.height=button.style.minHeight=UiViewport.IsCompact?48:56;
                button.style.paddingLeft=button.style.paddingRight=4;button.style.paddingTop=button.style.paddingBottom=4;
                button.style.marginRight=button.style.marginBottom=4;
                button.Add(PortraitFrame(UnitVariantViews.PortraitResource(soldier.Kind),UiViewport.IsCompact?32:40));cargo.Add(button);
            }
            root.Add(cargo);
        }
    }
}
