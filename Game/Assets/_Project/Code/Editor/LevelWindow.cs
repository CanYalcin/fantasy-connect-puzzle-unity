using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Game.Core;
using Game.LevelTools;
using Game.Runtime.Levels;
using Game.Runtime.View;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Editor
{
    /// <summary>
    /// Finds, rates, edits and plays levels. It works on a draft, so a level changes only when it is saved. Changes
    /// to the playing order apply at once and can be undone.
    /// </summary>
    public sealed class LevelWindow : EditorWindow
    {
        private const string k_LevelFolder = "Assets/_Project/Content/Levels";
        private const string k_ListPath = "Assets/_Project/Content/Levels.asset";
        private const string k_PalettePath = "Assets/_Project/Content/Stones/Amethyst.asset";
        private const int k_MaxCandidates = 30;
        private const double k_SearchSeconds = 60;
        private const double k_SecondsPerTick = 0.03; // keeps the editor responsive

        private const string k_TurnTool = "Turn piece";
        private const string k_SourceTool = "Make source";
        private const string k_EnergyTool = "Swap sun and moon";
        private const string k_BridgeTool = "Bridge";
        private const string k_EraseTool = "Erase";

        private static readonly string[] s_ShapeNames = { "End", "Sharp curve", "Wide curve", "Straight", "Y", "Fork", "Four-way" };

        private static readonly List<string> s_Difficulties = new List<string> { "Any", "Easy", "Medium", "Whole network", "What-if" };

        /// <summary>A found level. Serializable, so that the list survives a recompile.</summary>
        [Serializable]
        private sealed class Candidate
        {
            public int Columns;
            public int Rows;
            public Cell[] Cells;
            public byte[] SolutionTaps;
            public string Solution;
            public string Summary;
            public float Difficulty;
        }

        [SerializeField] private GeneratorSettings m_Settings = new GeneratorSettings();
        [SerializeField] private int m_WantedTier;
        [SerializeField] private int m_NextSeed;
        [SerializeField] private List<Candidate> m_Candidates = new List<Candidate>();
        [SerializeField] private LevelDraft m_Draft = new LevelDraft();
        [SerializeField] private bool m_ShowSolution;

        private LevelList m_List;
        private readonly List<LevelDefinition> m_Levels = new List<LevelDefinition>();
        private IVisualElementScheduledItem m_Search;
        private double m_SearchTime;
        private int m_Tried;
        private SolveReport m_Report;
        private string m_Problem;

        private LevelBoardField m_BoardField;
        private Button m_FindButton;
        private Label m_SearchLabel;
        private ListView m_CandidateView;
        private Label m_Title;
        private Label m_ReportLabel;
        private Toggle m_SolutionToggle;
        private DropdownField m_Tool;
        private Button m_PlayButton;
        private Button m_SaveButton;
        private Button m_SaveAsNewButton;
        private ListView m_LevelView;

        [MenuItem("Tools/Levels")]
        private static void Open() => GetWindow<LevelWindow>("Levels");

        private void OnEnable() => Undo.undoRedoPerformed += OnUndoRedo;

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= OnUndoRedo;
            m_Search?.Pause();
        }

        private void OnDestroy() => m_Draft.Dispose();

        /// <summary>Levels may have been added, changed or deleted outside this window, for example by Git.</summary>
        private void OnProjectChange() => Refresh();

        private void OnUndoRedo()
        {
            if (m_List != null)
                AssetDatabase.SaveAssetIfDirty(m_List);
            Refresh();
        }

        /// <summary>Called by Unity when the user closes the window and wants to keep the changes.</summary>
        public override void SaveChanges()
        {
            if (m_Problem != null)
            {
                ShowNotification(new GUIContent($"Cannot be saved: {m_Problem}"), 3);
                return;
            }
            if (m_Draft.Source != null)
                Save();
            else
                SaveAsNew();
            base.SaveChanges();
        }

        private void CreateGUI()
        {
            minSize = new Vector2(820, 480);
            m_List = AssetDatabase.LoadAssetAtPath<LevelList>(k_ListPath);
            VisualElement root = rootVisualElement;
            root.style.flexDirection = FlexDirection.Row;
            root.Add(FindPanel());
            m_BoardField = new LevelBoardField(AssetDatabase.LoadAssetAtPath<Palette>(k_PalettePath)) { style = { flexGrow = 1 } };
            m_BoardField.CellClicked += OnCellClicked;
            root.Add(m_BoardField);
            root.Add(LevelPanel());
            Refresh();
        }

        private static VisualElement Panel(float width) =>
            new VisualElement { style = { width = width, flexShrink = 0, paddingLeft = 8, paddingRight = 8, paddingTop = 8, paddingBottom = 8 } };

        private static Label Heading(string text) =>
            new Label(text) { style = { unityFontStyleAndWeight = FontStyle.Bold, marginTop = 8, marginBottom = 4 } };

        private VisualElement FindPanel()
        {
            VisualElement panel = Panel(260);
            panel.Add(Heading("Find levels"));
            panel.Add(Slider("Columns", 1, GeneratorSettings.MaxColumns, m_Settings.Columns, value => m_Settings.Columns = value));
            panel.Add(Slider("Rows", 1, GeneratorSettings.MaxRows, m_Settings.Rows, value => m_Settings.Rows = value));
            panel.Add(Slider("Empty cells", 0, 30, m_Settings.EmptyCells, value => m_Settings.EmptyCells = value));
            var shape = new EnumField("Shape", m_Settings.Shape);
            shape.RegisterValueChangedCallback(change => m_Settings.Shape = (BoardShape)change.newValue);
            panel.Add(shape);
            var energies = new Toggle("Two energies") { value = m_Settings.TwoEnergies };
            energies.RegisterValueChangedCallback(change => m_Settings.TwoEnergies = change.newValue);
            panel.Add(energies);
            panel.Add(Slider("Bridges", 0, 12, m_Settings.Bridges, value => m_Settings.Bridges = value));
            var arms = new List<string> { "None", "2 arms", "3 arms" };
            var symmetry = new DropdownField("Symmetry", arms, m_Settings.Symmetry - 1);
            symmetry.RegisterValueChangedCallback(_ => m_Settings.Symmetry = symmetry.index + 1);
            panel.Add(symmetry);
            var difficulty = new DropdownField("Difficulty", s_Difficulties, m_WantedTier);
            difficulty.RegisterValueChangedCallback(_ => m_WantedTier = difficulty.index);
            panel.Add(difficulty);
            m_FindButton = new Button(ToggleSearch) { text = "Find", style = { height = 28, marginTop = 6 } };
            panel.Add(m_FindButton);
            m_SearchLabel = new Label { style = { whiteSpace = WhiteSpace.Normal, marginTop = 4 } };
            panel.Add(m_SearchLabel);
            panel.Add(Heading("Found, hardest first"));
            m_CandidateView = new ListView(m_Candidates, 20, () => new Label(), (row, i) => ((Label)row).text = m_Candidates[i].Summary)
            {
                style = { flexGrow = 1 }
            };
            m_CandidateView.selectionChanged += _ => ShowCandidate(m_CandidateView.selectedIndex);
            panel.Add(m_CandidateView);
            return panel;
        }

        private static SliderInt Slider(string label, int low, int high, int value, Action<int> changed)
        {
            var slider = new SliderInt(label, low, high) { value = value, showInputField = true };
            slider.labelElement.style.minWidth = 80;
            slider.RegisterValueChangedCallback(change => changed(change.newValue));
            return slider;
        }

        private VisualElement LevelPanel()
        {
            VisualElement panel = Panel(260);
            m_Title = Heading("");
            panel.Add(m_Title);
            m_ReportLabel = new Label { style = { whiteSpace = WhiteSpace.Normal, minHeight = 96 } };
            panel.Add(m_ReportLabel);
            m_SolutionToggle = new Toggle("Show solution") { value = m_ShowSolution };
            m_SolutionToggle.RegisterValueChangedCallback(change =>
            {
                m_ShowSolution = change.newValue;
                Refresh();
            });
            panel.Add(m_SolutionToggle);
            List<string> tools = new[] { k_TurnTool }.Concat(s_ShapeNames).Append(k_BridgeTool).Append(k_SourceTool).Append(k_EnergyTool).Append(k_EraseTool).ToList();
            m_Tool = new DropdownField("Left click", tools, 0);
            panel.Add(m_Tool);
            panel.Add(new Label("Right click fixes a piece in its solution, or frees it.") { style = { whiteSpace = WhiteSpace.Normal, opacity = 0.7f } });
            m_PlayButton = new Button(() => LevelPlayer.Play(m_Draft.Level)) { text = "Play", style = { height = 28, marginTop = 6 } };
            m_SaveButton = new Button(Save);
            m_SaveAsNewButton = new Button(SaveAsNew) { text = "Save as new level" };
            panel.Add(m_PlayButton);
            panel.Add(m_SaveButton);
            panel.Add(m_SaveAsNewButton);
            panel.Add(Heading("Levels in playing order (drag to move)"));
            m_LevelView = new ListView(m_Levels, 20, () => new Label(), (row, i) => ((Label)row).text = $"{i + 1}. {(m_Levels[i] == null ? "missing" : m_Levels[i].name)}")
            {
                reorderable = true,
                style = { flexGrow = 1 }
            };
            m_LevelView.selectionChanged += _ => OpenLevel(m_LevelView.selectedIndex);
            m_LevelView.itemIndexChanged += (_, _) => StoreOrder("Move level");
            panel.Add(m_LevelView);
            panel.Add(new Button(RemoveSelected) { text = "Take out of the list" });
            return panel;
        }

        private void ToggleSearch()
        {
            if (m_Search != null)
            {
                StopSearch($"Stopped after {m_Tried} tries.");
                return;
            }
            string problem = m_Settings.Problem();
            if (problem != null)
            {
                m_SearchLabel.text = problem;
                return;
            }
            m_Candidates.Clear();
            m_CandidateView.ClearSelection();
            m_CandidateView.RefreshItems();
            m_SearchTime = 0;
            m_Tried = 0;
            m_FindButton.text = "Stop";
            m_Search = rootVisualElement.schedule.Execute(SearchStep).Every(0);
        }

        private void StopSearch(string message)
        {
            m_Search?.Pause();
            m_Search = null;
            m_FindButton.text = "Find";
            m_SearchLabel.text = $"{message} Found {m_Candidates.Count}.";
        }

        private void SearchStep()
        {
            string problem = m_Settings.Problem(); // the settings may change while it searches
            if (problem != null)
            {
                StopSearch(problem);
                return;
            }
            var watch = Stopwatch.StartNew();
            while (watch.Elapsed.TotalSeconds < k_SecondsPerTick && m_Candidates.Count < k_MaxCandidates)
            {
                m_Tried++;
                GeneratedLevel level = LevelGenerator.Create(m_Settings, m_NextSeed++);
                if (level == null)
                    continue;
                SolveReport report = Solver.Solve(level.CreateBoard());
                bool isWanted = m_WantedTier == 0 || (int)report.HardestTier == m_WantedTier;
                if (report.Solutions == SolutionCount.One && isWanted && LevelLimits.Check(report) == null)
                    AddCandidate(level, report);
            }
            m_SearchTime += watch.Elapsed.TotalSeconds;
            m_SearchLabel.text = $"{m_Tried} tried, {m_Candidates.Count} found";
            if (m_Candidates.Count >= k_MaxCandidates)
                StopSearch("Done.");
            else if (m_SearchTime > k_SearchSeconds)
                StopSearch($"Nothing new for now after {k_SearchSeconds} seconds. Larger boards have more to offer.");
        }

        private void AddCandidate(GeneratedLevel level, SolveReport report)
        {
            string solution = SolutionOf(level);
            if (m_Candidates.Exists(other => other.Solution == solution))
                return; // the same board, only scrambled differently
            var candidate = new Candidate
            {
                Solution = solution,
                Columns = level.Columns,
                Rows = level.Rows,
                Cells = level.Cells,
                SolutionTaps = level.SolutionTaps,
                Summary = $"{s_Difficulties[(int)report.HardestTier]}, near misses {report.NearMissesPerPiece:0.0}",
                Difficulty = (int)report.HardestTier * 100 + report.NearMissesPerPiece
            };
            int place = m_Candidates.FindIndex(other => other.Difficulty < candidate.Difficulty);
            place = place < 0 ? m_Candidates.Count : place;
            int selected = m_CandidateView.selectedIndex;
            m_Candidates.Insert(place, candidate);
            m_CandidateView.RefreshItems();
            if (selected >= place)
                m_CandidateView.SetSelectionWithoutNotify(new[] { selected + 1 });
        }

        private static string SolutionOf(GeneratedLevel level) =>
            string.Join(",", level.Cells.Select((cell, i) => Hex.Rotate((byte)(cell.Sides | cell.SecondSides), level.SolutionTaps[i])));

        private void ShowCandidate(int index)
        {
            if (index < 0 || index >= m_Candidates.Count)
                return;
            if (!MayDiscardDraft())
            {
                m_CandidateView.ClearSelection();
                return;
            }
            Candidate candidate = m_Candidates[index];
            m_LevelView.ClearSelection();
            m_Draft.Open(candidate.Columns, candidate.Rows, candidate.Cells, candidate.SolutionTaps, "New level");
            Refresh();
        }

        private void OpenLevel(int index)
        {
            if (index < 0 || index >= m_Levels.Count || m_Levels[index] == null || (m_Levels[index] == m_Draft.Source && m_Draft.IsEdited))
                return;
            if (!MayDiscardDraft())
            {
                m_LevelView.ClearSelection();
                return;
            }
            LevelDefinition level = m_Levels[index];
            m_CandidateView.ClearSelection();
            m_Draft.Open(level);
            Refresh();
        }

        private bool MayDiscardDraft() =>
            !m_Draft.IsEdited || EditorUtility.DisplayDialog("Discard your changes?", $"{m_Draft.Level.name} has changes that are not saved.", "Discard", "Keep editing");

        private void OnCellClicked(int cell, int button)
        {
            Cell[] cells = m_Draft.CopyCells();
            if (button == 0)
                cells[cell] = WithTool(cells[cell], m_Tool.value);
            else if (button == 1 && cells[cell].Kind != CellKind.Empty)
                cells[cell] = WithFixToggled(cells[cell], cell);
            else
                return;
            if (button == 0 && m_Tool.value == k_EnergyTool && cells[cell].Kind == CellKind.Source)
                SwapOtherSource(cells, cell);
            if (button == 0 && m_Tool.value == k_SourceTool && cells[cell].Kind == CellKind.Source)
                RemoveOtherSources(cells, cell);
            if (button == 0 && m_Tool.value == k_TurnTool)
                m_SolutionToggle.value = false; // turning changes the start, so show it
            m_Draft.Edit(cells);
            Refresh();
        }

        private static Cell WithTool(Cell cell, string tool)
        {
            switch (tool)
            {
                case k_TurnTool:
                    return Turned(cell, 1);
                case k_EraseTool:
                    return default;
                case k_SourceTool:
                    return cell.Kind == CellKind.Empty ? cell : new Cell { Kind = CellKind.Source, Sides = cell.Sides, Type = OwnType(cell) };
                case k_EnergyTool:
                    if (cell.Type != EnergyType.None)
                        cell.Type = cell.Type == EnergyType.Sun ? EnergyType.Moon : EnergyType.Sun;
                    return cell;
                case k_BridgeTool:
                    return new Cell { Kind = CellKind.Bridge, Sides = 9, SecondSides = 18 };
                default:
                    byte sides = PieceShapes.All[Array.IndexOf(s_ShapeNames, tool)];
                    return cell.Kind == CellKind.Source
                        ? new Cell { Kind = CellKind.Source, Sides = sides, Type = cell.Type }
                        : Piece(sides, OwnType(cell));
            }
        }

        private static EnergyType OwnType(Cell cell) => cell.Type == EnergyType.None ? EnergyType.Sun : cell.Type;

        private static Cell Turned(Cell cell, int steps)
        {
            cell.Sides = Hex.Rotate(cell.Sides, steps);
            cell.SecondSides = Hex.Rotate(cell.SecondSides, steps);
            return cell;
        }

        private static Cell Piece(byte sides, EnergyType type)
        {
            bool isEnd = (sides & (sides - 1)) == 0;
            return new Cell
            {
                Kind = isEnd ? CellKind.Rune : CellKind.Channel,
                Sides = sides,
                Type = isEnd ? type : EnergyType.None
            };
        }

        private Cell WithFixToggled(Cell cell, int index)
        {
            if (!cell.Fixed && m_Report?.Taps != null)
                cell = Turned(cell, m_Report.Taps[index]);
            cell.Fixed = !cell.Fixed;
            return cell;
        }

        /// <summary>One source per energy.</summary>
        private static void RemoveOtherSources(Cell[] cells, int source)
        {
            for (int cell = 0; cell < cells.Length; cell++)
            {
                if (cell != source && cells[cell].Kind == CellKind.Source && cells[cell].Type == cells[source].Type)
                    cells[cell] = Piece(cells[cell].Sides, cells[cell].Type);
            }
        }

        /// <summary>The source whose energy was just taken gets the other one.</summary>
        private static void SwapOtherSource(Cell[] cells, int source)
        {
            for (int cell = 0; cell < cells.Length; cell++)
            {
                if (cell != source && cells[cell].Kind == CellKind.Source && cells[cell].Type == cells[source].Type)
                    cells[cell] = WithTool(cells[cell], k_EnergyTool);
            }
        }

        /// <summary>Rates the draft again and shows everything.</summary>
        private void Refresh()
        {
            if (m_BoardField == null)
                return;
            m_Levels.Clear();
            m_Levels.AddRange(m_List.Levels);
            m_LevelView.RefreshItems();

            bool hasDraft = !m_Draft.IsEmpty;
            m_Report = hasDraft ? Solver.Solve(m_Draft.Level.CreateBoard()) : null;
            m_Problem = hasDraft ? LevelLimits.Check(m_Report) : null;
            if (m_Report?.Taps != null)
                m_Draft.SetSolution(m_Report.Taps);

            m_Title.text = hasDraft ? m_Draft.Level.name + (m_Draft.IsEdited ? " (changed)" : "") : "No level";
            hasUnsavedChanges = m_Draft.IsEdited;
            saveChangesMessage = hasDraft ? $"{m_Draft.Level.name} has changes that are not saved." : "";
            m_ReportLabel.text = hasDraft ? Describe(m_Report, m_Problem) : "Find levels on the left, or open one from the list below.";
            m_PlayButton.SetEnabled(hasDraft);
            m_SaveButton.text = m_Draft.Source == null ? "Save" : $"Save {m_Draft.Source.name}";
            m_SaveButton.SetEnabled(hasDraft && m_Draft.Source != null && m_Problem == null);
            m_SaveAsNewButton.SetEnabled(hasDraft && m_Problem == null);
            m_BoardField.Show(hasDraft ? BoardToShow() : null);
        }

        private Board BoardToShow()
        {
            Board board = m_Draft.Level.CreateBoard();
            if (!m_ShowSolution || m_Report.Taps == null)
                return board;
            for (int cell = 0; cell < board.Count; cell++)
            {
                for (int tap = 0; tap < m_Report.Taps[cell]; tap++)
                    board.Rotate(cell);
            }
            return board;
        }

        private static string Describe(SolveReport report, string problem)
        {
            if (report.Taps == null)
                return $"Not usable: {problem}.";
            string verdict = problem == null ? "Within the limits." : $"Not usable: {problem}.";
            return $"{verdict}\nDifficulty: {s_Difficulties[(int)report.HardestTier]}\nWhole-network steps: {report.NetworkSteps}\n"
                + $"What-ifs: {report.WhatIfSteps}\nNear misses per piece: {report.NearMissesPerPiece:0.0}\n"
                + $"{report.Pieces} pieces, at least {report.Taps.Sum()} taps";
        }

        private void Save()
        {
            m_Draft.Save();
            Refresh();
            ShowNotification(new GUIContent($"{m_Draft.Source.name} saved"), 1);
        }

        private void SaveAsNew()
        {
            var level = CreateInstance<LevelDefinition>();
            AssetDatabase.CreateAsset(level, AssetDatabase.GenerateUniqueAssetPath($"{k_LevelFolder}/Level.asset"));
            m_Draft.SaveAs(level);
            m_Levels.Add(level);
            StoreOrder("Add level");
            Refresh();
            m_LevelView.ScrollToItem(m_Levels.Count - 1);
        }

        private void RemoveSelected()
        {
            int index = m_LevelView.selectedIndex;
            if (index < 0 || index >= m_Levels.Count)
                return;
            m_Levels.RemoveAt(index); // the asset stays, so nothing is lost
            m_LevelView.ClearSelection();
            StoreOrder("Take level out");
            Refresh();
        }

        private void StoreOrder(string action)
        {
            Undo.RecordObject(m_List, action);
            m_List.Set(m_Levels.ToArray());
            AssetDatabase.SaveAssetIfDirty(m_List);
            m_LevelView.RefreshItems();
        }
    }
}
