using UnityEngine;
using UnityEngine.UIElements;

namespace RiskAI
{
    /// <summary>
    /// In-battle menu: a centred window with a close X, section tabs (Partida, Sonido, Cámara,
    /// Controles, Idioma) and real controls — sliders for volumes and camera speed, switches for
    /// on/off settings. Values persist through their owners (Sfx, Music, GameFeel, PlayerPrefs).
    /// </summary>
    public sealed partial class BattleHud
    {
        // Retained modal state. Income and population are detail pages opened from the top bar.
        const int MenuGame = 0, MenuControls = 1, MenuIncome = 3, MenuPopulation = 4, MenuSound = 5, MenuCamera = 6, MenuLanguage = 7;
        const string CameraSpeedPreference = "riskai.camera.speed", EdgePanPreference = "riskai.camera.edgepan";
        int menuTab;
        bool confirmingExit, menuOpen, menuPaused;

        static readonly (int tab, string title, RtsGlyph glyph)[] MenuSections =
        {
            (MenuGame, "Partida", RtsGlyph.City), (MenuSound, "Sonido", RtsGlyph.Speaker), (MenuCamera, "Cámara", RtsGlyph.Focus), (MenuControls, "Controles", RtsGlyph.Hand), (MenuLanguage, "Idioma", RtsGlyph.Chat)
        };

        /// <summary>Opens the menu on a section ("game", "sound", "camera", "controls", "language"); used by UI captures.</summary>
        public void OpenMenuSection(string section)
        {
            controller.CancelCursor();
            menuTab = section == "sound" ? MenuSound : section == "camera" ? MenuCamera : section == "controls" ? MenuControls : section == "language" ? MenuLanguage : MenuGame;
            controller.HelpVisible = true;
            BuildRetainedUi(false);
        }

        bool MenuPage => menuTab != MenuIncome && menuTab != MenuPopulation;

        /// <summary>
        /// The battle waits while its menu is open, and resumes only if the menu was what stopped it.
        /// Every way of closing passes through here: buttons, Esc, F1 or code that clears HelpVisible.
        /// </summary>
        void SyncMenuPause()
        {
            if (!controller.HelpVisible) menuTab = MenuGame;
            bool open = controller.HelpVisible && MenuPage && session.Winner < 0;
            if (!open) confirmingExit = false;
            // Resumed with F10 behind the menu: that choice, and any later pause, belong to the player.
            if (!session.Paused) menuPaused = false;
            if (open == menuOpen || open && session.IsStarting) return;
            menuOpen = open;
            if (open) { if (!session.Paused) { session.TogglePause(); menuPaused = session.Paused; } }
            else if (menuPaused) { menuPaused = false; session.TogglePause(); }
        }

        // The only way to continue on compact layouts, whose header has no pause button.
        void ResumeFromMenu() { if (session.Paused) session.TogglePause(); CloseModal(); }

        string MenuHeading => menuTab == MenuIncome ? "DESGLOSE DEL ORO" : menuTab == MenuPopulation ? "UNIDADES" : session.Paused ? "PARTIDA EN PAUSA" : "MENÚ";

