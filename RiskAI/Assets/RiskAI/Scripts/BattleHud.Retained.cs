using System.Collections.Generic;
using RiskAI.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiskAI
{
    /// <summary>Retained interactive battle chrome. World-space presentation remains in BattleHud.OnGUI.</summary>
    public sealed partial class BattleHud
    {
        RtsUiRuntime retainedUi;
        VisualElement retainedRoot, header, footer, context, wideContext, modal;
        Label goldLabel, citiesLabel, populationLabel, roundLabel;
        RtsIncomeRing incomeRing;
        VisualElement incomeButton;
        VisualElement startCountdown, pauseNotice;
        Label startCountdownNumber;
        VisualElement startCountdownProgress;
        readonly Label[] startCountdownMilestones = new Label[BattleSession.BriefingLines];
        Button pauseButton;
        int retainedTab;
        bool showMinimap = true;
        int retainedContextKey;
        bool lastCompact, lastPortrait, lastFooterVisible;
        int lastModalKind;
        // Holding Tab shows the non-modal ranking board (BattleHud.Overlay), not a modal sheet.
        int ModalKind => session.Winner >= 0 ? 3 : controller.HelpVisible ? 1 : 0;
        Vector2 lastScreen;
        Rect lastSafe;
        float nextRetainedLabelRefresh;
        readonly List<RankingRow> rankingRows = new List<RankingRow>();
        // Footer and modal labels refresh apart: a new selection rebuilds only the footer.
        readonly List<System.Action> liveContext = new List<System.Action>(), liveModal = new List<System.Action>();
        readonly List<int> retainedRosterIds = new List<int>();
        int retainedSoldierCount;
        float lastDensity;
        bool wideFooter;
        bool BuildingSelection => controller.SelectedTowns.Count+controller.SelectedHarbors.Count>0;
        bool HasSelection => controller && (controller.SelectedTown || controller.SelectedHarbor || controller.SelectedCamp || controller.InspectedTarget || controller.Selection.Count > 0);
        // Compact layouts show the map inside the footer (tab 3); desktop keeps it in its own
        // always-on console at the bottom-right, independent of the selection footer.
        bool FooterVisible => HasSelection || (UiViewport.IsCompact && showMinimap && retainedTab == 3);
        bool MinimapVisible => !UiViewport.IsCompact ? showMinimap : showMinimap && FooterVisible && !FooterCollapsed && (!UiViewport.IsPortrait || retainedTab == 3);

        // Compact bars are a single row of icon+number items in both orientations.
        float RequestedHeaderHeight => !UiViewport.IsCompact ? 48 : UiViewport.MinimumTouchTarget + 6;
        // Phone portrait keeps the footer within ~30% of the screen; it can collapse further to one row.
        float RequestedFooterHeight => !FooterVisible ? 0 : FooterCollapsed ? CollapsedFooterHeight :
            UiViewport.IsPortrait ? Mathf.Min(210, UiViewport.LogicalHeight * .3f) : UiViewport.IsCompact ? 164 : 188;
        float HeaderHeight => Mathf.Max(0, (UiViewport.SafeRect.yMax - UiViewport.WorldRect.yMax) / UiViewport.Scale);
        float FooterHeight => Mathf.Max(0, (UiViewport.BottomPixels - UiViewport.SafeRect.yMin) / UiViewport.Scale);

        void ConfigureViewport()
        {
            UiViewport.SetHudHeights(RequestedHeaderHeight, RequestedFooterHeight);
            // Keep one stable camera framing while the contextual footer opens and
            // closes. Hiding it reveals more map below instead of moving the world.
            UiViewport.SetCameraHudHeights(RequestedHeaderHeight,UiViewport.IsPortrait?210:188);
        }

        void InitializeRetainedUi()
        {
            retainedUi = RtsUiRuntime.Attach(gameObject, "Battle HUD", 20);
            showMinimap = !UiViewport.IsPortrait;
            LoadHudPreferences();
            BuildRetainedUi(true);
        }

        void RefreshRetainedUi()
        {
            if (!retainedUi || !session || !controller) return;
            RefreshStartCountdown();
            SyncMenuPause();
            int modalKind=ModalKind;
            int contextKey = ContextKey();
            bool orientationChanged = lastPortrait != UiViewport.IsPortrait;
            bool resized = lastScreen != new Vector2(Screen.width, Screen.height) || lastSafe != UiViewport.SafeRect || lastDensity != UiViewport.Scale;
            if (lastCompact != UiViewport.IsCompact || orientationChanged || lastModalKind != modalKind || lastFooterVisible != FooterVisible || resized)
            {
                if (orientationChanged) { showMinimap = !UiViewport.IsPortrait; if(retainedTab==3)retainedTab=0; }
                // Entering the desktop layout (e.g. a web canvas that starts small) restores the
                // desktop default instead of keeping a compact-layout state.
                if (!UiViewport.IsCompact && (lastCompact || orientationChanged)) showMinimap = DesktopMinimapPreference();
                BuildRetainedUi(false);
                return;
            }
            RefreshRankingBoard(false);
            if (retainedContextKey != contextKey || RosterChanged())
            {
                retainedContextKey = contextKey;
                RebuildContext();
            }
            if (Time.unscaledTime < nextRetainedLabelRefresh) return;
            nextRetainedLabelRefresh = Time.unscaledTime + .1f;
            UpdateRetainedLabels();
        }

        void UpdateRetainedLabels()
        {
            if (goldLabel != null) goldLabel.text = GameText.Localize(GoldText);
            if (citiesLabel != null) citiesLabel.text = GameText.Localize(CitiesText);
            if (populationLabel != null) populationLabel.text = GameText.Localize(PopulationText);
            if (roundLabel != null)
            {
                // Live economy values keep the dial smooth between HUD snapshots.
                int round = session.Economy.Round; float elapsed = session.Economy.ElapsedInRound;
                roundLabel.text = IncomeLabel(round, elapsed, UiViewport.IsCompact);
                if (incomeRing != null) incomeRing.Progress = IncomeCountdown.Progress(elapsed);
                if (incomeButton != null) incomeButton.tooltip = IncomeDetail(round, elapsed, hud.Income);
            }
            if (pauseButton != null) { pauseButton.text = GameText.Localize(session.Paused ? "Continuar" : "Pausa");pauseButton.SetEnabled(!session.IsStarting); }
            if(pauseNotice!=null)pauseNotice.style.display=PauseNoticeVisible?DisplayStyle.Flex:DisplayStyle.None;
            for(int i=0;i<liveContext.Count;i++)liveContext[i]();
            for(int i=0;i<liveModal.Count;i++)liveModal[i]();
            UpdateRankingLabels();
        }

        void RebuildContext()
        {
            if (FooterCollapsed && footer != null)
            {
                footer.Clear(); liveContext.Clear(); RememberRoster();
                BuildCollapsedFooter(footer);
                return;
            }
            if (context == null) return;
            context.Clear(); liveContext.Clear();
            RememberRoster();
            if (wideFooter) { wideContext.Clear(); BuildWideContext(context, wideContext); }
            else BuildContext(context);
        }

        int ContextKey()
        {
            unchecked
            {
                int key = retainedTab;
                key = key * 23 + session.Economy.Gold[0];
                key = key * 29 + (controller.InspectedTarget ? controller.InspectedTarget.EntityId : 0);
                key = key * 41 + (controller.SelectedTown ? controller.SelectedTown.GetEntityId().GetHashCode() * 17 + controller.SelectedTown.State.Owner : 0);
                key = key * 43 + (controller.SelectedHarbor ? controller.SelectedHarbor.GetEntityId().GetHashCode() * 17 + controller.SelectedHarbor.Owner : 0);
                key = key * 47 + (controller.SelectedCamp ? controller.SelectedCamp.GetEntityId().GetHashCode() : 0);
                for (int i = 0; i < controller.SelectedTowns.Count; i++) key = key * 53 + controller.SelectedTowns[i].GetEntityId().GetHashCode() * 17 + controller.SelectedTowns[i].State.Owner + controller.SelectedTowns[i].QueueCount * 97 + controller.SelectedTowns[i].State.Level * 101;
                for (int i = 0; i < controller.SelectedHarbors.Count; i++)
                {
                    var harbor = controller.SelectedHarbors[i];
                    int linked = harbor.IsImportedPort && harbor.LinkedTown ? harbor.LinkedTown.QueueCount : 0;
                    key = key * 59 + harbor.GetEntityId().GetHashCode() * 17 + harbor.Owner + harbor.QueueCount * 103 + linked * 107;
                }
                for(int i=0;i<controller.Selection.Count;i++)if(controller.Selection[i]&&controller.Selection[i].Type.SeaMotor)key=key*61+controller.Selection[i].EntityId*17+controller.Selection[i].CargoCount;
                key=key*67+controller.ProductionPage(ProductionBuilding.City)*3+controller.ProductionPage(ProductionBuilding.Harbor);
                return key;
            }
        }

        void BuildRetainedUi(bool initial)
        {
            SyncMenuPause();
            ConfigureViewport();
            liveContext.Clear(); liveModal.Clear(); rankingRows.Clear();
            context=null;wideContext=null;footer=null;incomeRing=null;incomeButton=null;
            lastCompact = UiViewport.IsCompact; lastPortrait = UiViewport.IsPortrait;
            lastModalKind=ModalKind;lastFooterVisible=FooterVisible;
            retainedContextKey = ContextKey(); RememberRoster(); lastScreen = new Vector2(Screen.width, Screen.height); lastSafe = UiViewport.SafeRect; lastDensity=UiViewport.Scale; nextRetainedLabelRefresh = Time.unscaledTime;
            retainedRoot = new VisualElement { name = "Battle retained UI", pickingMode = PickingMode.Ignore };
            retainedRoot.style.flexGrow = 1;
            BuildHeader(retainedRoot);
            if(FooterVisible) { BuildFooter(retainedRoot); BuildFooterHandle(retainedRoot); }
            BuildDesktopMinimapPanel(retainedRoot);
            BuildWorldQueues(retainedRoot);
            if (MinimapVisible) BuildMinimapHitOverlay(retainedRoot);
            if (lastModalKind!=0) BuildModal(retainedRoot);
            BuildStartCountdown(retainedRoot);
            BuildPauseNotice(retainedRoot);
            // Last, so the pause plaque never covers the board (the board hides while a modal is open).
            rankingBoard=null;lastRankingVisible=false;
            if (RankingVisible) BuildRankingBoard(retainedRoot);
            // An open menu/result must draw above the feedback overlay (log, toasts) and take its pointer events.
            retainedUi.SortingOrder = lastModalKind!=0 ? FeedbackSortingOrder + 1 : 20;
            retainedUi.SetContent(retainedRoot);
        }

        // On phones the ranking board takes the same strip under the header.
        bool PauseNoticeVisible=>session.Paused&&!session.IsStarting&&session.Winner<0&&!controller.HelpVisible&&!controller.ScoreboardVisible&&!(UiViewport.IsCompact&&RankingVisible);
        void BuildPauseNotice(VisualElement root)
        {
            pauseNotice=RtsUiStyle.Panel("HUD paused notice");pauseNotice.pickingMode=PickingMode.Ignore;
            pauseNotice.style.position=Position.Absolute;pauseNotice.style.left=Length.Percent(50);pauseNotice.style.top=HeaderHeight+(UiViewport.IsCompact?6:10);
            float plaque=UiViewport.IsCompact?190:260;pauseNotice.style.width=plaque;pauseNotice.style.marginLeft=-plaque*.5f;
            pauseNotice.style.alignItems=Align.Center;pauseNotice.style.paddingTop=6;pauseNotice.style.paddingBottom=6;
            var title=RtsUiStyle.Title("PAUSADO","Paused title",UiViewport.IsCompact?18:24);title.pickingMode=PickingMode.Ignore;pauseNotice.Add(title);
            root.Add(pauseNotice);
            pauseNotice.style.display=PauseNoticeVisible?DisplayStyle.Flex:DisplayStyle.None;
        }

        void BuildStartCountdown(VisualElement root)
        {
            startCountdown=RtsUiStyle.Panel("Match start countdown");startCountdown.pickingMode=PickingMode.Ignore;
            startCountdown.style.position=Position.Absolute;startCountdown.style.left=Length.Percent(50);
            startCountdown.style.top=Length.Percent(UiViewport.IsPortrait?23:27);
            float countdownWidth=Mathf.Min(UiViewport.IsPortrait?360:540,UiViewport.LogicalWidth-24);
            startCountdown.style.width=countdownWidth;startCountdown.style.marginLeft=-countdownWidth*.5f;
            startCountdown.style.paddingLeft=UiViewport.IsCompact?16:22;startCountdown.style.paddingRight=UiViewport.IsCompact?16:22;
            startCountdown.style.paddingTop=14;startCountdown.style.paddingBottom=16;

            var heading=new VisualElement();RtsUiStyle.Row(heading);heading.pickingMode=PickingMode.Ignore;
            var title=RtsUiStyle.Title("RIESGUS · DESPLIEGUE",null,UiViewport.IsCompact?15:18);title.pickingMode=PickingMode.Ignore;title.style.flexGrow=1;
            heading.Add(title);
            startCountdownNumber=RtsUiStyle.Label(Mathf.CeilToInt(BattleSession.DefaultStartCountdownSeconds).ToString(),"Countdown number",UiViewport.IsCompact?38:44);startCountdownNumber.style.color=RtsUiStyle.Gold;startCountdownNumber.style.unityFontStyleAndWeight=FontStyle.Bold;startCountdownNumber.pickingMode=PickingMode.Ignore;
            heading.Add(startCountdownNumber);startCountdown.Add(heading);

            var progressTrack=new VisualElement { name="Countdown progress",pickingMode=PickingMode.Ignore };
            progressTrack.style.height=4;progressTrack.style.marginTop=4;progressTrack.style.marginBottom=10;progressTrack.style.backgroundColor=RtsUiStyle.Slate;
            startCountdownProgress=new VisualElement { name="Countdown progress fill",pickingMode=PickingMode.Ignore };
            startCountdownProgress.style.height=4;startCountdownProgress.style.backgroundColor=RtsUiStyle.Gold;progressTrack.Add(startCountdownProgress);startCountdown.Add(progressTrack);

            var milestones=new VisualElement { name="Countdown milestones",pickingMode=PickingMode.Ignore };
            string[] names={
                "1 · Selecciona una ciudad. Crea unidades e invade.",
                "2 · La guarnición no sale sin un relevo aliado.",
                "3 · Completa países para obtener oro y refuerzos."
            };
            for(int i=0;i<startCountdownMilestones.Length;i++)
            {
                var label=RtsUiStyle.Label(names[i],"Countdown milestone "+(i+1),UiViewport.IsCompact?13:14);label.pickingMode=PickingMode.Ignore;
                label.style.whiteSpace=WhiteSpace.Normal;label.style.marginBottom=i<startCountdownMilestones.Length-1?5:0;
                startCountdownMilestones[i]=label;milestones.Add(label);
            }
            startCountdown.Add(milestones);root.Add(startCountdown);RefreshStartCountdown();
        }

        void RefreshStartCountdown()
        {
            if(startCountdown==null)return;
            startCountdown.style.display=session.IsStarting?DisplayStyle.Flex:DisplayStyle.None;
            if(!session.IsStarting)return;
            float remaining=session.StartCountdownRemaining;
            startCountdownNumber.text=Mathf.CeilToInt(remaining).ToString();
            startCountdownProgress.style.width=Length.Percent(session.StartCountdownProgress*100);
            int stage=session.BriefingLine;
            for(int i=0;i<startCountdownMilestones.Length;i++)
            {
                startCountdownMilestones[i].style.color=i==stage?RtsUiStyle.Gold:RtsUiStyle.Muted;
                startCountdownMilestones[i].style.opacity=i==stage?1:.82f;
            }
        }

        void BuildHeader(VisualElement root)
        {
            header = RtsUiStyle.Panel("HUD header"); header.style.position = Position.Absolute;
            header.style.left = 0; header.style.top = 0; header.style.right = 0; header.style.height = HeaderHeight;
            header.style.paddingLeft = 6; header.style.paddingRight = 6; header.style.paddingTop = UiViewport.IsPortrait?1:2; header.style.paddingBottom = UiViewport.IsPortrait?1:2;
            if (!UiViewport.IsCompact) BuildWideHeader(); else BuildCompactHeader();
            root.Add(header);
        }

        void BuildWideHeader()
        {
            RtsUiStyle.Row(header);
            var title = RtsUiStyle.Title("RIESGUS", null, 17); header.Add(title);
            AddGoldDisplay(header);
            AddIncomeDisplay(header);
            AddCitiesDisplay(header);
            AddPopulationDisplay(header);
            var spacer = new VisualElement { pickingMode = PickingMode.Ignore }; spacer.style.flexGrow = 1; header.Add(spacer);
            // Ranking and Map live in the quick bar beside the minimap.
            pauseButton = HeaderButton(session.Paused ? "Continuar" : "Pausa", () => { session.TogglePause(); UpdateRetainedLabels(); }); header.Add(pauseButton);
            header.Add(HeaderButton("Menú", OpenMenu));
        }

        // One row on every phone/tablet orientation: icon+number items, details on hover/long-press.
        void BuildCompactHeader()
        {
            var top = new VisualElement { name="HUD resource row" }; RtsUiStyle.Row(top);top.style.height=UiViewport.MinimumTouchTarget;top.style.flexShrink=0;
            AddGoldDisplay(top);
            AddIncomeDisplay(top);
            AddCitiesDisplay(top);
            AddPopulationDisplay(top);
            var spacer = new VisualElement { pickingMode = PickingMode.Ignore }; spacer.style.flexGrow = 1; spacer.style.flexShrink = 1; top.Add(spacer);
            top.Add(HeaderButton("Menú", OpenMenu));
            header.Add(top);
        }

        Label HeaderLabel(string text)
        {
            var label = RtsUiStyle.Label(text, null, UiViewport.IsCompact?12:14); label.style.marginLeft = UiViewport.IsCompact?2:4; label.style.marginRight = UiViewport.IsCompact?2:4; label.style.marginTop=0;label.style.marginBottom=0;
            // Never wrap a bar item onto a second line; the tooltip carries the long form.
            label.style.whiteSpace=WhiteSpace.NoWrap;label.style.overflow=Overflow.Hidden;label.style.textOverflow=TextOverflow.Ellipsis;label.style.flexShrink=1;label.style.minWidth=0;
            return label;
        }
        string CitiesText => UiViewport.IsCompact ? hud.OwnedTowns + "/" + MapLayout.Towns.Length : hud.OwnedTowns + " / " + MapLayout.Towns.Length;

        static Button HeaderButton(string text, System.Action action)
        {
            var button = RtsUiStyle.Button(text, action);
            float height=UiViewport.IsTouchLayout?UiViewport.MinimumTouchTarget:36;
            button.style.height=button.style.minHeight=height;
            button.style.paddingTop=2;button.style.paddingBottom=2;button.style.marginBottom=0;button.style.marginTop=0;button.style.marginLeft=0;button.style.marginRight=4;
            button.style.fontSize=UiViewport.IsCompact?12:13;button.style.flexShrink=0;
            if(UiViewport.IsCompact){button.style.paddingLeft=button.style.paddingRight=8;button.style.minWidth=UiViewport.MinimumTouchTarget;}
            return button;
        }

        void OpenMenu() { controller.CancelCursor(); menuTab = 0; controller.HelpVisible = true; BuildRetainedUi(false); }
        void CloseModal() { controller.CancelCursor(); controller.HelpVisible = false; BuildRetainedUi(false); }
        void ToggleMinimap()
        {
            bool visible=MinimapVisible;showMinimap=!visible;
            if(!UiViewport.IsCompact)SavePreference(MinimapPreference,showMinimap?1:0);
            else { retainedTab=visible?0:3; if(!visible)footerCollapsed=false; }
            BuildRetainedUi(false);
        }

        void BuildFooter(VisualElement root)
        {
            footer = RtsUiStyle.Panel("HUD footer"); footer.style.position = Position.Absolute;
            footer.style.left = UiViewport.IsCompact && MinimapVisible && !UiViewport.IsPortrait ? MinimapRect().xMax + 8 - UiViewport.SafeRect.xMin/UiViewport.Scale : 0;
            // Desktop: selection and command grid take the left/centre; the minimap console owns the right.
            footer.style.right = UiViewport.IsCompact ? 0 : DesktopPanelWidth + 6; footer.style.bottom = 0;
            footer.style.height = FooterHeight;
            footer.style.paddingTop=6;footer.style.paddingBottom=6;
            wideFooter = !UiViewport.IsCompact;
            if (FooterCollapsed)
            {
                footer.style.paddingLeft=8;footer.style.paddingRight=8;
                context=null;wideContext=null;
                BuildCollapsedFooter(footer);root.Add(footer);
                return;
            }
            if (UiViewport.IsCompact) { footer.style.paddingLeft=10; footer.style.paddingRight=10; }
            if (!wideFooter)
            {
                context = new ScrollView(ScrollViewMode.Vertical) { name = "HUD context" }; context.style.flexGrow = 1;context.style.minHeight=0; RtsUiStyle.ConfigureScroll((ScrollView)context);
                wideContext = null;
            }
            else
            {
                var columns = new VisualElement { name = "HUD wide columns" }; RtsUiStyle.Row(columns); columns.style.flexGrow = 1;columns.style.minHeight=0;columns.style.alignItems=Align.Stretch;
                context = new ScrollView(ScrollViewMode.Vertical) { name = "HUD selection column" }; context.style.width = Length.Percent(43); context.style.flexShrink = 0; RtsUiStyle.ConfigureScroll((ScrollView)context);
                wideContext = new ScrollView(ScrollViewMode.Vertical) { name = "HUD contextual column" }; wideContext.style.flexGrow = 1;wideContext.style.minWidth=0; wideContext.style.marginLeft = 16; RtsUiStyle.ConfigureScroll((ScrollView)wideContext);
                wideContext.style.paddingLeft=14;wideContext.style.borderLeftWidth=1;wideContext.style.borderLeftColor=RtsUiStyle.Bronze;
                ((ScrollView)context).horizontalScrollerVisibility=ScrollerVisibility.Hidden;
                ((ScrollView)wideContext).horizontalScrollerVisibility=ScrollerVisibility.Hidden;
                context.style.minHeight=0;wideContext.style.minHeight=0;
                columns.Add(context); columns.Add(wideContext); footer.Add(columns);
            }
            // Like the WC3 command panel, the footer never shows a scrollbar: a few pixels of padding
            // overflow drew an empty track beside it. Longer content still scrolls by wheel or drag.
            ((ScrollView)context).verticalScrollerVisibility=ScrollerVisibility.Hidden;
            if(wideContext!=null)((ScrollView)wideContext).verticalScrollerVisibility=ScrollerVisibility.Hidden;

            if (wideFooter) BuildWideContext(context, wideContext); else BuildContext(context);
            if (UiViewport.IsPortrait && MinimapVisible) context.style.visibility=Visibility.Hidden;
            if (!wideFooter) footer.Add(context); root.Add(footer);
        }

        void BuildWideContext(VisualElement selection, VisualElement contextual)
        {
            selection.style.width=Length.Percent(BuildingSelection?100:43);
            contextual.style.display=BuildingSelection?DisplayStyle.None:DisplayStyle.Flex;
            if(BuildingSelection){BuildContext(selection);return;}
            BuildSelectionWithPortrait(selection);
            if (controller.SelectedCamp)
                BuildCampOrders(contextual);
            else if(controller.Selection.Count>0)
                BuildOrders(contextual);
        }

        void BuildCampOrders(VisualElement root)
        {
            AddTitle(root, "ÓRDENES DE HOGUERA");
            AddInfo(root, "Clic derecho en terreno fija la salida de los refuerzos del país.");
            root.Add(GridButton("Borrar salida", controller.ClearCampRally));
        }

        void BuildSelectionWithPortrait(VisualElement root)
        {
            CombatTarget shown = controller.Selection.Count == 1 ? controller.Selection[0] : controller.InspectedTarget;
            Soldier unit = shown as Soldier;
            if (!unit) { BuildSelection(root);return; }
            var row=new VisualElement();RtsUiStyle.Row(row);row.style.alignItems=Align.FlexStart;
            var frame=RtsUiStyle.Panel("HUD portrait frame");frame.style.paddingLeft=5;frame.style.paddingRight=5;frame.style.paddingTop=4;frame.style.paddingBottom=4;frame.style.marginRight=8;frame.style.flexShrink=0;
            var portrait = new Image { name = "HUD unit portrait", image = CachedPortrait(UnitVariantViews.PortraitResource(unit.Kind)), scaleMode = ScaleMode.ScaleToFit };
            portrait.style.width = 64; portrait.style.height = 72;
            frame.Add(portrait);row.Add(frame);
            var details=new VisualElement();details.style.flexGrow=1;details.style.minWidth=0;BuildSelection(details);row.Add(details);root.Add(row);
        }


        Rect MinimapRect()
        {
            if (!UiViewport.IsCompact) return DesktopMinimapRect();
            float mapHeight = Mathf.Min(156, Mathf.Max(80, FooterHeight - 52));
            float mapWidth = Mathf.Min(208, mapHeight * (208f / 156f));
            float safeTop = (Screen.height - UiViewport.SafeRect.yMax) / UiViewport.Scale;
            float footerTop = safeTop + UiViewport.LogicalHeight - FooterHeight;
            float x = UiViewport.IsPortrait ? UiViewport.SafeRect.center.x/UiViewport.Scale-mapWidth*.5f : UiViewport.SafeRect.xMin/UiViewport.Scale+16;
            float y = UiViewport.IsPortrait ? footerTop + FooterHeight - mapHeight - 8 : footerTop + 23;
            return new Rect(x, y, mapWidth, mapHeight);
        }

        void BuildMinimapHitOverlay(VisualElement root)
        {
            Rect map = MinimapRect();
            float scale = UiViewport.Scale;
            var hit = new VisualElement { name = "HUD minimap input", pickingMode = PickingMode.Position };
            hit.style.position = Position.Absolute;
            hit.style.left = map.x - UiViewport.SafeRect.xMin / scale;
            hit.style.top = map.y - (Screen.height - UiViewport.SafeRect.yMax) / scale;
            hit.style.width = map.width; hit.style.height = map.height;
            hit.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (controller == null || controller.HelpVisible) return;
                float x = Mathf.Clamp01(evt.localPosition.x / Mathf.Max(1, map.width));
                float y = Mathf.Clamp01(evt.localPosition.y / Mathf.Max(1, map.height));
                Vector3 point = MapLayout.Point(Mathf.Lerp(MapLayout.PlayableMin.x, MapLayout.PlayableMax.x, x), Mathf.Lerp(MapLayout.PlayableMax.y, MapLayout.PlayableMin.y, y));
                if (evt.button == 0 && controller.OrderCursor) controller.OrderAt(point, controller.AttackCursor);
                else if (evt.button == 0) controller.Focus(point);
                else if (evt.button == 1) controller.OrderAt(point, controller.AttackCursor);
                evt.StopPropagation();
            });
            root.Add(hit);
        }

        void BuildContext(VisualElement root)
        {
            // Commands and purchases are available immediately after selecting their owner.
            if(BuildingSelection)
            {
                BuildCommandCard(root);
                return;
            }
            if(controller.Selection.Count>0)BuildOrders(root);
            BuildSelectionWithPortrait(root);
        }

        void BuildSelection(VisualElement root)
        {
            if (controller.SelectedCamp)
            {
                var camp = controller.SelectedCamp; AddTitle(root, GameText.Localize(camp.DisplayName).ToUpperInvariant());
                LiveInfo(root, () => camp.HasRally ? "Salida fijada. Clic derecho cambia el punto de reunión." : "Los refuerzos esperan en la hoguera hasta fijar una salida.");
                var clearRally = RtsUiStyle.Button("BORRAR SALIDA", controller.ClearCampRally);
                root.Add(clearRally);
                System.Action refreshRally = () => clearRally.style.display = camp.HasRally ? DisplayStyle.Flex : DisplayStyle.None;
                liveContext.Add(refreshRally); refreshRally();
                var group = hud.Countries[camp.Country]; LiveInfo(root, () => GameText.Format("HOGUERA · {0} / {1} ciudades", group.Owned, group.CityCount));
                foreach (var town in group.Cities)
                    if (town)
                    {
                        var button = RtsUiStyle.Button("", () => { controller.SelectTown(town); controller.Focus(town.transform.position); });
                        System.Action refreshTown = () => button.text = town ? GameText.Format("{0} · {1}", town.DisplayName, VisualFactory.TeamName(town.State.Owner)) : GameText.Localize("Ciudad retirada");
                        root.Add(button); liveContext.Add(refreshTown); refreshTown();
                    }
                return;
            }
            if (controller.SelectedTowns.Count + controller.SelectedHarbors.Count > 1)
            {
                AddTitle(root, GameText.Format("EDIFICIOS SELECCIONADOS · {0}", controller.SelectedTowns.Count + controller.SelectedHarbors.Count));
                for (int i = 0; i < controller.SelectedTowns.Count; i++) AddInfo(root, controller.SelectedTowns[i].DisplayName);
                for (int i = 0; i < controller.SelectedHarbors.Count; i++) AddInfo(root, controller.SelectedHarbors[i].DisplayName);
                return;
            }
            if (controller.SelectedTown && !controller.SelectedHarbor)
            {
                var town = controller.SelectedTown;
                BuildingInfo(root,()=>town?GameText.Format("{0} · {1}",town.DisplayName,VisualFactory.TeamName(town.State.Owner)):"Ciudad retirada"); return;
            }
            if (controller.SelectedHarbor)
            {
                var harbor = controller.SelectedHarbor;
                BuildingInfo(root,()=>harbor?GameText.Format("{0} · {1}",harbor.DisplayName,VisualFactory.TeamName(harbor.Owner)):"Puerto retirado"); return;
            }
            if (controller.Selection.Count > 0)
            {
                int count = controller.Selection.Count;
                AddTitle(root, count == 1 ? GameText.Localize(controller.Selection[0].Type.Name).ToUpperInvariant() : GameText.Format("{0} UNIDADES SELECCIONADAS", count));
                BuildSelectionRoster(root);
                foreach(var actor in controller.Selection)if(actor is Ship ship&&ship.Type.CanTransport&&ship.CargoCount>0)BuildCargoRoster(root,ship);
                if(controller.Selection.Count==1&&controller.Selection[0] is Soldier only)LiveInfo(root,()=>SoldierStats(only));
                return;
            }
            if (controller.InspectedTarget is Soldier inspected)
            {
                var profile = UnitCatalog.Get(inspected.Kind);
                AddTitle(root, UnitCatalog.Get(inspected.Kind).Name.ToUpperInvariant());
                LiveInfo(root,()=>SoldierStats(inspected));
                return;
            }
        }

        // Unit command card. Keys are the unit hotkeys that stay live while no building is selected.
        (string title,RtsGlyph glyph,System.Action action,string key)[] PrimaryOrders() => new (string,RtsGlyph,System.Action,string)[]
        {
            ("Mover",RtsGlyph.Move,controller.ArmMove,"M"),("Atacar",RtsGlyph.Sword,controller.ArmAttack,"A"),
            ("Patrullar",RtsGlyph.Patrol,controller.ArmPatrol,"P"),("Detener",RtsGlyph.Stop,controller.Stop,"S"),
            ("Mantener",RtsGlyph.Shield,controller.Hold,"H"),("Centrar",RtsGlyph.Focus,controller.FocusSelection,null)
        };
        (string title,RtsGlyph glyph,System.Action action,string key)[] NavalOrders() => new (string,RtsGlyph,System.Action,string)[]
        {
            ("Embarcar",RtsGlyph.Board,controller.BoardNearby,"B"),("Desembarcar",RtsGlyph.Unload,controller.UnloadFleet,"D"),
            ("Puerto",RtsGlyph.Port,controller.FocusHarbor,"F3")
        };

        void BuildOrders(VisualElement root)
        {
            var grid=new VisualElement { name="HUD direct actions" };
            var row=new VisualElement { name="HUD primary action row" };RtsUiStyle.Row(row);
            row.style.flexShrink=0;grid.Add(row);
            foreach(var order in PrimaryOrders())row.Add(ActionButton(order.title,order.glyph,order.action,order.key));
            if(controller.Selection.Exists(actor=>actor&&actor.Type.SeaMotor))
            {
                row=new VisualElement { name="HUD naval action row" };RtsUiStyle.Row(row);
                row.style.flexShrink=0;grid.Add(row);
                foreach(var order in NavalOrders())row.Add(ActionButton(order.title,order.glyph,order.action,order.key));
            }
            root.Add(grid);
        }

        void BuildOrderCells(VisualElement strip,float size)
        {
            foreach(var order in PrimaryOrders())strip.Add(ActionButton(order.title,order.glyph,order.action,null,size));
            if(controller.Selection.Exists(actor=>actor&&actor.Type.SeaMotor))
                foreach(var order in NavalOrders())strip.Add(ActionButton(order.title,order.glyph,order.action,null,size));
        }

        static string UnitTooltip(in UnitType profile)
        {
            string text=GameText.Localize(string.IsNullOrEmpty(profile.Role)?profile.Name:profile.Role)+" · "+GameText.Format("{0} vida",profile.MaxHealth)+" · "+GameText.Format("armadura {0} {1}",profile.Armor,profile.ArmorType);
            if(profile.CanAttack)text+=" · "+profile.Weapon.DamageText+" "+profile.AttackType+" · "+GameText.Format("alcance {0}",profile.Weapon.Range);
            if(profile.CanTransport)text+=" · "+GameText.Format("carga {0}",profile.Transport.Capacity);
            if(profile.Mana.Enabled)text+=" · "+GameText.Format("maná {0}",profile.Mana.Maximum);
            return text;
        }

        static Button GridButton(string text, System.Action action)
        {
            var button = RtsUiStyle.Button(text, action);
            if (UiViewport.IsCompact) button.style.width = Length.Percent(46);
            else button.style.minWidth = 126;
            return button;
        }

        static string PurchaseTitle(string product,ProductionBatchPreview preview) =>
            preview.IsGrouped?product+" ×"+preview.CandidateCount:product;

        static string PurchaseCost(ProductionBatchPreview preview,int unitCost,string hotkey)
        {
            string cost=preview.IsGrouped
                ? (preview.PlannedCount==preview.CandidateCount?GameText.Format("{0} oro",preview.PlannedCost):GameText.Format("Hasta ×{0} · {1} oro",preview.PlannedCount,preview.PlannedCost))
                : GameText.Format("{0} oro",unitCost);
            if(preview.UnfundedCount>0)cost+=" · "+GameText.Localize("falta oro");
            return string.IsNullOrEmpty(hotkey)?cost:cost+" · "+hotkey;
        }

        static readonly Dictionary<string, Texture2D> portraitCache = new Dictionary<string, Texture2D>();
        static Texture2D CachedPortrait(string resource)
        {
            if (!portraitCache.TryGetValue(resource, out var texture)) { texture = Resources.Load<Texture2D>(resource); portraitCache.Add(resource, texture); }
            return texture;
        }

        List<int> RankedPlayers()
        {
            var order = new List<int>(); for (int i = 0; i < session.PlayerCount; i++) order.Add(i);
            order.Sort((a, b) => { int compare = hud.PlayerCities[b].CompareTo(hud.PlayerCities[a]); return compare != 0 ? compare : a.CompareTo(b); });
            return order;
        }

        static void AddTitle(VisualElement root, string text)
        {
            var title = RtsUiStyle.Title(text, null, UiViewport.IsCompact?14:17);title.style.whiteSpace=WhiteSpace.Normal; title.style.marginBottom = 4; root.Add(title);
        }
        static void AddInfo(VisualElement root, string text)
        {
            var label = RtsUiStyle.Label(text, null, 14); label.style.color = RtsUiStyle.Muted; label.style.whiteSpace = WhiteSpace.Normal; label.style.marginBottom = 7; root.Add(label);
        }
        void LiveInfo(VisualElement root,System.Func<string> value,List<System.Action> live=null)
        {
            var label=RtsUiStyle.Label(value(),null,13);label.style.color=RtsUiStyle.Muted;label.style.whiteSpace=WhiteSpace.Normal;label.style.marginBottom=4;
            root.Add(label);(live??liveContext).Add(()=>label.text=GameText.Localize(value()));
        }
        static string SoldierStats(Soldier unit)
        {
            if(!unit||!unit.IsAlive)return "Unidad eliminada";
            var profile=UnitCatalog.Get(unit.Kind);
            var mana=unit.Mana;
            string roar=unit.IsRoaring?" · "+GameText.Format("rugido +{0}%",Mathf.RoundToInt(profile.Roar.DamageBonus*100f)):"";
            return GameText.Localize(profile.Name)+" · "+GameText.Format("{0} / {1} vida",Mathf.CeilToInt(unit.Health),profile.MaxHealth)+(mana!=null&&mana.Enabled?" · "+GameText.Format("{0} / {1} maná",Mathf.FloorToInt(mana.Current),mana.Maximum):"")+" · "+profile.Weapon.DamageText+" "+profile.AttackType+" · "+GameText.Format("alcance {0}",profile.Weapon.Range)+" · "+GameText.Format("armadura {0} {1}",profile.Armor,profile.ArmorType)+roar;
        }
    }
}
