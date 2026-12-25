using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CartoonRacer
{
    internal enum StickShape
    {
        Pill,
        Cross,
        Round
    }

    /// <summary>
    /// Floating virtual thumbstick that changes shape by vehicle: horizontal pill for cars,
    /// cross with pitch icons for bikes and boats, round with an artificial horizon for planes,
    /// and round with a hull emblem for tanks. Zero per-frame allocations.
    /// </summary>
    internal sealed class ControlStick : MonoBehaviour
    {
        const float PillTravelX = 102f;
        const float CrossTravelY = 52f;
        const float RoundTravel = 70f;
        const float FollowFactor = 1.25f;
        const float EdgeRoomMargin = 8f;
        const float MinEdgeTravelFrac = 0.45f;

        const float IdleAlpha = 0.62f;
        const float FadeInDuration = 0.06f;
        const float CapReturnDuration = 0.08f;
        const float RecenterDelay = 0.25f;
        const float FadeOutDuration = 0.18f;

        const float HapticTriggerThreshold = 0.98f;
        const float HapticResetThreshold = 0.85f;
        const float CrossIconOffsetY = 87f;
        const float CrossIconSize = 38f;
        const float CrossIconLeanThreshold = 0.34f;
        const float HorizonRadius = 102f;
        const float HorizonSoftEdge = 1.5f;
        const float HorizonMaxShift = 26f;

        static readonly Color IdleArrowColor = new Color(1f, 1f, 1f, 0.55f);
        static readonly Color IdleCrossIconColor = new Color(1f, 1f, 1f, 0.92f);
        static readonly Color HorizonTint = new Color(1f, 1f, 1f, 0.40f);
        static readonly Color HullTint = new Color(1f, 1f, 1f, 0.30f);
        static readonly Color EditDashColor = new Color(ControlArt.Amber.r, ControlArt.Amber.g, ControlArt.Amber.b, 0.82f);

        RectTransform _safeArea;
        RectTransform _panelRect;
        RectTransform _stickRt;
        CanvasGroup _group;
        RectTransform _touchZoneRt;
        Image _touchZoneImg;

        // Gates
        Image _gatePill;
        Image _gateCross;
        Image _gateRound;

        // Round interiors (plane horizon / tank hull)
        HorizonDisc _horizon;
        Image _tankHull;

        // Rim glows (pill end and round circle, each built from two filled halves)
        RectTransform _edgePillHost;
        Image _edgePillA;
        Image _edgePillB;
        RectTransform _edgeRoundHost;
        Image _edgeRoundA;
        Image _edgeRoundB;

        // Arrows and cross icons
        Image _arrowLeft;
        Image _arrowRight;
        Image _arrowUp;
        Image _arrowDown;
        Image _crossTopIcon;
        Image _crossBottomIcon;

        // Beam & cap
        Image _beamImg;
        RectTransform _capRt;

        // Editing mode dashed outlines (only created when editing == true)
        RectTransform _editOutlinePill;
        RectTransform _editOutlineRound;

        StickShape _shape = StickShape.Pill;
        VehicleType _vehicle = VehicleType.Car;
        bool _editing;
        bool _leftHanded;
        float _scale = 1f;
        Vector2 _restPos;          // anchoredPosition relative to stick corner anchor
        Vector2 _neutral;          // unclamped thumb landing point in anchor space
        Vector2 _currentCenter;    // clamped drawn gate centre in anchor space

        // Effective directional travels in unscaled units (shrunk when near panel edges)
        float _travelLeft = PillTravelX;
        float _travelRight = PillTravelX;
        float _travelDown = CrossTravelY;
        float _travelUp = CrossTravelY;

        bool _active;
        int _pointerId = int.MinValue;
        int _droppedPointerId = int.MinValue;   // the thumb that held the stick when everything was let go
        Vector2 _value;            // -1..1 logical stick output
        Vector2 _capPos;           // unscaled local cap position
        Vector2 _releaseCapPos;
        float _capReturnElapsed;
        bool _capReturning;
        float _idleTimer;
        float _alpha = IdleAlpha;
        bool _tickedAtMax;
        bool _visualsDirty = true;

        public RectTransform StickRect { get { return _stickRt; } }
        public Vector2 Value { get { return _active ? _value : Vector2.zero; } }
        public bool IsActive { get { return _active; } }

        public Vector2 VisualHalfSize
        {
            get
            {
                switch (_shape)
                {
                    case StickShape.Cross: return new Vector2(165f, 120f);
                    case StickShape.Round: return new Vector2(124f, 124f);
                    default:               return new Vector2(165f, 63f);
                }
            }
        }

        public static ControlStick Create(RectTransform safeArea, bool editing)
        {
            // Touch zone goes first in sibling order so action buttons always win if overlapping.
            var zoneRt = UIFactory.Rect("StickZone", safeArea, Vector2.zero, new Vector2(0.45f, 0.74f),
                new Vector2(-200f, -200f), Vector2.zero);
            var zoneImg = zoneRt.gameObject.AddComponent<Image>();
            zoneImg.color = new Color(1f, 1f, 1f, 0f);
            zoneImg.raycastTarget = !editing;
            zoneImg.canvasRenderer.cullTransparentMesh = false;

            var stickRt = UIFactory.Rect("Stick", safeArea, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            stickRt.pivot = new Vector2(0.5f, 0.5f);
            stickRt.sizeDelta = new Vector2(330f, 240f);

            var stick = stickRt.gameObject.AddComponent<ControlStick>();
            stick.Build(safeArea, stickRt, zoneRt, zoneImg, editing);

            if (!editing)
            {
                var catcher = zoneRt.gameObject.AddComponent<StickTouchCatcher>();
                catcher.Owner = stick;
            }
            else
            {
                // In editing mode the stick rect itself receives drags via ControlPanel's edit handle.
                var hit = stickRt.gameObject.AddComponent<Image>();
                hit.color = new Color(1f, 1f, 1f, 0f);
                hit.raycastTarget = true;
                hit.canvasRenderer.cullTransparentMesh = false;
            }

            return stick;
        }

        void Build(RectTransform safeArea, RectTransform stickRt, RectTransform zoneRt, Image zoneImg, bool editing)
        {
            _safeArea = safeArea;
            _panelRect = safeArea != null ? safeArea.parent as RectTransform : null;
            _stickRt = stickRt;
            _touchZoneRt = zoneRt;
            _touchZoneImg = zoneImg;
            _editing = editing;

            _group = stickRt.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = editing;
            _group.interactable = false;
            _alpha = editing ? 1f : IdleAlpha;
            _group.alpha = _alpha;

            // Gates (built once, toggled by vehicle).
            _gatePill = ControlArt.Image("GatePill", stickRt, "gate_pill", Color.white);
            _gateCross = ControlArt.Image("GateCross", stickRt, "gate_cross", Color.white);
            _gateRound = ControlArt.Image("GateRound", stickRt, "gate_round", Color.white);

            // Plane artificial horizon inside the round gate.
            var horizonRt = UIFactory.Rect("Horizon", stickRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            horizonRt.sizeDelta = new Vector2(HorizonRadius * 2f, HorizonRadius * 2f);
            _horizon = horizonRt.gameObject.AddComponent<HorizonDisc>();
            _horizon.Radius = HorizonRadius;
            _horizon.SoftEdge = HorizonSoftEdge;
            _horizon.color = HorizonTint;

            // Tank hull emblem inside the round gate.
            _tankHull = Glass.Icon("TankHull", stickRt, "hull", 92f, HullTint);

            // Amber rim glow for pill/cross ends (two mirrored filled halves).
            _edgePillHost = UIFactory.Rect("EdgePill", stickRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            _edgePillHost.sizeDelta = Vector2.zero;
            _edgePillA = CreateRadialHalf("A", _edgePillHost, "edge_pill", false);
            _edgePillB = CreateRadialHalf("B", _edgePillHost, "edge_pill", true);

            // Amber rim glow for round gate (two mirrored filled halves).
            _edgeRoundHost = UIFactory.Rect("EdgeRound", stickRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            _edgeRoundHost.sizeDelta = Vector2.zero;
            _edgeRoundA = CreateRadialHalf("A", _edgeRoundHost, "edge_round", false);
            _edgeRoundB = CreateRadialHalf("B", _edgeRoundHost, "edge_round", true);

            // Rim arrows.
            _arrowLeft = Glass.Icon("ArrowLeft", stickRt, "left", 24f, IdleArrowColor);
            _arrowRight = Glass.Icon("ArrowRight", stickRt, "right", 24f, IdleArrowColor);
            _arrowUp = Glass.Icon("ArrowUp", stickRt, "up", 20f, IdleArrowColor);
            _arrowDown = Glass.Icon("ArrowDown", stickRt, "down", 20f, IdleArrowColor);

            // Bike / boat pitch icons on the cross arms.
            _crossTopIcon = Glass.Icon("CrossTop", stickRt, "noseDown", CrossIconSize, IdleCrossIconColor);
            _crossTopIcon.rectTransform.anchoredPosition = new Vector2(0f, CrossIconOffsetY);
            _crossBottomIcon = Glass.Icon("CrossBottom", stickRt, "wheelie", CrossIconSize, IdleCrossIconColor);
            _crossBottomIcon.rectTransform.anchoredPosition = new Vector2(0f, -CrossIconOffsetY);

            // Amber beam from centre to cap.
            _beamImg = ControlArt.Image("Beam", stickRt, "beam", ControlArt.Amber);
            _beamImg.enabled = false;

            // Thumb cap on top.
            Image capImg = ControlArt.Image("Cap", stickRt, "cap", Color.white);
            _capRt = capImg.rectTransform;

            if (editing)
                BuildEditOutlines(stickRt);

            ApplyVehicleVisuals();
        }

        static Image CreateRadialHalf(string name, Transform parent, string sprite, bool clockwise)
        {
            Image img = ControlArt.Image(name, parent, sprite, ControlArt.Amber);
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Radial360;
            img.fillOrigin = (int)Image.Origin360.Right;
            img.fillClockwise = clockwise;
            img.fillAmount = 0f;
            img.enabled = false;
            return img;
        }

        void BuildEditOutlines(RectTransform parent)
        {
            // Dashed outline for round gate (6 short arcs of edge_round).
            _editOutlineRound = UIFactory.Rect("EditOutlineRound", parent, new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _editOutlineRound.sizeDelta = Vector2.zero;
            for (int i = 0; i < 6; i++)
            {
                Image arc = ControlArt.Image("Dash" + i, _editOutlineRound, "edge_round", EditDashColor);
                arc.type = Image.Type.Filled;
                arc.fillMethod = Image.FillMethod.Radial360;
                arc.fillOrigin = (int)Image.Origin360.Right;
                arc.fillClockwise = false;
                arc.fillAmount = 0.09f;
                arc.rectTransform.localEulerAngles = new Vector3(0f, 0f, i * 60f);
            }

            // Dashed outline for pill/cross gate (curved end arcs + top/bottom bar dashes).
            _editOutlinePill = UIFactory.Rect("EditOutlinePill", parent, new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _editOutlinePill.sizeDelta = Vector2.zero;

            AddEndDash(_editOutlinePill, "LeftTop", -102f, 118f);
            AddEndDash(_editOutlinePill, "LeftBot", -102f, 198f);
            AddEndDash(_editOutlinePill, "RightTop", 102f, 18f);
            AddEndDash(_editOutlinePill, "RightBot", 102f, -62f);

            for (int i = -1; i <= 1; i++)
            {
                AddBarDash(_editOutlinePill, "Top" + i, i * 68f, 65f);
                AddBarDash(_editOutlinePill, "Bot" + i, i * 68f, -65f);
            }
        }

        static void AddEndDash(Transform parent, string name, float x, float angleDeg)
        {
            Image arc = ControlArt.Image(name, parent, "edge_pill", EditDashColor);
            arc.type = Image.Type.Filled;
            arc.fillMethod = Image.FillMethod.Radial360;
            arc.fillOrigin = (int)Image.Origin360.Right;
            arc.fillClockwise = false;
            arc.fillAmount = 0.12f;
            arc.rectTransform.anchoredPosition = new Vector2(x, 0f);
            arc.rectTransform.localEulerAngles = new Vector3(0f, 0f, angleDeg);
        }

        static void AddBarDash(Transform parent, string name, float x, float y)
        {
            Image bar = ControlArt.Image(name, parent, "bar", EditDashColor);
            bar.rectTransform.anchoredPosition = new Vector2(x, y);
            bar.rectTransform.sizeDelta = new Vector2(40f, 8f);
        }

        public void SetVehicle(VehicleType vehicle)
        {
            _vehicle = vehicle;
            switch (vehicle)
            {
                case VehicleType.Bike:
                case VehicleType.Boat:
                case VehicleType.Speedboat:
                    _shape = StickShape.Cross;
                    break;
                case VehicleType.Plane:
                case VehicleType.Tank:
                    _shape = StickShape.Round;
                    break;
                default:
                    _shape = StickShape.Pill;
                    break;
            }
            ApplyVehicleVisuals();
            _visualsDirty = true;
            UpdateDynamicVisuals();
        }

        void ApplyVehicleVisuals()
        {
            bool pill = _shape == StickShape.Pill;
            bool cross = _shape == StickShape.Cross;
            bool round = _shape == StickShape.Round;
            bool plane = _vehicle == VehicleType.Plane;
            bool tank = _vehicle == VehicleType.Tank;

            if (_gatePill != null) _gatePill.gameObject.SetActive(pill);
            if (_gateCross != null) _gateCross.gameObject.SetActive(cross);
            if (_gateRound != null) _gateRound.gameObject.SetActive(round);

            if (_horizon != null) _horizon.gameObject.SetActive(plane);
            if (_tankHull != null) _tankHull.gameObject.SetActive(tank);

            if (_arrowLeft != null)
            {
                float ax = round ? -110f : -144f;
                float sz = round ? 18f : 24f;
                _arrowLeft.rectTransform.anchoredPosition = new Vector2(ax, 0f);
                _arrowLeft.rectTransform.sizeDelta = new Vector2(sz, sz);
                _arrowLeft.gameObject.SetActive(true);
            }
            if (_arrowRight != null)
            {
                float ax = round ? 110f : 144f;
                float sz = round ? 18f : 24f;
                _arrowRight.rectTransform.anchoredPosition = new Vector2(ax, 0f);
                _arrowRight.rectTransform.sizeDelta = new Vector2(sz, sz);
                _arrowRight.gameObject.SetActive(true);
            }
            if (_arrowUp != null)
            {
                _arrowUp.rectTransform.anchoredPosition = new Vector2(0f, 110f);
                _arrowUp.rectTransform.sizeDelta = new Vector2(18f, 18f);
                _arrowUp.gameObject.SetActive(round);
            }
            if (_arrowDown != null)
            {
                _arrowDown.rectTransform.anchoredPosition = new Vector2(0f, -110f);
                _arrowDown.rectTransform.sizeDelta = new Vector2(18f, 18f);
                _arrowDown.gameObject.SetActive(round);
            }

            if (_crossTopIcon != null)
            {
                _crossTopIcon.gameObject.SetActive(cross);
                if (cross)
                    _crossTopIcon.sprite = ControlArt.Get(_vehicle == VehicleType.Bike ? "i_noseDown" : "i_bowFlat");
            }
            if (_crossBottomIcon != null)
            {
                _crossBottomIcon.gameObject.SetActive(cross);
                if (cross)
                    _crossBottomIcon.sprite = ControlArt.Get(_vehicle == VehicleType.Bike ? "i_wheelie" : "i_bowUp");
            }

            if (_stickRt != null)
            {
                Vector2 half = VisualHalfSize;
                _stickRt.sizeDelta = half * 2f;
            }

            if (_editOutlineRound != null) _editOutlineRound.gameObject.SetActive(round);
            if (_editOutlinePill != null) _editOutlinePill.gameObject.SetActive(!round);
        }

        public void SetShown(bool shown)
        {
            if (_stickRt != null && _stickRt.gameObject.activeSelf != shown)
                _stickRt.gameObject.SetActive(shown);
            if (_touchZoneRt != null)
            {
                bool zoneActive = shown && !_editing;
                if (_touchZoneRt.gameObject.activeSelf != zoneActive)
                    _touchZoneRt.gameObject.SetActive(zoneActive);
            }
            if (!shown) ReleaseAll();
        }

        public void ApplyLayout(bool leftHanded, Vector2 restPos, float scale)
        {
            if (_active && leftHanded != _leftHanded) ReleaseAll();   // the stick jumps to the other side
            _leftHanded = leftHanded;
            _scale = Mathf.Max(0.25f, scale);
            _restPos = restPos;

            Vector2 anchor = leftHanded ? new Vector2(1f, 0f) : new Vector2(0f, 0f);
            if (_stickRt != null)
            {
                _stickRt.anchorMin = anchor;
                _stickRt.anchorMax = anchor;
                _stickRt.localScale = new Vector3(_scale, _scale, 1f);
            }

            if (!_active)
            {
                _neutral = _restPos;
                _currentCenter = _restPos;
            }
            else
            {
                // The phone was turned round with a thumb on the stick: same thumb, new edges.
                _currentCenter = ClampToSafeArea(_neutral);
                ComputeRoomTravels();
            }
            if (_stickRt != null)
                _stickRt.anchoredPosition = _currentCenter;

            // Touch zone: left 45% (or right 45% when left-handed), lower 74%, up to 200 units past safe area.
            if (_touchZoneRt != null)
            {
                if (leftHanded)
                {
                    _touchZoneRt.anchorMin = new Vector2(0.55f, 0f);
                    _touchZoneRt.anchorMax = new Vector2(1f, 0.74f);
                    _touchZoneRt.offsetMin = new Vector2(0f, -200f);
                    _touchZoneRt.offsetMax = new Vector2(200f, 0f);
                }
                else
                {
                    _touchZoneRt.anchorMin = new Vector2(0f, 0f);
                    _touchZoneRt.anchorMax = new Vector2(0.45f, 0.74f);
                    _touchZoneRt.offsetMin = new Vector2(-200f, -200f);
                    _touchZoneRt.offsetMax = Vector2.zero;
                }
            }
        }

        public void SetHorizon(float bankDeg, float climbNormalized)
        {
            if (_horizon == null || _vehicle != VehicleType.Plane) return;
            _horizon.SetAttitude(bankDeg, Mathf.Clamp(climbNormalized, -1f, 1f) * HorizonMaxShift);
        }

        public void ReleaseAll()
        {
            bool wasActive = _active;
            if (wasActive) _droppedPointerId = _pointerId;
            _active = false;
            _pointerId = int.MinValue;
            _value = Vector2.zero;
            _tickedAtMax = false;
            _capPos = Vector2.zero;
            _capReturning = false;
            _idleTimer = RecenterDelay + 1f;
            _neutral = _restPos;
            _currentCenter = _restPos;
            _alpha = _editing ? 1f : IdleAlpha;

            if (_stickRt != null) _stickRt.anchoredPosition = _currentCenter;
            if (_capRt != null) _capRt.anchoredPosition = Vector2.zero;
            if (_group != null) _group.alpha = _alpha;

            if (wasActive || _visualsDirty)
            {
                _visualsDirty = true;
                UpdateDynamicVisuals();
            }
        }

        internal void HandlePointerDown(PointerEventData eventData)
        {
            if (_editing || _active || _safeArea == null) return;

            Vector2 anchorPos;
            if (!ScreenToAnchorPos(eventData.position, eventData.pressEventCamera, out anchorPos))
                return;

            _active = true;
            _pointerId = eventData.pointerId;
            _droppedPointerId = int.MinValue;
            _value = Vector2.zero;
            _capPos = Vector2.zero;
            _capReturning = false;
            _idleTimer = 0f;
            _tickedAtMax = false;

            // Keep the neutral point exactly where the thumb landed; clamp only the drawn gate.
            _neutral = anchorPos;
            _currentCenter = ClampToSafeArea(_neutral);
            ComputeRoomTravels();
            if (_stickRt != null) _stickRt.anchoredPosition = _currentCenter;
            if (_capRt != null) _capRt.anchoredPosition = Vector2.zero;

            _visualsDirty = true;
            UpdateDynamicVisuals();
        }

        internal void HandleDrag(PointerEventData eventData)
        {
            if (!_active && eventData.pointerId == _droppedPointerId)
            {
                // A system window was in front for a moment and everything was let go, but this thumb
                // never left the glass: it takes the stick up again where it is now.
                HandlePointerDown(eventData);
                return;
            }
            if (_editing || !_active || eventData.pointerId != _pointerId || _safeArea == null) return;

            Vector2 anchorPos;
            if (!ScreenToAnchorPos(eventData.position, eventData.pressEventCamera, out anchorPos))
                return;

            Vector2 localDelta = (anchorPos - _neutral) / _scale;

            if (_shape == StickShape.Pill)
            {
                float maxFollow = PillTravelX * FollowFactor;
                if (Mathf.Abs(localDelta.x) > maxFollow)
                {
                    float pull = (Mathf.Abs(localDelta.x) - maxFollow) * Mathf.Sign(localDelta.x) * _scale;
                    _neutral.x += pull;
                    _currentCenter = ClampToSafeArea(_neutral);
                    ComputeRoomTravels();
                    localDelta = (anchorPos - _neutral) / _scale;
                }

                float travelX = localDelta.x < 0f ? _travelLeft : _travelRight;
                float nx = Mathf.Clamp(localDelta.x / travelX, -1f, 1f);
                _value = new Vector2(nx, 0f);
                _capPos = new Vector2(nx * PillTravelX, 0f);
            }
            else if (_shape == StickShape.Cross)
            {
                float maxFollowX = PillTravelX * FollowFactor;
                float maxFollowY = CrossTravelY * FollowFactor;
                Vector2 shift = Vector2.zero;
                if (Mathf.Abs(localDelta.x) > maxFollowX)
                    shift.x = (Mathf.Abs(localDelta.x) - maxFollowX) * Mathf.Sign(localDelta.x) * _scale;
                if (Mathf.Abs(localDelta.y) > maxFollowY)
                    shift.y = (Mathf.Abs(localDelta.y) - maxFollowY) * Mathf.Sign(localDelta.y) * _scale;

                if (shift.sqrMagnitude > 0.001f)
                {
                    _neutral += shift;
                    _currentCenter = ClampToSafeArea(_neutral);
                    ComputeRoomTravels();
                    localDelta = (anchorPos - _neutral) / _scale;
                }

                float travelX = localDelta.x < 0f ? _travelLeft : _travelRight;
                float travelY = localDelta.y < 0f ? _travelDown : _travelUp;
                float nx = Mathf.Clamp(localDelta.x / travelX, -1f, 1f);
                float ny = Mathf.Clamp(localDelta.y / travelY, -1f, 1f);
                _value = new Vector2(nx, ny);

                // Shown Y shrinks when X is large so the cap stays inside the cross silhouette; value does not.
                float shownY = ny * (1f - 0.45f * Mathf.Abs(nx)) * CrossTravelY;
                _capPos = new Vector2(nx * PillTravelX, shownY);
            }
            else
            {
                float maxFollow = RoundTravel * FollowFactor;
                float len = localDelta.magnitude;
                if (len > maxFollow && len > 0.001f)
                {
                    Vector2 pull = (localDelta / len) * (len - maxFollow) * _scale;
                    _neutral += pull;
                    _currentCenter = ClampToSafeArea(_neutral);
                    ComputeRoomTravels();
                    localDelta = (anchorPos - _neutral) / _scale;
                }

                float travelX = localDelta.x < 0f ? _travelLeft : _travelRight;
                float travelY = localDelta.y < 0f ? _travelDown : _travelUp;
                Vector2 v = new Vector2(localDelta.x / travelX, localDelta.y / travelY);
                if (v.sqrMagnitude > 1f) v.Normalize();
                _value = v;
                _capPos = v * RoundTravel;
            }

            if (_stickRt != null) _stickRt.anchoredPosition = _currentCenter;
            if (_capRt != null) _capRt.anchoredPosition = _capPos;

            // Single light tick when reaching full lock (98%).
            float push = _shape == StickShape.Round
                ? _value.magnitude
                : Mathf.Max(Mathf.Abs(_value.x), Mathf.Abs(_value.y));
            if (push >= HapticTriggerThreshold && !_tickedAtMax)
            {
                _tickedAtMax = true;
                Haptics.Tick();
            }
            else if (push < HapticResetThreshold)
            {
                _tickedAtMax = false;
            }

            _visualsDirty = true;
            UpdateDynamicVisuals();
        }

        internal void HandlePointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _droppedPointerId) _droppedPointerId = int.MinValue;
            if (!_active || eventData.pointerId != _pointerId) return;

            _active = false;
            _pointerId = int.MinValue;
            _value = Vector2.zero;
            _tickedAtMax = false;
            _releaseCapPos = _capPos;
            _capReturnElapsed = 0f;
            _capReturning = _releaseCapPos.sqrMagnitude > 0.01f;
            _idleTimer = 0f;
            _visualsDirty = true;
        }

        /// <summary>Advances unscaled fade, cap return and recentering animations. Zero allocations.</summary>
        public void Step(float dt)
        {
            if (_editing) return;

            bool moved = false;

            if (_active)
            {
                if (_alpha < 1f)
                {
                    _alpha = Mathf.MoveTowards(_alpha, 1f, (1f - IdleAlpha) / FadeInDuration * dt);
                    if (_group != null) _group.alpha = _alpha;
                }
            }
            else
            {
                if (_capReturning)
                {
                    _capReturnElapsed += dt;
                    float t = Mathf.Clamp01(_capReturnElapsed / CapReturnDuration);
                    float ease = 1f - (1f - t) * (1f - t);
                    _capPos = Vector2.Lerp(_releaseCapPos, Vector2.zero, ease);
                    if (_capRt != null) _capRt.anchoredPosition = _capPos;
                    moved = true;

                    if (t >= 1f)
                    {
                        _capPos = Vector2.zero;
                        if (_capRt != null) _capRt.anchoredPosition = Vector2.zero;
                        _capReturning = false;
                    }
                }

                if (_idleTimer < RecenterDelay)
                {
                    _idleTimer += dt;
                }
                else
                {
                    if ((_currentCenter - _restPos).sqrMagnitude > 0.25f)
                    {
                        float k = 1f - Mathf.Exp(-14f * dt);
                        _currentCenter = Vector2.Lerp(_currentCenter, _restPos, k);
                        if ((_currentCenter - _restPos).sqrMagnitude <= 0.25f)
                            _currentCenter = _restPos;
                        if (_stickRt != null) _stickRt.anchoredPosition = _currentCenter;
                    }

                    if (_alpha > IdleAlpha)
                    {
                        _alpha = Mathf.MoveTowards(_alpha, IdleAlpha, (1f - IdleAlpha) / FadeOutDuration * dt);
                        if (_group != null) _group.alpha = _alpha;
                    }
                }
            }

            if (moved || _visualsDirty)
                UpdateDynamicVisuals();
        }

        void UpdateDynamicVisuals()
        {
            _visualsDirty = false;

            float capLen = _capPos.magnitude;

            // Amber beam from centre to cap.
            if (_beamImg != null)
            {
                if (capLen > 4f)
                {
                    _beamImg.enabled = true;
                    RectTransform brt = _beamImg.rectTransform;
                    brt.anchoredPosition = _capPos * 0.5f;
                    brt.sizeDelta = new Vector2(capLen + 4f, 12f);
                    float angle = Mathf.Atan2(_capPos.y, _capPos.x) * Mathf.Rad2Deg;
                    brt.localEulerAngles = new Vector3(0f, 0f, angle);
                    float a = Mathf.Clamp01((capLen - 4f) / 22f);
                    _beamImg.color = new Color(ControlArt.Amber.r, ControlArt.Amber.g, ControlArt.Amber.b, a);
                }
                else
                {
                    _beamImg.enabled = false;
                }
            }

            // Rim glow.
            if (_shape == StickShape.Round)
            {
                SetEdgePair(_edgePillA, _edgePillB, false, 0f, 0f);
                float m = Mathf.Clamp01(capLen / RoundTravel);
                if (m > 0.04f)
                {
                    float angle = Mathf.Atan2(_capPos.y, _capPos.x) * Mathf.Rad2Deg;
                    float halfAngle = 14f + 22f * m;
                    float alpha = Mathf.Clamp01(m / 0.14f);
                    if (_edgeRoundHost != null)
                        _edgeRoundHost.localEulerAngles = new Vector3(0f, 0f, angle);
                    SetEdgePair(_edgeRoundA, _edgeRoundB, true, halfAngle / 360f, alpha);
                }
                else
                {
                    SetEdgePair(_edgeRoundA, _edgeRoundB, false, 0f, 0f);
                }
            }
            else
            {
                SetEdgePair(_edgeRoundA, _edgeRoundB, false, 0f, 0f);
                float ax = Mathf.Clamp01(Mathf.Abs(_capPos.x) / PillTravelX);
                if (ax > 0.04f)
                {
                    bool right = _capPos.x > 0f;
                    float halfAngle = 20f + 66f * ax;
                    float alpha = Mathf.Clamp01(ax / 0.14f);
                    if (_edgePillHost != null)
                    {
                        _edgePillHost.anchoredPosition = new Vector2(right ? PillTravelX : -PillTravelX, 0f);
                        _edgePillHost.localEulerAngles = new Vector3(0f, 0f, right ? 0f : 180f);
                    }
                    SetEdgePair(_edgePillA, _edgePillB, true, halfAngle / 360f, alpha);
                }
                else
                {
                    SetEdgePair(_edgePillA, _edgePillB, false, 0f, 0f);
                }
            }

            // Arrows turn amber on the pushed side.
            float vx = _active ? _value.x : (_capPos.x / PillTravelX);
            float vy = _active ? _value.y : (_capPos.y / (_shape == StickShape.Round ? RoundTravel : CrossTravelY));

            if (_arrowLeft != null) _arrowLeft.color = vx < -0.15f ? ControlArt.Amber : IdleArrowColor;
            if (_arrowRight != null) _arrowRight.color = vx > 0.15f ? ControlArt.Amber : IdleArrowColor;
            if (_shape == StickShape.Round)
            {
                if (_arrowUp != null) _arrowUp.color = vy > 0.15f ? ControlArt.Amber : IdleArrowColor;
                if (_arrowDown != null) _arrowDown.color = vy < -0.15f ? ControlArt.Amber : IdleArrowColor;
            }
            else if (_shape == StickShape.Cross)
            {
                if (_crossTopIcon != null)
                    _crossTopIcon.color = vy > CrossIconLeanThreshold ? ControlArt.Amber : IdleCrossIconColor;
                if (_crossBottomIcon != null)
                    _crossBottomIcon.color = vy < -CrossIconLeanThreshold ? ControlArt.Amber : IdleCrossIconColor;
            }
        }

        static void SetEdgePair(Image a, Image b, bool active, float fill, float alpha)
        {
            if (a != null)
            {
                a.enabled = active;
                if (active)
                {
                    a.fillAmount = fill;
                    a.color = new Color(ControlArt.Amber.r, ControlArt.Amber.g, ControlArt.Amber.b, alpha);
                }
            }
            if (b != null)
            {
                b.enabled = active;
                if (active)
                {
                    b.fillAmount = fill;
                    b.color = new Color(ControlArt.Amber.r, ControlArt.Amber.g, ControlArt.Amber.b, alpha);
                }
            }
        }

        bool ScreenToAnchorPos(Vector2 screenPos, Camera cam, out Vector2 anchorPos)
        {
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_safeArea, screenPos, cam, out local))
            {
                anchorPos = Vector2.zero;
                return false;
            }

            Rect r = _safeArea.rect;
            float originX = _leftHanded ? r.xMax : r.xMin;
            float originY = r.yMin;
            anchorPos = new Vector2(local.x - originX, local.y - originY);
            return true;
        }

        Vector2 ClampToSafeArea(Vector2 anchorPos)
        {
            if (_safeArea == null) return anchorPos;
            Rect r = _safeArea.rect;
            if (r.width <= 1f || r.height <= 1f) return anchorPos;

            Vector2 half = VisualHalfSize * _scale;
            float originX = _leftHanded ? r.xMax : r.xMin;
            float originY = r.yMin;

            float localX = originX + anchorPos.x;
            float localY = originY + anchorPos.y;

            float minX = r.xMin + half.x;
            float maxX = r.xMax - half.x;
            float minY = r.yMin + half.y;
            float maxY = r.yMax - half.y;

            localX = minX <= maxX ? Mathf.Clamp(localX, minX, maxX) : (minX + maxX) * 0.5f;
            localY = minY <= maxY ? Mathf.Clamp(localY, minY, maxY) : (minY + maxY) * 0.5f;

            return new Vector2(localX - originX, localY - originY);
        }

        void ComputeRoomTravels()
        {
            float fullX = _shape == StickShape.Round ? RoundTravel : PillTravelX;
            float fullY = _shape == StickShape.Round ? RoundTravel : CrossTravelY;

            if (_safeArea == null)
            {
                _travelLeft = fullX;
                _travelRight = fullX;
                _travelDown = fullY;
                _travelUp = fullY;
                return;
            }

            if (_panelRect == null)
                _panelRect = _safeArea.parent as RectTransform;

            Rect pr = _panelRect != null ? _panelRect.rect : default(Rect);
            if (_panelRect == null || pr.width <= 1f || pr.height <= 1f)
            {
                _travelLeft = fullX;
                _travelRight = fullX;
                _travelDown = fullY;
                _travelUp = fullY;
                return;
            }

            Rect sr = _safeArea.rect;
            float originX = _leftHanded ? sr.xMax : sr.xMin;
            float originY = sr.yMin;
            Vector3 world = _safeArea.TransformPoint(new Vector3(originX + _neutral.x, originY + _neutral.y, 0f));
            Vector3 inPanel = _panelRect.InverseTransformPoint(world);

            float invScale = 1f / Mathf.Max(0.25f, _scale);
            _travelLeft  = ClampSideTravel((inPanel.x - pr.xMin) * invScale - EdgeRoomMargin, fullX);
            _travelRight = ClampSideTravel((pr.xMax - inPanel.x) * invScale - EdgeRoomMargin, fullX);
            _travelDown  = ClampSideTravel((inPanel.y - pr.yMin) * invScale - EdgeRoomMargin, fullY);
            _travelUp    = ClampSideTravel((pr.yMax - inPanel.y) * invScale - EdgeRoomMargin, fullY);
        }

        static float ClampSideTravel(float room, float full)
        {
            return Mathf.Clamp(room, full * MinEdgeTravelFrac, full);
        }

        /// <summary>
        /// Test hook: screen position where a thumb must be placed for <paramref name="value"/>
        /// relative to the stick's resting place.
        /// </summary>
        public Vector2 GetScreenPosition(Vector2 value, Camera cam)
        {
            if (_safeArea == null) return Vector2.zero;

            Vector2 localOffset;
            if (_shape == StickShape.Pill)
            {
                localOffset = new Vector2(Mathf.Clamp(value.x, -1f, 1f) * PillTravelX, 0f);
            }
            else if (_shape == StickShape.Cross)
            {
                localOffset = new Vector2(
                    Mathf.Clamp(value.x, -1f, 1f) * PillTravelX,
                    Mathf.Clamp(value.y, -1f, 1f) * CrossTravelY);
            }
            else
            {
                Vector2 v = value.sqrMagnitude > 1f ? value.normalized : value;
                localOffset = v * RoundTravel;
            }

            Rect r = _safeArea.rect;
            float originX = _leftHanded ? r.xMax : r.xMin;
            float originY = r.yMin;
            Vector2 localInSafe = new Vector2(originX, originY) + _restPos + localOffset * _scale;
            Vector3 world = _safeArea.TransformPoint(new Vector3(localInSafe.x, localInSafe.y, 0f));
            return RectTransformUtility.WorldToScreenPoint(cam, world);
        }
    }

    /// <summary>Forwards immediate touch events from the stick's touch zone to <see cref="ControlStick"/>.</summary>
    internal sealed class StickTouchCatcher : MonoBehaviour,
        IInitializePotentialDragHandler, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public ControlStick Owner;

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.useDragThreshold = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (Owner != null) Owner.HandlePointerDown(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (Owner != null) Owner.HandleDrag(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (Owner != null) Owner.HandlePointerUp(eventData);
        }
    }
}