        void BuildModal(VisualElement root)
        {
            bool result = session.Winner >= 0, compact = UiViewport.IsCompact, shortScreen = compact && UiViewport.LogicalHeight < 520;
            // The result is drawn once, so it needs the figures of the final tick.
            if (result) RefreshHudSnapshot();
            modal = new VisualElement { name = "HUD modal", pickingMode = PickingMode.Position };
            modal.style.position = Position.Absolute; modal.style.left = 0; modal.style.top = 0; modal.style.right = 0; modal.style.bottom = 0;
            modal.style.backgroundColor = new Color(.01f, .02f, .03f, .72f);
            modal.style.alignItems = Align.Center; modal.style.justifyContent = Justify.Center;
            MenuUi.Padding(modal, compact ? 8 : 40, compact ? 8 : 36);
            var panel = RtsUiStyle.Panel("HUD modal panel"); panel.style.flexShrink = 1; panel.style.minHeight = 0;
            panel.style.width = Length.Percent(100); panel.style.maxWidth = result ? 640 : 860;
            // Sections share one window size, so switching tabs never moves the buttons.
            if (!result) { panel.style.height = Length.Percent(100); panel.style.maxHeight = compact ? 700 : 560; }
            else panel.style.maxHeight = Length.Percent(100);
            MenuUi.Padding(panel, compact ? 14 : 24, compact ? 12 : 20);

            if (result) BuildResultHeader(panel);
            else
            {
                var head = new VisualElement { name = "HUD modal header" }; RtsUiStyle.Row(head); head.style.flexShrink = 0; head.style.marginBottom = compact ? 8 : 14;
                var words = new VisualElement(); words.style.flexGrow = 1; words.style.flexShrink = 1; words.style.minWidth = 0;
                var title = RtsUiStyle.Title(MenuHeading, "HUD modal title", compact ? 18 : 24); MenuUi.Margin(title, 0); MenuUi.Padding(title, 0, 0); words.Add(title);
                liveModal.Add(() => title.text = GameText.Localize(MenuHeading));
                words.Add(MenuUi.Paragraph(GameText.Localize(MenuUi.MapTitle(MapLayout.Scenario)) + " · " + GameText.Format("{0} jugadores", session.PlayerCount) + " · " + GameText.Localize(session.DifficultyName), 12));
                head.Add(words);
                if (shortScreen)
                {
                    // A phone on its side has no height for an action bar.
                    var resume = MenuUi.Primary("SEGUIR JUGANDO", ResumeFromMenu, "HUD modal back"); resume.style.minHeight = UiViewport.MinimumTouchTarget; resume.style.fontSize = 14; resume.style.paddingLeft = resume.style.paddingRight = 20; head.Add(resume);
                }
                head.Add(CloseButton()); panel.Add(head);
            }

            // Wide windows keep the sections in a side column; portrait puts them in a strip above.
            bool side = !UiViewport.IsPortrait;
            var body = new VisualElement { name = "HUD modal body" }; body.style.flexGrow = result ? 0 : 1; body.style.flexShrink = 1; body.style.minHeight = 0;
            body.style.flexDirection = side ? FlexDirection.Row : FlexDirection.Column;
            if (!result && MenuPage) body.Add(MenuTabs(side));
            var scroll = new ScrollView(ScrollViewMode.Vertical) { name = "HUD modal scroll" }; scroll.style.flexGrow = 1; scroll.style.flexShrink = 1; scroll.style.minHeight = 0; scroll.style.minWidth = 0;
            RtsUiStyle.ConfigureScroll(scroll); scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden; body.Add(scroll); panel.Add(body);
            if (result) BuildResult(scroll);
            else if (menuTab == MenuIncome) BuildIncome(scroll);
            else if (menuTab == MenuPopulation) BuildPopulation(scroll);
            else if (menuTab == MenuSound) BuildSoundSection(scroll);
            else if (menuTab == MenuCamera) BuildCameraSection(scroll);
            else if (menuTab == MenuControls) BuildControlsSection(scroll);
            else if (menuTab == MenuLanguage) BuildLanguageSection(scroll);
            else BuildGameSection(scroll);

            var actions = new VisualElement { name = "HUD modal actions" }; actions.style.flexShrink = 0; actions.style.marginTop = compact ? 8 : 14;
            if (result)
            {
                RtsUiStyle.Row(actions);
                var again = MenuUi.Primary("REVANCHA", RestartMatch, "HUD result rematch"); again.style.flexGrow = 1; again.style.flexBasis = 0; actions.Add(again);
                var other = RtsUiStyle.Button("ELEGIR OTRO MAPA", FrontEndController.Open, "HUD result new match"); other.style.minHeight = 52; other.style.flexGrow = 1; other.style.flexBasis = 0;
                other.style.marginLeft = 10; other.style.marginRight = 0; other.style.marginBottom = 0; actions.Add(other);
            }
            else if (!shortScreen) actions.Add(MenuUi.Primary("SEGUIR JUGANDO", ResumeFromMenu, "HUD modal back"));
            if (actions.childCount > 0) panel.Add(actions);
            root.Add(modal); modal.Add(panel);
        }

        static void RestartMatch() => UnityEngine.SceneManagement.SceneManager.LoadScene(FrontEndController.BattlefieldSceneName);

