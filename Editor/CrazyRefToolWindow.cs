using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace CrazyRefTool
{
    /// <summary>
    /// CrazyRef Tool — Main Editor Window
    /// A clean, professional reference-finder for Unity GameObjects.
    /// Open via: Window → CrazyRef Tool  OR  Right-click GameObject → CrazyRef ⚡ Find References
    /// </summary>
    public class CrazyRefToolWindow : EditorWindow
    {
        // ─── State ───────────────────────────────────────────────────────────
        private GameObject _targetObject;
        private List<CrazyRefResult> _results = new List<CrazyRefResult>();
        private Vector2 _scrollPos;
        private bool _hasScanned = false;
        private bool _isHighlighted = false;
        private string _statusMessage = "";
        private int _selectedTab = 0;
        private double _scanTime = 0;

        // ─── Tab Definitions (expandable — add new tabs here later) ──────────
        private readonly string[] _tabs = new string[]
        {
            "⚡  Inspector Refs",
            // Future: "📦  Prefab Refs",
            // Future: "🗂  Asset Refs",
        };

        // ─── Colours & Styles (computed once per repaint) ────────────────────
        private static class CR
        {
            // Brand accent
            public static readonly Color Accent = new Color(0.18f, 0.78f, 0.56f, 1f);
            public static readonly Color AccentDim = new Color(0.18f, 0.78f, 0.56f, 0.15f);
            public static readonly Color AccentHover = new Color(0.18f, 0.78f, 0.56f, 0.25f);

            // Surfaces
            public static readonly Color BgDeep = new Color(0.12f, 0.12f, 0.13f, 1f);
            public static readonly Color BgCard = new Color(0.17f, 0.17f, 0.19f, 1f);
            public static readonly Color BgCardHover = new Color(0.20f, 0.21f, 0.23f, 1f);
            public static readonly Color BgHeader = new Color(0.14f, 0.14f, 0.16f, 1f);
            public static readonly Color Separator = new Color(0.25f, 0.25f, 0.28f, 1f);

            // Text
            public static readonly Color TextPrimary = new Color(0.92f, 0.93f, 0.95f, 1f);
            public static readonly Color TextSecondary = new Color(0.58f, 0.60f, 0.64f, 1f);
            public static readonly Color TextAccent = new Color(0.18f, 0.78f, 0.56f, 1f);
            public static readonly Color TextWarning = new Color(0.98f, 0.74f, 0.33f, 1f);

            // Status badge
            public static readonly Color BadgeBg = new Color(0.18f, 0.78f, 0.56f, 0.18f);
        }

        // Cached GUIStyles
        private GUIStyle _styleTitle;
        private GUIStyle _styleSubtitle;
        private GUIStyle _styleSectionHeader;
        private GUIStyle _styleCardLabel;
        private GUIStyle _styleCardSub;
        private GUIStyle _styleTag;
        private GUIStyle _styleBadge;
        private GUIStyle _styleTabActive;
        private GUIStyle _styleTabInactive;
        private GUIStyle _styleButton;
        private GUIStyle _styleButtonOutline;
        private GUIStyle _styleEmptyState;
        private bool _stylesInit = false;

        // ─── Window Entry Points ─────────────────────────────────────────────

        [MenuItem("Window/CrazyRef Tool ⚡")]
        public static CrazyRefToolWindow OpenWindow()
        {
            var win = GetWindow<CrazyRefToolWindow>();
            win.titleContent = new GUIContent("CrazyRef ⚡", EditorGUIUtility.IconContent("d_Search Icon").image);
            win.minSize = new Vector2(340f, 480f);
            win.Show();
            return win;
        }

        /// <summary>
        /// Called by context menu — sets the target and scans immediately.
        /// </summary>
        public void RunScanOn(GameObject go)
        {
            _targetObject = go;
            _hasScanned = false;
            _results = new List<CrazyRefResult>();
            _isHighlighted = false;
            CrazyRefHighlighter.ClearHighlights();
            ExecuteScan();
            Repaint();
        }

        // ─── Unity Callbacks ─────────────────────────────────────────────────

        private void OnEnable()
        {
            _stylesInit = false;
        }

        private void OnDisable()
        {
            CrazyRefHighlighter.ClearHighlights();
        }

        private void OnGUI()
        {
            InitStyles();

            // Root background
            EditorGUI.DrawRect(new Rect(0, 0, position.width, position.height), CR.BgDeep);

            DrawHeader();
            DrawTabs();
            DrawTargetSection();
            DrawDivider();
            DrawResultsSection();
        }

        // ─── UI Sections ─────────────────────────────────────────────────────

        private void DrawHeader()
        {
            // Header bar
            var headerRect = new Rect(0, 0, position.width, 56f);
            EditorGUI.DrawRect(headerRect, CR.BgHeader);

            // Accent left bar
            EditorGUI.DrawRect(new Rect(0, 0, 3f, 56f), CR.Accent);

            // Title
            GUI.Label(new Rect(16f, 10f, position.width - 80f, 24f), "CrazyRef Tool", _styleTitle);
            GUI.Label(new Rect(16f, 32f, position.width - 80f, 16f), "Inspector Reference Finder", _styleSubtitle);

            // Version badge top-right
            var badgeRect = new Rect(position.width - 62f, 18f, 52f, 20f);
            EditorGUI.DrawRect(badgeRect, CR.BadgeBg);
            GUI.Label(badgeRect, "v 1.0", _styleBadge);

            // Bottom separator
            EditorGUI.DrawRect(new Rect(0, 55f, position.width, 1f), CR.Separator);
        }

        private void DrawTabs()
        {
            float tabY = 56f;
            EditorGUI.DrawRect(new Rect(0, tabY, position.width, 36f), CR.BgHeader);

            float tabW = position.width / _tabs.Length;
            for (int i = 0; i < _tabs.Length; i++)
            {
                var tabRect = new Rect(i * tabW, tabY, tabW, 36f);
                bool active = _selectedTab == i;

                if (active)
                {
                    EditorGUI.DrawRect(tabRect, CR.AccentDim);
                    EditorGUI.DrawRect(new Rect(tabRect.x, tabRect.yMax - 2f, tabRect.width, 2f), CR.Accent);
                }

                if (GUI.Button(tabRect, _tabs[i], active ? _styleTabActive : _styleTabInactive))
                    _selectedTab = i;
            }

            EditorGUI.DrawRect(new Rect(0, tabY + 36f, position.width, 1f), CR.Separator);
        }

        private void DrawTargetSection()
        {
            float y = 100f;
            GUILayout.Space(100f);

            using (new GUILayout.HorizontalScope())
            {
                GUILayout.Space(14f);
                GUILayout.Label("TARGET OBJECT", _styleSectionHeader, GUILayout.Width(120f));
                GUILayout.FlexibleSpace();
            }

            GUILayout.Space(6f);

            using (new GUILayout.HorizontalScope())
            {
                GUILayout.Space(14f);

                // Object field
                var prev = _targetObject;
                _targetObject = (GameObject)EditorGUILayout.ObjectField(
                    _targetObject, typeof(GameObject), true,
                    GUILayout.Height(28f));

                if (_targetObject != prev)
                {
                    // Object changed — clear previous results
                    ClearAll();
                }

                GUILayout.Space(8f);

                // Find button
                GUI.enabled = _targetObject != null;
                if (GUILayout.Button("Find", _styleButton, GUILayout.Width(64f), GUILayout.Height(28f)))
                    ExecuteScan();
                GUI.enabled = true;

                // Clear button
                GUI.enabled = _hasScanned;
                if (GUILayout.Button("Clear", _styleButtonOutline, GUILayout.Width(54f), GUILayout.Height(28f)))
                    ClearAll();
                GUI.enabled = true;

                GUILayout.Space(14f);
            }

            GUILayout.Space(10f);
        }

        private void DrawDivider()
        {
            EditorGUI.DrawRect(
                new Rect(0, GUILayoutUtility.GetLastRect().yMax, position.width, 1f),
                CR.Separator);
            GUILayout.Space(1f);
        }

        private void DrawResultsSection()
        {
            // Results header row
            using (new GUILayout.HorizontalScope())
            {
                GUILayout.Space(14f);

                if (_hasScanned)
                {
                    string countLabel = _results.Count == 0
                        ? "No references found"
                        : $"{_results.Count} reference{(_results.Count == 1 ? "" : "s")} found";

                    GUILayout.Label("RESULTS", _styleSectionHeader);
                    GUILayout.Space(8f);

                    // Count badge
                    var badgeStyle = new GUIStyle(_styleBadge)
                    {
                        normal = { textColor = _results.Count == 0 ? CR.TextWarning : CR.TextAccent }
                    };
                    GUILayout.Label(countLabel, badgeStyle);
                    GUILayout.FlexibleSpace();

                    // Scan time
                    GUILayout.Label($"{_scanTime:F1}ms", new GUIStyle(_styleSubtitle) { alignment = TextAnchor.MiddleRight });
                    GUILayout.Space(14f);
                }
                else
                {
                    GUILayout.Label("RESULTS", _styleSectionHeader);
                    GUILayout.FlexibleSpace();
                    GUILayout.Space(14f);
                }
            }

            // Highlight toggle button (only visible after scan with results)
            if (_hasScanned && _results.Count > 0)
            {
                GUILayout.Space(6f);
                using (new GUILayout.HorizontalScope())
                {
                    GUILayout.Space(14f);
                    string hlLabel = _isHighlighted
                        ? "◉  Highlighted in Hierarchy  (click to clear)"
                        : "○  Highlight in Hierarchy";

                    var hlStyle = new GUIStyle(_styleButtonOutline);
                    if (_isHighlighted)
                    {
                        hlStyle.normal.textColor = CR.Accent;
                        hlStyle.hover.textColor = CR.Accent;
                    }

                    if (GUILayout.Button(hlLabel, hlStyle, GUILayout.Height(26f)))
                        ToggleHighlight();

                    GUILayout.Space(14f);
                }
                GUILayout.Space(8f);
            }
            else
            {
                GUILayout.Space(8f);
            }

            // Scroll area for result cards
            _scrollPos = GUILayout.BeginScrollView(_scrollPos);

            if (!_hasScanned)
            {
                DrawEmptyState("Select a GameObject above\nand hit  Find  to discover references.", false);
            }
            else if (_results.Count == 0)
            {
                DrawEmptyState($"'{(_targetObject != null ? _targetObject.name : "object")}'\nis not referenced by any inspector field\nin the active scene.", true);
            }
            else
            {
                for (int i = 0; i < _results.Count; i++)
                    DrawResultCard(_results[i], i);
            }

            GUILayout.Space(16f);
            GUILayout.EndScrollView();
        }

        private void DrawResultCard(CrazyRefResult result, int index)
        {
            if (result.OwnerObject == null) return;

            var cardRect = GUILayoutUtility.GetRect(0, 70f, GUILayout.ExpandWidth(true));
            cardRect.x += 14f;
            cardRect.width -= 28f;
            cardRect.y += 4f;
            cardRect.height -= 8f;

            bool hovered = cardRect.Contains(Event.current.mousePosition);

            // Card background
            EditorGUI.DrawRect(cardRect, hovered ? CR.BgCardHover : CR.BgCard);

            // Left accent bar
            EditorGUI.DrawRect(new Rect(cardRect.x, cardRect.y, 3f, cardRect.height), CR.Accent);

            // Index chip
            var chipRect = new Rect(cardRect.x + 10f, cardRect.y + 10f, 22f, 22f);
            EditorGUI.DrawRect(chipRect, CR.AccentDim);
            GUI.Label(chipRect, (index + 1).ToString(), new GUIStyle(_styleBadge) { fontSize = 9 });

            // GameObject name
            var nameRect = new Rect(cardRect.x + 40f, cardRect.y + 8f, cardRect.width - 100f, 20f);
            GUI.Label(nameRect, result.OwnerObject.name, _styleCardLabel);

            // Script tag
            string scriptTag = result.ScriptName;
            var tagSize = _styleTag.CalcSize(new GUIContent(scriptTag));
            var tagRect = new Rect(cardRect.xMax - tagSize.x - 10f, cardRect.y + 9f, tagSize.x + 2f, 18f);
            EditorGUI.DrawRect(tagRect, CR.AccentDim);
            GUI.Label(tagRect, scriptTag, _styleTag);

            // Field row
            var fieldRect = new Rect(cardRect.x + 40f, cardRect.y + 32f, cardRect.width - 50f, 18f);
            GUI.Label(fieldRect, $"<color=#939aa8>Field  </color><color=#18c78f>{result.FieldName}</color>", _styleCardSub);

            // Script row
            var scriptRect = new Rect(cardRect.x + 40f, cardRect.y + 48f, cardRect.width - 50f, 16f);
            GUI.Label(scriptRect, $"<color=#939aa8>Script  </color><color=#939aa8>{result.ScriptName}</color>", _styleCardSub);

            // Click to select / ping
            if (Event.current.type == EventType.MouseDown && cardRect.Contains(Event.current.mousePosition))
            {
                Selection.activeGameObject = result.OwnerObject;
                EditorGUIUtility.PingObject(result.OwnerObject);
                Event.current.Use();
            }

            if (hovered) Repaint();

            GUILayout.Space(0f); // consumed by GetRect above
        }

        private void DrawEmptyState(string message, bool isResult)
        {
            GUILayout.Space(40f);
            using (new GUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                GUILayout.Label(isResult ? "◎" : "⊙", new GUIStyle(_styleEmptyState) { fontSize = 32 });
                GUILayout.FlexibleSpace();
            }
            GUILayout.Space(12f);
            using (new GUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                GUILayout.Label(message, _styleEmptyState, GUILayout.MaxWidth(260f));
                GUILayout.FlexibleSpace();
            }
        }

        // ─── Logic ───────────────────────────────────────────────────────────

        private void ExecuteScan()
        {
            if (_targetObject == null) return;

            var sw = System.Diagnostics.Stopwatch.StartNew();
            _results = CrazyRefScanner.FindReferences(_targetObject);
            sw.Stop();
            _scanTime = sw.Elapsed.TotalMilliseconds;
            _hasScanned = true;
            _isHighlighted = false;
            CrazyRefHighlighter.ClearHighlights();
            _statusMessage = $"Scanned in {_scanTime:F1}ms";
            Repaint();
        }

        private void ToggleHighlight()
        {
            if (_isHighlighted)
            {
                CrazyRefHighlighter.ClearHighlights();
                _isHighlighted = false;
            }
            else
            {
                CrazyRefHighlighter.ActivateHighlights(_results);
                _isHighlighted = true;
            }
            Repaint();
        }

        private void ClearAll()
        {
            _results = new List<CrazyRefResult>();
            _hasScanned = false;
            _isHighlighted = false;
            _statusMessage = "";
            CrazyRefHighlighter.ClearHighlights();
            Repaint();
        }

        // ─── Style Initialisation ─────────────────────────────────────────────

        private void InitStyles()
        {
            if (_stylesInit) return;

            _styleTitle = new GUIStyle(EditorStyles.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                normal = { textColor = CR.TextPrimary }
            };

            _styleSubtitle = new GUIStyle(EditorStyles.label)
            {
                fontSize = 10,
                normal = { textColor = CR.TextSecondary }
            };

            _styleSectionHeader = new GUIStyle(EditorStyles.label)
            {
                fontSize = 9,
                fontStyle = FontStyle.Bold,
                normal = { textColor = CR.TextSecondary }
            };

            _styleCardLabel = new GUIStyle(EditorStyles.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                normal = { textColor = CR.TextPrimary }
            };

            _styleCardSub = new GUIStyle(EditorStyles.label)
            {
                fontSize = 10,
                richText = true,
                normal = { textColor = CR.TextSecondary }
            };

            _styleTag = new GUIStyle(EditorStyles.label)
            {
                fontSize = 9,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = CR.TextAccent }
            };

            _styleBadge = new GUIStyle(EditorStyles.label)
            {
                fontSize = 9,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = CR.TextAccent }
            };

            _styleTabActive = new GUIStyle(EditorStyles.label)
            {
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = CR.Accent }
            };

            _styleTabInactive = new GUIStyle(EditorStyles.label)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = CR.TextSecondary },
                hover = { textColor = CR.TextPrimary }
            };

            _styleButton = new GUIStyle(GUI.skin.button)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.black, background = MakeTex(2, 2, CR.Accent) },
                hover = { textColor = Color.black, background = MakeTex(2, 2, new Color(0.25f, 0.90f, 0.65f, 1f)) },
                active = { textColor = Color.black, background = MakeTex(2, 2, new Color(0.14f, 0.62f, 0.44f, 1f)) },
                border = new RectOffset(4, 4, 4, 4)
            };

            _styleButtonOutline = new GUIStyle(GUI.skin.button)
            {
                fontSize = 10,
                normal = { textColor = CR.TextSecondary, background = MakeTex(2, 2, CR.BgCard) },
                hover = { textColor = CR.TextPrimary, background = MakeTex(2, 2, CR.BgCardHover) },
                active = { textColor = CR.Accent, background = MakeTex(2, 2, CR.AccentDim) },
                border = new RectOffset(4, 4, 4, 4)
            };

            _styleEmptyState = new GUIStyle(EditorStyles.label)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                normal = { textColor = CR.TextSecondary }
            };

            _stylesInit = true;
        }

        /// <summary>Creates a 1x1 solid-color Texture2D for button backgrounds.</summary>
        private static Texture2D MakeTex(int w, int h, Color col)
        {
            var tex = new Texture2D(w, h);
            var pix = new Color[w * h];
            for (int i = 0; i < pix.Length; i++) pix[i] = col;
            tex.SetPixels(pix);
            tex.Apply();
            return tex;
        }
    }
}