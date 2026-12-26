using System;
using System.Collections;
using RiskAI.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace RiskAI
{
    /// <summary>Standalone retained setup screen. It does not create a match until StartBattle.</summary>
    public sealed class FrontEndController : MonoBehaviour
    {
        public const string FrontEndSceneName = "FrontEnd";
        public const string BattlefieldSceneName = "LasMarcas";

        ScenarioMap selectedMap;
        BattleSession.StartLayout selectedLayout;
        BattleSession.AiDifficulty selectedDifficulty;
        int selectedPlayers;
        bool playersAdjusted;
        string seedText;
        bool sourceMountains;
        bool loading;
        string validation;
        RtsUiRuntime ui;
        VisualElement content;
        ScrollView scroll;
        VisualElement loadingFill;
        TextField seedField;
        bool lastCompact, lastPortrait, lastShort;
        float lastHeight;
        /// <summary>Phone on its side: no height for a header and a footer around the content.</summary>
        static bool IsShort => UiViewport.LogicalHeight < 520;
        ScenarioMap lastPressedMap;
        double lastScenarioPressAt=double.NegativeInfinity;

        void Awake()
        {
            Application.targetFrameRate = 60;
            selectedMap = BattleSession.MapForNewMatch;
            selectedLayout = BattleSession.LayoutForNewMatch;
            selectedDifficulty = BattleSession.DifficultyForNewMatch;
            selectedPlayers = MapLayout.MaximumPlayersForScenario(selectedMap);
            seedText = BattleSession.SeedForNewMatch.ToString();
            sourceMountains = ImportedLandscapeAugment.Enabled;
        }

        void Start()
        {
            ui = RtsUiRuntime.Attach(gameObject, "Front end", 40);
            Rebuild();
            if (AutomatedLaunchRequested()) StartBattle();
        }

        void Update()
        {
            // A mobile keyboard changes available height, but must not recreate the focused seed field.
            if (SeedFocused) return;
            if (lastCompact != UiViewport.IsCompact || lastPortrait != UiViewport.IsPortrait || lastShort != IsShort || !lastCompact && Mathf.Abs(lastHeight - UiViewport.LogicalHeight) > 1) Rebuild();
            if (loading) return;
            var keys = Keyboard.current; if (keys == null) return;
            if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame) StartBattle();
            else if (keys.rightArrowKey.wasPressedThisFrame) StepMap(1);
            else if (keys.leftArrowKey.wasPressedThisFrame) StepMap(-1);
        }

        bool SeedFocused => seedField?.focusController?.focusedElement is VisualElement focused && (focused == seedField || seedField.Contains(focused));

        void StepMap(int delta)
        {
            int index = Array.IndexOf(Maps, selectedMap);
            SelectMap(Maps[(index + delta + Maps.Length) % Maps.Length]);
        }

        /// <summary>Returns from battlefield help to the standalone configuration scene.</summary>
        public static void Open()
        {
            if (SceneManager.GetActiveScene().name != FrontEndSceneName)
                SceneManager.LoadScene(FrontEndSceneName, LoadSceneMode.Single);
        }

        /// <summary>Applies the selected next-match configuration and loads the battlefield scene.</summary>
        public void StartBattle()
        {
            if (loading) return;
            if (!int.TryParse(seedText, out int seed))
            {
                validation = "Escribe una semilla numérica válida."; showAdvanced = true;
                Rebuild();
                return;
            }
            BattleSession.MapForNewMatch = selectedMap;
            BattleSession.LayoutForNewMatch = selectedLayout;
            BattleSession.DifficultyForNewMatch = selectedDifficulty;
            selectedPlayers = Mathf.Clamp(selectedPlayers, 2, MapLayout.MaximumPlayersForScenario(selectedMap));
            BattleSession.PlayerCountForNewMatch = selectedPlayers;
            BattleSession.SeedForNewMatch = seed;
            BattleSession.ModeForNewMatch = BattleSession.VictoryMode.Conquest;
            ImportedLandscapeAugment.Enabled = sourceMountains;
            BattleSession.CountdownForNewMatch = true;
            foreach(var argument in LaunchArguments.Get())
                if(argument.StartsWith("--riskai-",StringComparison.OrdinalIgnoreCase) &&
                    (argument.IndexOf("capture",StringComparison.OrdinalIgnoreCase)>=0 ||
                     argument.IndexOf("probe",StringComparison.OrdinalIgnoreCase)>=0))
                    BattleSession.CountdownForNewMatch=false;
            StartCoroutine(LoadBattlefield());
        }

        IEnumerator LoadBattlefield()
        {
            loading = true; Rebuild();
            yield return null; // Render feedback before a map or NavMesh is constructed.
            var operation = SceneManager.LoadSceneAsync(BattlefieldSceneName, LoadSceneMode.Single);
            if (operation == null)
            {
                loading = false; validation = "No se encontró la escena de batalla."; Rebuild();
                yield break;
            }
            while (!operation.isDone)
            {
                if (loadingFill != null) loadingFill.style.width = Length.Percent(8 + 92 * Mathf.Clamp01(operation.progress / .9f));
                yield return null;
            }
        }

        static bool AutomatedLaunchRequested()
        {
            bool automated = false;
            foreach (var argument in LaunchArguments.Get())
            {
                if (string.Equals(argument, "--riskai-capture-menu", StringComparison.OrdinalIgnoreCase)) return false;
                if (string.Equals(argument, "--riskai-capture", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(argument, "--riskai-probe", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(argument, "--riskai-play", StringComparison.OrdinalIgnoreCase)) automated = true;
            }
            return automated;
        }

        static readonly ScenarioMap[] Maps = { ScenarioMap.Europe, ScenarioMap.Classic, ScenarioMap.Riverlands, ScenarioMap.NewWorld };

        static string MapDescription(ScenarioMap map) =>
            map == ScenarioMap.Europe ? "El continente completo a escala, con sus puertos, islas y fronteras."
            : map == ScenarioMap.Classic ? "Costa, mesetas y un sur seco. La opción más rápida para aprender."
            : map == ScenarioMap.Riverlands ? "Un gran río con puentes y un archipiélago al norte."
            : "Europa y América separadas por el océano. Partidas largas y mucha flota.";

        static string MapPace(ScenarioMap map) => map == ScenarioMap.Classic ? "Corta" : map == ScenarioMap.Riverlands ? "Media" : map == ScenarioMap.Europe ? "Larga" : "Muy larga";

        void Rebuild()
        {
            if (!ui) return;
            float offset = scroll != null ? scroll.scrollOffset.y : 0;
            scroll = null; loadingFill = null; seedField = null;
            lastCompact = UiViewport.IsCompact; lastPortrait = UiViewport.IsPortrait; lastShort = IsShort; lastHeight = UiViewport.LogicalHeight;
            content = new VisualElement { name = "Front end content" };
            content.style.flexGrow = 1; content.style.backgroundColor = RtsUiStyle.Slate;
            if (loading) BuildLoading(content); else BuildSetup(content);
            ui.SetContent(content);
            if (offset <= 0 || scroll == null) return;
            // A choice rebuilds the screen; the reader stays where they were.
            var restored = scroll;
            restored.contentContainer.RegisterCallbackOnce<GeometryChangedEvent>(_ => restored.scrollOffset = new Vector2(0, offset));
        }

        void BuildLoading(VisualElement root)
        {
            var image = MenuUi.MapImage(selectedMap);
            image.style.position = Position.Absolute; image.style.left = image.style.right = image.style.top = image.style.bottom = 0; image.style.opacity = .5f;
            root.Add(image);
            root.style.justifyContent = Justify.Center; root.style.paddingLeft = root.style.paddingRight = 16;
            var panel = RtsUiStyle.Panel("Loading panel");
            panel.style.width = Length.Percent(100); panel.style.maxWidth = 620; panel.style.alignSelf = Align.Center;
            MenuUi.Padding(panel, UiViewport.IsCompact ? 18 : 28, UiViewport.IsCompact ? 18 : 24);
            var eyebrow = MenuUi.FieldLabel("PREPARANDO LA CONQUISTA"); panel.Add(eyebrow);
            panel.Add(RtsUiStyle.Title(MenuUi.MapTitle(selectedMap), null, UiViewport.IsCompact ? 26 : 34));
            panel.Add(MenuUi.Paragraph(MapLayout.ScenarioDetail(selectedMap) + " · " + GameText.Format("{0} jugadores", selectedPlayers), 14, RtsUiStyle.Text));
            var bar = MenuUi.Bar("Loading progress", out loadingFill, 10); loadingFill.style.width = Length.Percent(8);
            bar.style.marginTop = 14; bar.style.marginBottom = 8; panel.Add(bar);
            panel.Add(MenuUi.Paragraph("Cargando terreno, ciudades y rutas…"));
            panel.Add(MenuUi.Paragraph("Consejo: completa un país pronto. Cada ciudad suya da oro y su hoguera envía refuerzos.", 13, RtsUiStyle.Bronze));
            panel[panel.childCount - 1].style.marginTop = 12;
            root.Add(panel);
        }

        void BuildSetup(VisualElement root)
        {
            bool compact = UiViewport.IsCompact, shortScreen = compact && IsShort;
            MenuUi.Padding(root, compact ? 12 : 32, compact ? 8 : 20);
            var shell = new VisualElement { name = "Campaign setup" };
            shell.style.width = Length.Percent(100); shell.style.maxWidth = 1440; shell.style.alignSelf = Align.Center;
            shell.style.flexGrow = 1; shell.style.flexShrink = 1; shell.style.minHeight = 0;
            shell.Add(BuildHeader(shortScreen));
            // The short header carries the start action, so its error goes right below it.
            if (shortScreen) AddValidation(shell);

            scroll = new ScrollView(ScrollViewMode.Vertical) { name = "Front end scroll" };
            RtsUiStyle.ConfigureScroll(scroll); scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.style.flexGrow = 1; scroll.style.flexShrink = 1; scroll.style.minHeight = 0;
            var body = new VisualElement { name = "War table setup" };
            var maps = new VisualElement { name = "Scenario section" }; maps.style.minWidth = 0;
            var options = new VisualElement { name = "Configuration section" }; options.style.minWidth = 0;
            if (!compact || shortScreen)
            {
                body.style.flexDirection = FlexDirection.Row;
                maps.style.flexGrow = compact ? 1 : 58; options.style.flexGrow = compact ? 1 : 42;
                maps.style.flexBasis = options.style.flexBasis = 0; maps.style.marginRight = compact ? 14 : 24;
            }
            BuildMaps(maps); BuildOptions(options);
            body.Add(maps); body.Add(options);
            // The start action closes the options column on desktop and stays pinned on phones.
            if (!compact) options.Add(BuildStart());
            scroll.Add(body); shell.Add(scroll);
            if (compact && !shortScreen) shell.Add(BuildStart());
            root.Add(shell);
        }

        VisualElement BuildHeader(bool shortScreen)
        {
            bool compact = UiViewport.IsCompact;
            var header = new VisualElement { name = "Front end header" }; RtsUiStyle.Row(header);
            header.style.flexShrink = 0; header.style.paddingBottom = shortScreen ? 6 : compact ? 8 : 14; header.style.marginBottom = shortScreen ? 8 : compact ? 10 : 18;
            header.style.borderBottomWidth = 1; header.style.borderBottomColor = RtsUiStyle.Bronze;
            if (!compact) { var seal = new RtsHeraldicSeal(RtsUiStyle.Gold); seal.style.width = 48; seal.style.height = 54; seal.style.marginRight = 14; header.Add(seal); }
            var words = new VisualElement(); words.style.flexGrow = 1; words.style.flexShrink = 1; words.style.minWidth = 0;
            var eyebrow = RtsUiStyle.Label("SALA DE GUERRA · CONFIGURA TU CAMPAÑA", "Campaign setup eyebrow", compact ? 10 : 12);
            eyebrow.style.color = RtsUiStyle.Bronze; eyebrow.style.letterSpacing = 1.2f; MenuUi.Margin(eyebrow, 0); MenuUi.Padding(eyebrow, 0, 0);
            var title = RtsUiStyle.Title("RIESGUS", "Riesgus title", shortScreen ? 20 : compact ? 26 : 36); MenuUi.Margin(title, 0); MenuUi.Padding(title, 0, 0);
            words.Add(eyebrow); words.Add(title); header.Add(words);
            if (!compact) { var version = MenuUi.Paragraph("v" + Application.version, 12); version.style.marginRight = 14; header.Add(version); }
            var language = MenuUi.Square(GameText.SwitchLabel, () => { GameText.Toggle(); Rebuild(); }, "Switch language");
            language.style.fontSize = 14; language.tooltip = GameText.Localize("Cambiar idioma"); header.Add(language);
            if (shortScreen)
            {
                var start = MenuUi.Primary("COMENZAR", StartBattle, "Start battle"); start.style.minHeight = UiViewport.MinimumTouchTarget;
                start.style.marginLeft = 10; start.style.minWidth = 150; header.Add(start);
            }
            return header;
        }

        void BuildMaps(VisualElement root)
        {
            bool compact = UiViewport.IsCompact;
            root.Add(SectionTitle("Elige tu campo de batalla"));
            root.Add(BuildSelectedMap());
            var grid = new VisualElement { name = "Scenario cards" }; RtsUiStyle.Row(grid, compact); grid.style.alignItems = Align.Stretch;
            grid.style.marginTop = compact ? 8 : 12; grid.style.marginLeft = grid.style.marginRight = -4;
            foreach (var map in Maps) grid.Add(ScenarioCard(map));
            root.Add(grid);
        }

        /// <summary>Large view of the chosen battlefield with the figures that decide a choice.</summary>
        VisualElement BuildSelectedMap()
        {
            bool compact = UiViewport.IsCompact;
            var card = new VisualElement { name = "Selected scenario" }; MenuUi.Border(card, RtsUiStyle.Bronze); card.style.backgroundColor = RtsUiStyle.PanelColor;
            var image = MenuUi.MapImage(selectedMap);
            // Desktop heights that keep the whole setup on one screen.
            image.style.height = compact ? (IsShort ? 96 : 130) : Mathf.Clamp(UiViewport.LogicalHeight - 450, 150, 480);
            card.Add(image);
            var words = new VisualElement(); MenuUi.Padding(words, compact ? 12 : 18, compact ? 8 : 12);
            var title = RtsUiStyle.Title(MenuUi.MapTitle(selectedMap), "Selected scenario title", compact ? 18 : 24); MenuUi.Margin(title, 0); MenuUi.Padding(title, 0, 0); words.Add(title);
            words.Add(MenuUi.Paragraph(MapDescription(selectedMap), compact ? 13 : 14, RtsUiStyle.Text));
            var facts = new VisualElement(); RtsUiStyle.Row(facts); facts.style.marginTop = compact ? 6 : 10;
            var detail = MapLayout.ScenarioDetail(selectedMap).Split(new[] { " · " }, StringSplitOptions.None);
            facts.Add(MenuUi.Fact(RtsGlyph.City, FirstNumber(detail, 0), "ciudades"));
            facts.Add(MenuUi.Fact(RtsGlyph.Shield, FirstNumber(detail, 1), "países"));
            facts.Add(MenuUi.Fact(RtsGlyph.Queue, GameText.Localize(MapPace(selectedMap)), "duración"));
            words.Add(facts); card.Add(words);
            return card;
        }
        static string FirstNumber(string[] parts, int index) => index < parts.Length ? parts[index].Trim().Split(' ')[0] : "—";

        Button ScenarioCard(ScenarioMap map)
        {
            bool chosen = selectedMap == map, compact = UiViewport.IsCompact;
            var button = RtsUiStyle.Button("", () => SelectMap(map), "Map " + map);
            button.RegisterCallback<PointerDownEvent>(evt =>
            {
                // WebGL does not report a reliable clickCount for emulated touch.
                // Keep the gesture at controller level so rebuilding the selected
                // card after the first press cannot lose the second one.
                if(evt.button!=0||loading)return;
                double now=Time.unscaledTimeAsDouble;
                bool repeated=lastPressedMap==map&&now-lastScenarioPressAt<=.55;
                lastPressedMap=map;lastScenarioPressAt=now;
                if(!repeated)return;
                lastScenarioPressAt=double.NegativeInfinity;
                ApplyMapSelection(map);
                StartBattle();
                evt.StopImmediatePropagation();
            },TrickleDown.TrickleDown);
            MenuUi.Margin(button, 4); MenuUi.Padding(button, 0, 0); button.style.overflow = Overflow.Hidden;
            if (compact) button.style.width = new Length(47, LengthUnit.Percent); else button.style.flexBasis = 0;
            button.style.flexGrow = 1; button.style.flexShrink = 1; button.style.minWidth = 0;
            button.style.flexDirection = FlexDirection.Column; button.style.alignItems = Align.Stretch;
            button.style.backgroundColor = chosen ? MenuUi.Selected : RtsUiStyle.Card;
            MenuUi.Border(button, chosen ? RtsUiStyle.Gold : new Color(.42f, .34f, .20f), chosen ? 3 : 1);
            button.tooltip = GameText.Localize("Doble clic para empezar directamente");
            var image = MenuUi.MapImage(map); image.style.height = compact ? 52 : 84; image.style.opacity = chosen ? 1 : .72f; button.Add(image);
            var words = new VisualElement { pickingMode = PickingMode.Ignore }; MenuUi.Padding(words, 8, 6);
            var name = MenuUi.Paragraph(MenuUi.MapTitle(map), 13, chosen ? RtsUiStyle.Gold : RtsUiStyle.Text); name.style.unityFontStyleAndWeight = FontStyle.Bold; name.pickingMode = PickingMode.Ignore;
            var players = MenuUi.Paragraph(GameText.Format("hasta {0} jugadores", MapLayout.MaximumPlayersForScenario(map)), 11); players.pickingMode = PickingMode.Ignore;
            words.Add(name); words.Add(players); button.Add(words);
            return button;
        }

        void BuildOptions(VisualElement root)
        {
            bool compact = UiViewport.IsCompact;
            var heading = SectionTitle("Prepara la expedición"); if (compact && !IsShort) heading.style.marginTop = 14; root.Add(heading);
            var panel = RtsUiStyle.Panel("Match configuration"); MenuUi.Padding(panel, compact ? 14 : 22, compact ? 14 : 18);
            panel.style.flexShrink = 0; root.Add(panel);

            int maximum = MapLayout.MaximumPlayersForScenario(selectedMap);
            var players = Field(panel, GameText.Format("JUGADORES · MÁXIMO {0}", maximum)); RtsUiStyle.Row(players);
            players.Add(MenuUi.Square("−", () => AdjustPlayers(-1), "Fewer players", selectedPlayers > 2));
            var count = RtsUiStyle.Label(selectedPlayers.ToString(), "Player count", 24); count.style.color = RtsUiStyle.Gold; count.style.unityFontStyleAndWeight = FontStyle.Bold; count.style.minWidth = 56; count.style.unityTextAlign = TextAnchor.MiddleCenter; players.Add(count);
            players.Add(MenuUi.Square("+", () => AdjustPlayers(1), "More players", selectedPlayers < maximum));
            var rivals = MenuUi.Paragraph(selectedPlayers == 2 ? GameText.Localize("Tú contra 1 rival") : GameText.Format("Tú contra {0} rivales", selectedPlayers - 1), 14, RtsUiStyle.Text);
            rivals.style.marginLeft = 14; players.Add(rivals);

            var difficulty = Field(panel, "DIFICULTAD DE IA");
            difficulty.Add(MenuUi.Segmented("Difficulty", new[] { "Relajada", "Estándar", "Difícil" }, DifficultyIndex(), index =>
                { selectedDifficulty = Difficulties[index]; Rebuild(); }));
            difficulty.Add(Hint(selectedDifficulty == BattleSession.AiDifficulty.Relaxed ? "Los rivales atacan poco y con grupos pequeños."
                : selectedDifficulty == BattleSession.AiDifficulty.Hard ? "Oleadas coordinadas y presión constante sobre tus fronteras." : "Rivales que se expanden y coordinan sus ataques."));

            var layout = Field(panel, "REPARTO INICIAL");
            layout.Add(MenuUi.Segmented("Layout", new[] { "Al azar", "Por países", "Fijo" }, Array.IndexOf(Layouts, selectedLayout), index =>
                { selectedLayout = Layouts[index]; Rebuild(); }));
            layout.Add(Hint(selectedLayout == BattleSession.StartLayout.RandomCities ? "Las ciudades se reparten sueltas por todo el mapa, como en el Risk."
                : selectedLayout == BattleSession.StartLayout.RandomCountries ? "Cada jugador empieza con países completos en un lugar al azar." : "Siempre las mismas posiciones. Útil para practicar."));

            var advanced = Field(panel, null, true);
            var toggle = RtsUiStyle.Button("", () => { showAdvanced = !showAdvanced; Rebuild(); }, "Advanced options");
            MenuUi.Margin(toggle, 0); toggle.style.flexDirection = FlexDirection.Row; toggle.style.alignItems = Align.Center; toggle.style.backgroundColor = Color.clear; MenuUi.Border(toggle, MenuUi.Line);
            var arrow = new RtsIcon(showAdvanced ? RtsGlyph.ChevronUp : RtsGlyph.ChevronDown, 14); arrow.style.marginRight = 10; toggle.Add(arrow);
            var caption = MenuUi.Paragraph("Opciones avanzadas", 13, RtsUiStyle.Text); caption.pickingMode = PickingMode.Ignore; toggle.Add(caption);
            advanced.Add(toggle);
            if (showAdvanced) BuildAdvanced(panel);
        }

        void BuildAdvanced(VisualElement panel)
        {
            var seed = Field(panel, "SEMILLA", !IsImported(selectedMap)); var row = new VisualElement(); RtsUiStyle.Row(row); seed.Add(row);
            seedField = new TextField { value = seedText, maxLength = 11, name = "Match seed" };
            seedField.style.height = 44; seedField.style.flexGrow = 1; seedField.style.flexShrink = 1; seedField.style.minWidth = 90; seedField.style.marginLeft = 0; seedField.style.marginRight = 8;
            seedField.RegisterValueChangedCallback(change => seedText = change.newValue); row.Add(seedField);
            var fresh = RtsUiStyle.Button("NUEVA SEMILLA", () => { BattleSession.NewSeed(); seedText = BattleSession.SeedForNewMatch.ToString(); validation = null; Rebuild(); }, "New seed");
            MenuUi.Margin(fresh, 0); fresh.style.fontSize = 12; row.Add(fresh);
            seed.Add(Hint("La misma semilla repite el mismo reparto."));
            if (!IsImported(selectedMap)) return;
            var relief = Field(panel, "RELIEVE", true);
            relief.Add(MenuUi.Segmented("Source mountains", new[] { "Original", "Con cordilleras" }, sourceMountains ? 1 : 0, index => { sourceMountains = index == 1; Rebuild(); }));
        }

        VisualElement BuildStart()
        {
            bool compact = UiViewport.IsCompact;
            var footer = new VisualElement { name = "Front end footer" }; footer.style.flexShrink = 0; footer.style.marginTop = compact ? 8 : 16;
            AddValidation(footer);
            var start = MenuUi.Primary("COMENZAR LA CONQUISTA", StartBattle, "Start battle"); if (!compact) { start.style.minHeight = 64; start.style.fontSize = 19; }
            footer.Add(start);
            if (compact) return footer;
            var goal = MenuUi.Paragraph("Conquista el 60 % de las ciudades para ganar. Un país completo da +1 de oro por ciudad y refuerzos.", 13);
            goal.style.marginTop = 12; goal.style.unityTextAlign = TextAnchor.MiddleCenter; footer.Add(goal);
            return footer;
        }

        void AddValidation(VisualElement parent)
        {
            if (string.IsNullOrEmpty(validation)) return;
            var error = MenuUi.Paragraph(validation, 13, new Color(1f, .55f, .42f)); error.name = "Setup error"; error.style.marginBottom = 6; parent.Add(error);
        }

        static readonly BattleSession.AiDifficulty[] Difficulties = { BattleSession.AiDifficulty.Relaxed, BattleSession.AiDifficulty.Standard, BattleSession.AiDifficulty.Hard };
        static readonly BattleSession.StartLayout[] Layouts = { BattleSession.StartLayout.RandomCities, BattleSession.StartLayout.RandomCountries, BattleSession.StartLayout.Fixed };
        bool showAdvanced;
        int DifficultyIndex() => Array.IndexOf(Difficulties, selectedDifficulty);
        static bool IsImported(ScenarioMap map) => map == ScenarioMap.Europe || map == ScenarioMap.NewWorld;

        static VisualElement Field(VisualElement panel, string heading, bool last = false)
        {
            var field = new VisualElement(); field.style.marginBottom = last ? 0 : UiViewport.IsCompact ? 14 : 18;
            if (heading != null) panel.Add(MenuUi.FieldLabel(heading));
            panel.Add(field); return field;
        }

        static Label Hint(string text) { var hint = MenuUi.Paragraph(text, 12); hint.style.marginTop = 6; return hint; }

        static Label SectionTitle(string text)
        {
            // The decorative face nests its capitals at small sizes; headings stay in the text face.
            var title = RtsUiStyle.Label(text, null, UiViewport.IsCompact ? 15 : 18); title.style.color = RtsUiStyle.Gold; title.style.unityFontStyleAndWeight = FontStyle.Bold; MenuUi.Margin(title, 0); MenuUi.Padding(title, 0, 0); title.style.marginBottom = UiViewport.IsCompact ? 8 : 10; return title;
        }

        void SelectMap(ScenarioMap map)
        {
            ApplyMapSelection(map);
            Rebuild();
        }

        void ApplyMapSelection(ScenarioMap map)
        {
            selectedMap = map;
            int maximum = MapLayout.MaximumPlayersForScenario(map);
            selectedPlayers = playersAdjusted ? Mathf.Clamp(selectedPlayers, 2, maximum) : maximum;
        }

        void AdjustPlayers(int delta)
        {
            playersAdjusted = true;
            selectedPlayers = Mathf.Clamp(selectedPlayers + delta, 2, MapLayout.MaximumPlayersForScenario(selectedMap));
            Rebuild();
        }
    }
}