        Button CloseButton()
        {
            var close = RtsUiStyle.Button("", CloseModal, "HUD modal close");
            float size = UiViewport.IsTouchLayout ? UiViewport.MinimumTouchTarget : 36;
            close.style.width = close.style.minWidth = close.style.height = close.style.minHeight = size;
            close.style.paddingLeft = close.style.paddingRight = close.style.paddingTop = close.style.paddingBottom = 0;
            close.style.marginLeft = 8; close.style.marginRight = 0; close.style.marginBottom = 0; close.style.flexShrink = 0;
            close.style.alignItems = Align.Center; close.style.justifyContent = Justify.Center;
            close.tooltip = GameText.Localize("Cerrar (Esc)");
            var icon = new RtsIcon(RtsGlyph.Close); icon.style.width = icon.style.height = size * .5f; close.Add(icon);
            return close;
        }

        VisualElement MenuTabs(bool side)
        {
            bool compact = UiViewport.IsCompact;
            var tabs = new VisualElement { name = "HUD menu tabs" }; tabs.style.flexShrink = 0;
            tabs.style.flexDirection = side ? FlexDirection.Column : FlexDirection.Row;
            if (side) { tabs.style.width = compact ? 142 : 184; tabs.style.marginRight = compact ? 14 : 24; tabs.style.paddingRight = compact ? 10 : 16; tabs.style.borderRightWidth = 1; tabs.style.borderRightColor = MenuUi.Line; }
            else tabs.style.marginBottom = 12;
            foreach (var section in MenuSections)
            {
                int tab = section.tab; bool selected = menuTab == tab;
                var button = RtsUiStyle.Button("", () => { menuTab = tab; confirmingExit = false; BuildRetainedUi(false); }, "HUD menu tab " + section.title);
                MenuUi.Margin(button, 0); MenuUi.Border(button, Color.clear, 0);
                button.style.backgroundColor = selected ? MenuUi.Selected : Color.clear;
                button.style.alignItems = Align.Center;
                var icon = new RtsIcon(section.glyph, side ? 20 : 22) { Active = selected }; button.Add(icon);
                var text = MenuUi.Paragraph(section.title, side ? 14 : 11, selected ? RtsUiStyle.Gold : RtsUiStyle.Text); text.pickingMode = PickingMode.Ignore;
                text.style.whiteSpace = WhiteSpace.NoWrap; button.Add(text);
                if (side)
                {
                    button.style.flexDirection = FlexDirection.Row; button.style.justifyContent = Justify.FlexStart; MenuUi.Padding(button, 10, 0);
                    button.style.minHeight = compact ? UiViewport.MinimumTouchTarget : 46; button.style.flexShrink = 1; button.style.marginBottom = compact ? 2 : 4; icon.style.marginRight = 10;
                    button.style.borderLeftWidth = 3; button.style.borderLeftColor = selected ? RtsUiStyle.Gold : Color.clear;
                }
                else
                {
                    button.style.flexDirection = FlexDirection.Column; button.style.justifyContent = Justify.Center; MenuUi.Padding(button, 0, 4);
                    button.style.flexGrow = 1; button.style.flexBasis = 0; button.style.minWidth = 0; button.style.minHeight = 54;
                    button.style.borderBottomWidth = 3; button.style.borderBottomColor = selected ? RtsUiStyle.Gold : MenuUi.Line;
                }
                tabs.Add(button);
            }
            return tabs;
        }

