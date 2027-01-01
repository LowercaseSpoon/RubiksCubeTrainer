using System;
using System.Collections.Generic;
using RubiksCubeTrainer.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace RubiksCubeTrainer.UI
{
    /// <summary>
    /// Builds the 18 outer-layer move buttons (U/D/R/L/F/B x CW/'/2) plus optional
    /// contextual rows for slice/wide/rotation moves used only when an algorithm needs them.
    /// </summary>
    public sealed class MovePadController
    {
        public readonly VisualElement Root;
        private readonly VisualElement _extraContainer;
        private readonly Dictionary<MoveToken, Button> _buttons = new Dictionary<MoveToken, Button>();
        private MoveToken? _highlightedToken;

        public event Action<MoveToken> OnMovePressed;
        public int OuterButtonCount => MoveDefinitions.Outer18Moves.Length;

        public MovePadController()
        {
            Root = new VisualElement { name = "move-pad" };
            Root.style.flexDirection = FlexDirection.Column;
            Root.style.width = Length.Percent(100);
            Theme.ApplyCard(Root);

            _extraContainer = new VisualElement { name = "move-pad-extras" };
            _extraContainer.style.flexDirection = FlexDirection.Row;
            _extraContainer.style.flexWrap = Wrap.Wrap;
            _extraContainer.style.justifyContent = Justify.Center;
            _extraContainer.style.display = DisplayStyle.None;
            _extraContainer.style.marginBottom = 4f;
            Root.Add(_extraContainer);

            // 3 rows x 6 buttons = 18 outer-layer controls grouped by face.
            MoveBase[][] rows =
            {
                new[] { MoveBase.U, MoveBase.D },
                new[] { MoveBase.R, MoveBase.L },
                new[] { MoveBase.F, MoveBase.B }
            };

            for (int r = 0; r < rows.Length; r++)
            {
                var rowEl = new VisualElement { name = $"move-pad-row-{r}" };
                rowEl.style.flexDirection = FlexDirection.Row;
                rowEl.style.justifyContent = Justify.SpaceBetween;
                rowEl.style.width = Length.Percent(100);

                for (int f = 0; f < rows[r].Length; f++)
                {
                    MoveBase face = rows[r][f];
                    int[] turns = { 1, 3, 2 };
                    foreach (int q in turns)
                    {
                        var tok = new MoveToken(face, q);
                        string notation = tok.ToNotation();
                        Button btn = Theme.CreateButton(notation, $"btn-move-{notation}", Theme.SurfaceButton, 42f);
                        btn.style.flexGrow = 1f;
                        btn.style.flexBasis = 0f;
                        btn.clicked += () => OnMovePressed?.Invoke(tok);
                        _buttons[tok] = btn;
                        rowEl.Add(btn);
                    }
                }

                Root.Add(rowEl);
            }
        }

        public void SetContextualExtras(IReadOnlyCollection<string> extraGroups)
        {
            _extraContainer.Clear();

            // Remove old extra buttons from lookup while preserving outer 18.
            var toRemove = new List<MoveToken>();
            foreach (var kv in _buttons)
            {
                if (MoveDefinitions.GetSpec(kv.Key.Base).Kind != MoveKind.Outer)
                {
                    toRemove.Add(kv.Key);
                }
            }
            for (int i = 0; i < toRemove.Count; i++)
            {
                _buttons.Remove(toRemove[i]);
            }

            if (extraGroups == null || extraGroups.Count == 0)
            {
                _extraContainer.style.display = DisplayStyle.None;
                return;
            }

            var addedBases = new HashSet<MoveBase>();
            foreach (string group in extraGroups)
            {
                MoveBase[] bases = MoveDefinitions.GetButtonsForGroup(group);
                foreach (MoveBase b in bases)
                {
                    if (!addedBases.Add(b)) continue;
                    int[] turns = { 1, 3, 2 };
                    foreach (int q in turns)
                    {
                        var tok = new MoveToken(b, q);
                        string notation = tok.ToNotation();
                        Button btn = Theme.CreateButton(notation, $"btn-move-extra-{notation}", Theme.SurfaceButtonAccent, 38f);
                        btn.style.minWidth = 46f;
                        btn.clicked += () => OnMovePressed?.Invoke(tok);
                        _buttons[tok] = btn;
                        _extraContainer.Add(btn);
                    }
                }
            }

            _extraContainer.style.display = addedBases.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            SetHighlightedMove(_highlightedToken);
        }

        public void SetHighlightedMove(MoveToken? token)
        {
            if (_highlightedToken.HasValue && _buttons.TryGetValue(_highlightedToken.Value, out Button oldBtn))
            {
                bool isExtra = MoveDefinitions.GetSpec(_highlightedToken.Value.Base).Kind != MoveKind.Outer;
                oldBtn.style.backgroundColor = isExtra ? Theme.SurfaceButtonAccent : Theme.SurfaceButton;
                oldBtn.style.color = Theme.TextPrimary;
            }

            _highlightedToken = token;

            if (token.HasValue && _buttons.TryGetValue(token.Value, out Button newBtn))
            {
                newBtn.style.backgroundColor = Theme.SurfaceButtonHighlight;
                newBtn.style.color = Theme.TextDark;
            }
        }
    }
}
