using System;
using System.Collections.Generic;
using MergeDefence.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace MergeDefence.Gameplay
{
    public sealed class DragInputController : MonoBehaviour
    {
        private const float MapTowerLongPressDuration = 0.42f;

        private static readonly Color MergeHighlightColor = new Color(0.992f, 0.878f, 0.278f, 1f);
        private static readonly Color JokerHighlightColor = new Color(0.753f, 0.518f, 0.988f, 1f);
        private static readonly Color RelocateValidColor = new Color(0.220f, 0.741f, 0.973f, 1f);
        private static readonly Color RelocateInvalidColor = new Color(0.973f, 0.443f, 0.443f, 0.75f);

        private GameManager _game;
        private GridBoardView _boardView;
        private Camera _cam;
        private UI.GameHudController _hud;
        private readonly List<RaycastResult> _uiRaycastResults = new List<RaycastResult>(16);

        private int _dragFromSlot = -1;
        private TowerEntityView _draggedTower;
        private Vector3 _dragStartWorld;
        private bool _movedDuringDrag;
        private float _pressHoldElapsed;
        private bool _longPressTooltipTriggered;
        private int _inspectedSlot = -1;

        public int InspectedSlot => _inspectedSlot;
        public event Action<int> OnInspectedSlotChanged;

        public void Initialize(GameManager game, GridBoardView boardView, Camera cam)
        {
            _game = game;
            _boardView = boardView;
            _cam = cam;
        }

        public void InspectSlot(int slotIndex)
        {
            if (_game == null || _boardView == null) return;
            TowerEntityView view = _game.GetTowerView(slotIndex);
            if (view == null)
            {
                ClearInspection();
                return;
            }

            _inspectedSlot = slotIndex;
            float range = TowerStatsTable.GetRange(
                view.Unit.Type,
                _game.Economy.GetPowerUpLevel(view.Unit.Type),
                _game.Board.IsPrimeSlot(slotIndex));
            _boardView.ShowRange(_boardView.GetSlotWorldPosition(slotIndex), range, GameSpriteCatalog.GetTowerAccentColor(view.Unit.Type));
            OnInspectedSlotChanged?.Invoke(_inspectedSlot);
        }

        public void CancelDrag()
        {
            if (_draggedTower != null)
            {
                _draggedTower.SetDragging(false);
                _draggedTower.transform.position = _boardView.GetSlotWorldPosition(_dragFromSlot);
            }
            _dragFromSlot = -1;
            _draggedTower = null;
            _movedDuringDrag = false;
            _pressHoldElapsed = 0f;
            _longPressTooltipTriggered = false;
            if (_boardView != null)
            {
                _boardView.ClearAllHighlights();
                _boardView.HideRange();
            }
            if (_inspectedSlot != -1)
            {
                _inspectedSlot = -1;
                OnInspectedSlotChanged?.Invoke(-1);
            }
        }

        private void Update()
        {
            if (_game == null || _boardView == null) return;
            if (_game.Phase != GamePhase.Prep && _game.Phase != GamePhase.Combat)
            {
                if (_dragFromSlot >= 0) CancelDrag();
                return;
            }

            if (_game.IsAutoMerging)
            {
                if (_dragFromSlot >= 0) CancelDrag();
                return;
            }

            Pointer pointer = Pointer.current;
            if (pointer == null) return;

            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            Vector2 screenPos = pointer.position.ReadValue();
            Vector3 worldPos = _cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, 0f));
            worldPos.z = 0f;

            if (pointer.press.wasPressedThisFrame)
            {
                if (IsScreenPointOverUi(screenPos))
                {
                    return;
                }

                if (_hud == null) _hud = FindFirstObjectByType<UI.GameHudController>();
                if (_hud != null && (_hud.WasTooltipDismissedThisFrame || _hud.TryDismissPinnedTooltipOnMapTap()))
                {
                    ClearInspection();
                    return;
                }

                if (TryGetSlotAtWorld(worldPos, out int slotIdx))
                {
                    TowerEntityView view = _game.GetTowerView(slotIdx);
                    if (view != null)
                    {
                        BeginDrag(slotIdx, view, worldPos);
                    }
                    else
                    {
                        ClearInspection();
                    }
                }
                else
                {
                    ClearInspection();
                }
            }
            else if (_dragFromSlot >= 0 && pointer.press.isPressed)
            {
                if (_longPressTooltipTriggered)
                {
                    return;
                }

                if (_draggedTower != null)
                {
                    if (!_movedDuringDrag && (worldPos - _dragStartWorld).sqrMagnitude <= 0.03f)
                    {
                        _pressHoldElapsed += Time.unscaledDeltaTime;
                        if (_pressHoldElapsed >= MapTowerLongPressDuration)
                        {
                            _longPressTooltipTriggered = true;
                            _draggedTower.SetDragging(false);
                            _draggedTower.transform.position = _boardView.GetSlotWorldPosition(_dragFromSlot);
                            _boardView.ClearAllHighlights();
                            if (_hud == null) _hud = FindFirstObjectByType<UI.GameHudController>();
                            _hud?.PinTowerTooltip(_draggedTower.Unit.Type);
                            return;
                        }
                    }

                    _draggedTower.transform.position = worldPos;
                    if ((worldPos - _dragStartWorld).sqrMagnitude > 0.03f)
                    {
                        _movedDuringDrag = true;
                    }

                    int previewSlot = _dragFromSlot;
                    Vector3 previewPos = _boardView.GetSlotWorldPosition(_dragFromSlot);
                    if (TryGetSlotAtWorld(worldPos, out int hoverSlot))
                    {
                        DragEvaluation eval = _game.Board.EvaluateDrag(_dragFromSlot, hoverSlot, _game.Phase, _game.Economy);
                        if (eval.IsAllowed)
                        {
                            previewSlot = hoverSlot;
                            previewPos = _boardView.GetSlotWorldPosition(hoverSlot);
                        }
                    }

                    float range = TowerStatsTable.GetRange(
                        _draggedTower.Unit.Type,
                        _game.Economy.GetPowerUpLevel(_draggedTower.Unit.Type),
                        _game.Board.IsPrimeSlot(previewSlot));
                    _boardView.ShowRange(previewPos, range, GameSpriteCatalog.GetTowerAccentColor(_draggedTower.Unit.Type));
                }
            }
            else if (_dragFromSlot >= 0 && pointer.press.wasReleasedThisFrame)
            {
                FinishDrag(worldPos);
            }
        }

        private void BeginDrag(int slotIdx, TowerEntityView view, Vector3 worldPos)
        {
            _dragFromSlot = slotIdx;
            _draggedTower = view;
            _dragStartWorld = worldPos;
            _movedDuringDrag = false;
            _pressHoldElapsed = 0f;
            _longPressTooltipTriggered = false;

            view.SetDragging(true);
            RefreshHighlights();

            float range = TowerStatsTable.GetRange(
                view.Unit.Type,
                _game.Economy.GetPowerUpLevel(view.Unit.Type),
                _game.Board.IsPrimeSlot(slotIdx));
            _boardView.ShowRange(_boardView.GetSlotWorldPosition(slotIdx), range, GameSpriteCatalog.GetTowerAccentColor(view.Unit.Type));
        }

        private void FinishDrag(Vector3 worldPos)
        {
            if (_longPressTooltipTriggered)
            {
                _dragFromSlot = -1;
                _draggedTower = null;
                _movedDuringDrag = false;
                _pressHoldElapsed = 0f;
                _longPressTooltipTriggered = false;
                return;
            }

            int fromSlot = _dragFromSlot;
            TowerEntityView dragged = _draggedTower;
            bool wasMoved = _movedDuringDrag;

            _dragFromSlot = -1;
            _draggedTower = null;
            _movedDuringDrag = false;
            _pressHoldElapsed = 0f;
            _longPressTooltipTriggered = false;
            _boardView.ClearAllHighlights();

            if (dragged != null)
            {
                dragged.SetDragging(false);
            }

            if (!wasMoved)
            {
                if (dragged != null)
                {
                    dragged.transform.position = _boardView.GetSlotWorldPosition(fromSlot);
                }
                if (_inspectedSlot == fromSlot)
                {
                    ClearInspection();
                }
                else
                {
                    InspectSlot(fromSlot);
                }
                return;
            }

            _boardView.HideRange();
            if (_inspectedSlot != -1)
            {
                _inspectedSlot = -1;
                OnInspectedSlotChanged?.Invoke(-1);
            }

            if (TryGetSlotAtWorld(worldPos, out int toSlot) && toSlot != fromSlot)
            {
                if (_game.TryExecuteDrag(fromSlot, toSlot))
                {
                    return;
                }
            }

            // Snap back if invalid drop
            if (dragged != null)
            {
                dragged.transform.position = _boardView.GetSlotWorldPosition(fromSlot);
            }
        }

        private void RefreshHighlights()
        {
            _boardView.ClearAllHighlights();
            for (int i = 0; i < BoardState.SlotCount; i++)
            {
                if (i == _dragFromSlot) continue;
                DragEvaluation eval = _game.Board.EvaluateDrag(_dragFromSlot, i, _game.Phase, _game.Economy);
                switch (eval.Action)
                {
                    case DragActionType.StandardMerge:
                        _boardView.SetSlotHighlight(i, MergeHighlightColor);
                        break;
                    case DragActionType.JokerCopy:
                        _boardView.SetSlotHighlight(i, JokerHighlightColor);
                        break;
                    case DragActionType.RelocateMove:
                    case DragActionType.RelocateSwap:
                        _boardView.SetSlotHighlight(i, eval.CanAfford ? RelocateValidColor : RelocateInvalidColor);
                        break;
                }
            }
        }

        private void ClearInspection()
        {
            if (_inspectedSlot != -1)
            {
                _inspectedSlot = -1;
                OnInspectedSlotChanged?.Invoke(-1);
            }
            _boardView.HideRange();
        }

        private bool IsScreenPointOverUi(Vector2 screenPos)
        {
            if (EventSystem.current == null) return false;
            var eventData = new PointerEventData(EventSystem.current) { position = screenPos };
            _uiRaycastResults.Clear();
            EventSystem.current.RaycastAll(eventData, _uiRaycastResults);
            return _uiRaycastResults.Count > 0;
        }

        private static bool TryGetSlotAtWorld(Vector3 worldPos, out int slotIndex)
        {
            slotIndex = -1;
            if (!GridMapDefinition.TryWorldToCell(worldPos.x, worldPos.y, out GridCoord coord))
            {
                return false;
            }
            slotIndex = GridMapDefinition.GetSlotIndex(coord);
            return slotIndex >= 0;
        }
    }
}