        void BuildGameSection(VisualElement panel)
        {
            var goal = MenuUi.FieldLabel("OBJETIVO"); panel.Add(goal);
            var progress = MenuUi.Paragraph("", 16, RtsUiStyle.Text); progress.style.unityFontStyleAndWeight = FontStyle.Bold; panel.Add(progress);
            var bar = MenuUi.Bar("Victory progress", out var fill, 12); bar.style.marginTop = 6; bar.style.marginBottom = 6; panel.Add(bar);
            void Refresh()
            {
                int target = Mathf.Max(1, session.VictoryTarget);
                progress.text = GameText.Format("{0} de {1} ciudades", hud.OwnedTowns, target);
                fill.style.width = Length.Percent(Mathf.Clamp01(hud.OwnedTowns / (float)target) * 100);
            }
            Refresh(); liveModal.Add(Refresh);
            panel.Add(MenuUi.Paragraph("Conquista el 60 % de las ciudades. Completa países para recibir refuerzos de sus hogueras."));

            var facts = new VisualElement { name = "HUD menu facts" }; RtsUiStyle.Row(facts); facts.style.marginTop = 14; facts.style.marginBottom = 14;
            facts.style.paddingTop = facts.style.paddingBottom = 10; facts.style.borderTopWidth = facts.style.borderBottomWidth = 1; facts.style.borderTopColor = facts.style.borderBottomColor = MenuUi.Line;
            facts.Add(MenuUi.Fact(RtsGlyph.Ranking, "", "posición", out var rank));
            facts.Add(MenuUi.Fact(RtsGlyph.Sword, "", "unidades", out var units));
            facts.Add(MenuUi.Fact(RtsGlyph.Queue, "", "duración", out var time));
            void Figures()
            {
                int position = 1; for (int i = 1; i < session.PlayerCount; i++) if (hud.PlayerCities[i] > hud.PlayerCities[0]) position++;
                rank.text = position + " / " + session.PlayerCount;
                units.text = hud.PlayerUnits[0].ToString(); time.text = Duration(session.BattleTime);
            }
            Figures(); liveModal.Add(Figures); panel.Add(facts);

            if (confirmingExit) { BuildExitConfirmation(panel); return; }
            var row = SettingsButtons(panel); row.style.marginTop = 0;
            MenuAction(row, "CLASIFICACIÓN", ShowPlayers, "HUD menu ranking");
            MenuAction(row, "DESGLOSE DEL ORO", ShowIncome, "HUD menu income");
            MenuAction(row, "REINICIAR PARTIDA", () => AskExit(true), "HUD menu restart");
            MenuAction(row, "SALIR AL MENÚ PRINCIPAL", () => AskExit(false), "HUD menu new match");
            var seed = MenuUi.Paragraph(GameText.Format("Semilla {0} · {1}", session.Seed, session.LayoutName), 12); seed.style.marginTop = 8; panel.Add(seed);
        }

        static void MenuAction(VisualElement row, string text, System.Action action, string name)
        {
            var button = RtsUiStyle.Button(text, action, name);
            button.style.flexGrow = 1; button.style.flexShrink = 1; button.style.minWidth = 0; button.style.width = Length.Percent(UiViewport.IsPortrait ? 100 : 47);
            button.style.whiteSpace = WhiteSpace.Normal; button.style.fontSize = 13; row.Add(button);
        }

        bool restartAfterExit;
        internal void ReviewExitConfirmation() { OpenMenuSection("game"); AskExit(false); }
        void AskExit(bool restart) { restartAfterExit = restart; confirmingExit = true; BuildRetainedUi(false); }

        // Both exits lose the match, so they ask first, in place and with the safe choice at hand.
        void BuildExitConfirmation(VisualElement panel)
        {
            var box = new VisualElement { name = "HUD exit confirmation" }; MenuUi.Padding(box, 14, 12); MenuUi.Border(box, new Color(.80f, .38f, .28f)); box.style.backgroundColor = new Color(.16f, .07f, .055f);
            var question = MenuUi.Paragraph(restartAfterExit ? "¿Reiniciar la partida desde el principio?" : "¿Salir al menú principal?", 16, RtsUiStyle.Text); question.style.unityFontStyleAndWeight = FontStyle.Bold; box.Add(question);
            box.Add(MenuUi.Paragraph("Esta partida no se guarda y se perderá."));
            var row = SettingsButtons(box); row.style.marginTop = 10;
            row.Add(MenuUi.Danger(restartAfterExit ? "REINICIAR" : "SALIR", restartAfterExit ? RestartMatch : FrontEndController.Open, "HUD exit confirm"));
            row.Add(RtsUiStyle.Button("CANCELAR", () => { confirmingExit = false; BuildRetainedUi(false); }, "HUD exit cancel"));
            panel.Add(box);
        }

        static string Duration(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return total >= 3600 ? $"{total / 3600}:{total / 60 % 60:00}:{total % 60:00}" : $"{total / 60}:{total % 60:00}";
        }

        void BuildSoundSection(VisualElement panel)
        {
            SettingSwitch(panel, "Sonido", () => !Sfx.Muted, on => Sfx.SetMuted(!on), "Audio mute");
            SettingSlider(panel, "Volumen general", Sfx.MasterVolume, Sfx.SetMasterVolume, "Audio master");
            SettingSlider(panel, "Efectos", Sfx.EffectsVolume, Sfx.SetEffectsVolume, "Audio effects");
            SettingSwitch(panel, "Música", () => Music.MusicEnabled, Music.SetMusicEnabled, "Music toggle");
            SettingSlider(panel, "Volumen de la música", Music.MusicVolume, Music.SetMusicVolume, "Music volume");
            AddInfo(panel, "Atajos: F7 efectos · F8 música.");
        }

        void BuildCameraSection(VisualElement panel)
        {
            SettingSlider(panel, "Velocidad de la cámara", Mathf.InverseLerp(.5f, 3f, controller.CameraRig.PanSpeed), value =>
            {
                controller.CameraRig.PanSpeed = Mathf.Lerp(.5f, 3f, value);
                SavePreference(CameraSpeedPreference, controller.CameraRig.PanSpeed);
            }, "Camera speed", value => Mathf.Lerp(.5f, 3f, value).ToString("0.0") + "×");
            SettingSwitch(panel, "Paneo en los bordes", () => controller.EdgePan, on => { controller.EdgePan = on; SavePreference(EdgePanPreference, on ? 1 : 0); }, "Camera edge pan");
            SettingSwitch(panel, "Temblor de cámara", () => GameFeel.ShakeEnabled, GameFeel.SetShakeEnabled, "Camera shake");
            SettingSwitch(panel, "Minimapa", () => showMinimap, on => { if (on != MinimapVisible) ToggleMinimap(); }, "Camera minimap");
            var row = SettingsButtons(panel);
            row.Add(RtsUiStyle.Button("CENTRAR MAPA", controller.CameraRig.FrameMap, "Camera frame map"));
            row.Add(RtsUiStyle.Button("RESTABLECER CÁMARA", controller.CameraRig.ResetView, "Camera reset"));
            // Diagnostics stay out of the main page.
            LiveInfo(panel, () => RuntimeDiagnostics.LatestReport == null ? "Recogiendo muestra de rendimiento…" : GameText.Format("Rendimiento: {0} ms medio · {1} ms máximo · {2} unidades · {3} MB Unity.", RuntimeDiagnostics.LatestAverageMs.ToString("F1"), RuntimeDiagnostics.LatestMaximumMs.ToString("F1"), RuntimeDiagnostics.LatestUnits, (RuntimeDiagnostics.LatestUnityAllocatedBytes / 1048576f).ToString("F0")), liveModal);
        }

        void BuildControlsSection(VisualElement panel)
        {
            AddInfo(panel, "Selección: clic o toque para seleccionar; arrastra un área para seleccionar tropas y edificios.");
            AddInfo(panel, "Órdenes: clic derecho en PC o una acción seguida de toque en tabletas. B/D embarca y desembarca.");
            AddInfo(panel, "Cámara: rueda para zoom, arrastre derecho para mover y botón central para girar. Desliza dos dedos en el touchpad para mover el mapa y pellizca para ampliar. En pantalla táctil, dos dedos mueven y amplían; tres dedos giran.");
            BuildControlsTable(panel);
        }

        void BuildLanguageSection(VisualElement panel)
        {
            var row = SettingsButtons(panel);
            foreach (var option in new[] { (GameLanguage.Spanish, "ESPAÑOL"), (GameLanguage.English, "ENGLISH") })
            {
                var language = option.Item1;
                bool selected = GameText.Language == language;
                // Option names are shown in their own language and never translated.
                var button = RtsUiStyle.Button("", () => { if (GameText.Language != language) { GameText.Toggle(); BuildRetainedUi(false); BuildFeedbackUi(); } }, "Language " + language);
                button.text = option.Item2;
                button.style.minWidth = 150;
                button.style.color = selected ? RtsUiStyle.Gold : RtsUiStyle.Text;
                button.style.borderBottomWidth = selected ? 3 : 1; button.style.borderBottomColor = selected ? RtsUiStyle.Gold : RtsUiStyle.Bronze;
                row.Add(button);
            }
            AddInfo(panel, "La elección se guarda para las próximas partidas.");
        }

        static VisualElement SettingsButtons(VisualElement panel)
        {
            var row = new VisualElement { name = "HUD settings buttons" }; RtsUiStyle.Row(row, true); row.style.marginTop = 6; panel.Add(row);
            return row;
        }

        static VisualElement SettingRow(VisualElement panel, string label)
        {
            var row = new VisualElement { name = "HUD setting " + label }; RtsUiStyle.Row(row);
            row.style.minHeight = UiViewport.IsTouchLayout ? UiViewport.MinimumTouchTarget + 4 : 42; row.style.marginBottom = 4;
            row.style.borderBottomWidth = 1; row.style.borderBottomColor = new Color(.3f, .25f, .15f, .35f);
            var text = RtsUiStyle.Label(label, null, 14); text.style.width = UiViewport.IsCompact ? 120 : 220; text.style.flexShrink = 0;
            text.style.whiteSpace = WhiteSpace.Normal;
            row.Add(text); panel.Add(row);
            return row;
        }

        /// <summary>0–1 setting shown as a percentage unless <paramref name="format"/> says otherwise. Applies live while dragging.</summary>
        static void SettingSlider(VisualElement panel, string label, float value, System.Action<float> apply, string name, System.Func<float, string> format = null)
        {
            var row = SettingRow(panel, label);
            format ??= v => Mathf.RoundToInt(v * 100) + " %";
            var slider = new Slider(0, 1) { name = name, value = Mathf.Clamp01(value), focusable = false };
            slider.AddToClassList("riskai-slider");
            slider.style.flexGrow = 1; slider.style.minWidth = 80; slider.style.marginLeft = 4; slider.style.marginRight = 10;
            var shown = RtsUiStyle.Label(format(slider.value), name + " value", 14); shown.style.width = 56; shown.style.flexShrink = 0;
            shown.style.unityTextAlign = TextAnchor.MiddleRight; shown.style.color = RtsUiStyle.Gold;
            slider.RegisterValueChangedCallback(evt => { apply(evt.newValue); shown.text = format(evt.newValue); });
            row.Add(slider); row.Add(shown);
        }

        /// <summary>On/off pill switch with a textual state; toggles in place without rebuilding the menu.</summary>
        static void SettingSwitch(VisualElement panel, string label, System.Func<bool> get, System.Action<bool> set, string name)
        {
            var row = SettingRow(panel, label);
            var pill = new VisualElement { name = "Switch track", pickingMode = PickingMode.Ignore };
            pill.style.width = 52; pill.style.height = 28; pill.style.flexShrink = 0;
            pill.style.borderTopLeftRadius = pill.style.borderTopRightRadius = pill.style.borderBottomLeftRadius = pill.style.borderBottomRightRadius = 14;
            pill.style.borderTopWidth = pill.style.borderBottomWidth = pill.style.borderLeftWidth = pill.style.borderRightWidth = 1;
            pill.style.borderTopColor = pill.style.borderBottomColor = pill.style.borderLeftColor = pill.style.borderRightColor = RtsUiStyle.Bronze;
            var knob = new VisualElement { pickingMode = PickingMode.Ignore };
            knob.style.position = Position.Absolute; knob.style.top = 3; knob.style.width = knob.style.height = 20;
            knob.style.borderTopLeftRadius = knob.style.borderTopRightRadius = knob.style.borderBottomLeftRadius = knob.style.borderBottomRightRadius = 10;
            pill.Add(knob);
            var state = RtsUiStyle.Label("", null, 13); state.pickingMode = PickingMode.Ignore; state.style.marginLeft = 10;
            System.Action sync = null;
            var button = RtsUiStyle.Button("", () => { set(!get()); sync(); }, name);
            button.style.backgroundColor = Color.clear; button.style.borderTopWidth = button.style.borderBottomWidth = button.style.borderLeftWidth = button.style.borderRightWidth = 0;
            button.style.flexDirection = FlexDirection.Row; button.style.alignItems = Align.Center; button.style.paddingLeft = 4; button.style.marginBottom = 0;
            button.style.minHeight = UiViewport.IsTouchLayout ? UiViewport.MinimumTouchTarget : 36;
            sync = () =>
            {
                bool on = get();
                pill.style.backgroundColor = on ? new Color(.62f, .47f, .2f, 1) : RtsUiStyle.Slate;
                knob.style.left = on ? 28 : 3;
                knob.style.backgroundColor = on ? RtsUiStyle.Gold : RtsUiStyle.Muted;
                state.text = GameText.Localize(on ? "Activado" : "Desactivado");
                state.style.color = on ? RtsUiStyle.Gold : RtsUiStyle.Muted;
            };
            button.Add(pill); button.Add(state); sync();
            row.Add(button);
        }

        void BuildResultHeader(VisualElement panel)
        {
            bool won = session.Winner == 0, compact = UiViewport.IsCompact;
            var head = new VisualElement { name = "HUD modal header" }; head.style.flexShrink = 0; head.style.alignItems = Align.Center; head.style.marginBottom = compact ? 8 : 14;
            if (!compact || UiViewport.IsPortrait)
            {
                var seal = new RtsHeraldicSeal(won ? RtsUiStyle.Gold : new Color(.72f, .36f, .28f), !won); seal.style.width = 58; seal.style.height = 66; seal.style.marginBottom = 8; head.Add(seal);
            }
            var title = RtsUiStyle.Title(won ? "VICTORIA" : "DERROTA", "HUD modal title", compact ? 30 : 44); title.style.unityTextAlign = TextAnchor.MiddleCenter;
            // Letter spacing makes a centred label measure short, and it would break its last letter onto a second line.
            title.style.whiteSpace = WhiteSpace.NoWrap; title.style.alignSelf = Align.Stretch;
            if (!won) title.style.color = new Color(.90f, .50f, .40f); MenuUi.Margin(title, 0); head.Add(title);
            var detail = MenuUi.Paragraph(GameText.Format("{0} controla {1}", VisualFactory.TeamName(session.Winner), MenuUi.MapTitle(MapLayout.Scenario)), 14, RtsUiStyle.Text); detail.style.unityTextAlign = TextAnchor.MiddleCenter; head.Add(detail);
            panel.Add(head);
        }

        void BuildResult(VisualElement panel)
        {
            var facts = new VisualElement { name = "HUD result facts" }; RtsUiStyle.Row(facts); facts.style.marginBottom = 12;
            facts.style.paddingTop = facts.style.paddingBottom = 10; facts.style.borderTopWidth = facts.style.borderBottomWidth = 1; facts.style.borderTopColor = facts.style.borderBottomColor = MenuUi.Line;
            facts.Add(MenuUi.Fact(RtsGlyph.City, hud.OwnedTowns.ToString(), "ciudades"));
            facts.Add(MenuUi.Fact(RtsGlyph.Sword, session.Kills[0].ToString(), "bajas causadas"));
            facts.Add(MenuUi.Fact(RtsGlyph.Queue, Duration(session.BattleTime), "duración"));
            panel.Add(facts);
            panel.Add(MenuUi.FieldLabel("CLASIFICACIÓN"));
            var order = RankedPlayers();
            for (int i = 0; i < order.Count; i++)
            {
                int player = order[i]; var row = new VisualElement { name = "HUD result row " + i }; RtsUiStyle.Row(row);
                MenuUi.Padding(row, 8, 4); if (player == 0) row.style.backgroundColor = MenuUi.Selected;
                var chip = new VisualElement(); chip.style.width = chip.style.height = 12; chip.style.marginRight = 8; chip.style.flexShrink = 0; chip.style.backgroundColor = VisualFactory.TeamColor(player); row.Add(chip);
                var name = MenuUi.Paragraph(GameText.Format("{0}. {1}", i + 1, VisualFactory.TeamName(player)), 13, player == 0 ? RtsUiStyle.Gold : RtsUiStyle.Text); name.style.flexGrow = 1; row.Add(name);
                row.Add(MenuUi.Paragraph(session.IsPlayerEliminated(player) ? GameText.Localize("Eliminado") : GameText.Format("{0} ciudades", hud.PlayerCities[player]), 13));
                panel.Add(row);
            }
        }
    }
}
