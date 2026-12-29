using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CartoonRacer
{
    /// <summary>
    /// Dark-glass circular control button supporting normal hold/press actions, sliding finger
    /// handover across sibling buttons, Boost meter ring & breathing, and the Tank Fire aiming pad.
    /// Zero per-frame allocations.
    /// </summary>
    internal sealed class ControlButton : MonoBehaviour,
        IInitializePotentialDragHandler, IPointerDownHandler, IDragHandler, IPointerUpHandler,
        ICanvasRaycastFilter
    {
        const float TouchExtraRadius = 16f;
        internal const float PressScale = 0.94f;
        const float ReleaseAnimDuration = 0.12f;

        const float BigBaseNativeRadius = 78f;
        const float SmallBaseNativeRadius = 49f;
        const float BoostRingNativeRadius = 55f;
        const float FirePadNativeRadius = 124f;
        const float FirePadVisibleRadius = 116f;
        const float FireRingNativeRadius = 78f;

        const float FireHoldThresholdSec = 0.35f;
        const float FireAimDragThreshold = 14f;
        const float FireAimMaxTravel = 34f;
        const float FireAimLingerSec = 0.70f;

        static readonly Color EditDashColor = new Color(ControlArt.Amber.r, ControlArt.Amber.g, ControlArt.Amber.b, 0.82f);

        ControlPanel _panel;
        RectTransform _rt;
        RectTransform _visualRt;
        CanvasGroup _visualGroup;
        Image _hitImg;

        // Standard button layers
        Image _glowImg;
        Image _baseImg;
        Image _tintImg;
        Image _fillImg;
        Image _smileImg;
        Image _iconImg;
        Text _captionLabel;

        // Boost ring layers
        Image _meterTrack;
        Image _meterFill;

        // Fire pad layers
        Image _firePadBase;
        RectTransform _fireAimRimHost;
        Image _fireAimRimA;
        Image _fireAimRimB;
        Image _fireReloadRing;

        // Editing dashed outline
        RectTransform _editOutline;

        bool _editing;
        bool _isBoost;
        bool _isFirePad;
        bool _slideable = true;
        float _buttonRadius = 49f;
        float _outerRadius = 49f;
        float _touchRadius = 65f;
        Color _accent = ControlArt.Blue;

        // Press & highlight state
        bool _held;
        int _pressPointerId = int.MinValue;
        float _pressBlend;
        float _driftGlow;
        bool _driftGlowTarget;
        bool _wasBreathing;

        // Boost meter state
        float _boostFill;
        bool _boostReady;
        bool _boosting;
        bool _recharging;

        // Tank Fire pad state
        int _firePointerId = int.MinValue;
        bool _fireHeld;
        bool _fireAiming;
        bool _fireShotQueued;
        bool _fireHasAim;
        float _fireAimAngle;
        float _fireHoldElapsed;
        float _fireAimLingerTimer;
        Vector2 _fireDownLocal;
        Vector2 _fireAimOffset;
        float _reloadFrac = 1f;
        bool _reloadReady = true;

        public Action OnPressed;

        public RectTransform Rect { get { return _rt; } }
        public bool Held { get { return _held; } }
        public float PressBlend { get { return _pressBlend; } }
        public bool IsFirePad { get { return _isFirePad; } }
        public bool Slideable { get { return _slideable && !_isFirePad && !_editing && gameObject.activeInHierarchy; } }
        public float OuterRadius { get { return _outerRadius; } }

        public static ControlButton Create(ControlPanel panel, RectTransform parent, string name,
                                           float radius, Color accent, string icon, string caption,
                                           bool editing, bool isBoost = false, bool isFirePad = false,
                                           bool touchOnly = false)
        {
            var rt = UIFactory.Rect(name, parent, new Vector2(1f, 0f), new Vector2(1f, 0f),
                Vector2.zero, Vector2.zero);
            rt.pivot = new Vector2(0.5f, 0.5f);

            var btn = rt.gameObject.AddComponent<ControlButton>();
            btn.Build(panel, rt, radius, accent, icon, caption, editing, isBoost, isFirePad);
            if (touchOnly) btn._visualRt.gameObject.SetActive(false);   // somebody else draws it
            return btn;
        }

        void Build(ControlPanel panel, RectTransform rt, float radius, Color accent, string icon,
                   string caption, bool editing, bool isBoost, bool isFirePad)
        {
            _panel = panel;
            _rt = rt;
            _editing = editing;
            _isBoost = isBoost;
            _isFirePad = isFirePad;
            _slideable = !isFirePad;
            _accent = accent;

            _hitImg = rt.gameObject.AddComponent<Image>();
            _hitImg.color = new Color(1f, 1f, 1f, 0f);
            _hitImg.raycastTarget = true;
            _hitImg.canvasRenderer.cullTransparentMesh = false;

            // Fire pad outer ring sits stationary behind the moving inner Fire button.
            if (isFirePad)
            {
                float padScale = FirePadVisibleRadius / FirePadNativeRadius;
                _firePadBase = ControlArt.Image("PadBase", rt, "gate_round", Color.white);
                _firePadBase.rectTransform.sizeDelta = ControlArt.Size("gate_round") * padScale;

                _fireAimRimHost = UIFactory.Rect("AimRim", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, Vector2.zero);
                _fireAimRimHost.sizeDelta = Vector2.zero;
                _fireAimRimA = CreateAimHalf("A", _fireAimRimHost, padScale, false);
                _fireAimRimB = CreateAimHalf("B", _fireAimRimHost, padScale, true);
            }

            // Moving/scaling visual container.
            _visualRt = UIFactory.Rect("Visual", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            _visualRt.pivot = new Vector2(0.5f, 0.5f);
            _visualRt.sizeDelta = Vector2.zero;

            if (isFirePad)
            {
                _visualGroup = _visualRt.gameObject.AddComponent<CanvasGroup>();
                _visualGroup.blocksRaycasts = false;
                _visualGroup.interactable = false;
            }

            // Boost radial meter around the Boost button.
            if (isBoost)
            {
                _meterTrack = ControlArt.Image("MeterTrack", _visualRt, "meter_track", Color.white);
                _meterFill = ControlArt.Image("MeterFill", _visualRt, "meter_fill", accent);
                _meterFill.type = Image.Type.Filled;
                _meterFill.fillMethod = Image.FillMethod.Radial360;
                _meterFill.fillOrigin = (int)Image.Origin360.Top;
                _meterFill.fillClockwise = true;
                _meterFill.fillAmount = 0f;
            }

            _glowImg = ControlArt.Image("Glow", _visualRt, "glow", new Color(accent.r, accent.g, accent.b, 0f));
            _baseImg = ControlArt.Image("Base", _visualRt, "btn_small", Color.white);
            _tintImg = ControlArt.Image("Tint", _visualRt, "tint", new Color(accent.r, accent.g, accent.b, 0.28f));
            _fillImg = ControlArt.Image("Fill", _visualRt, "fill", new Color(accent.r, accent.g, accent.b, 0f));
            _smileImg = ControlArt.Image("Smile", _visualRt, "smile_small", new Color(accent.r, accent.g, accent.b, 0.95f));

            if (isFirePad)
            {
                _fireReloadRing = ControlArt.Image("ReloadRing", _visualRt, "fire_ring", ControlArt.Red);
                _fireReloadRing.type = Image.Type.Filled;
                _fireReloadRing.fillMethod = Image.FillMethod.Radial360;
                _fireReloadRing.fillOrigin = (int)Image.Origin360.Top;
                _fireReloadRing.fillClockwise = true;
                _fireReloadRing.fillAmount = 1f;
                _fireReloadRing.enabled = false;
            }

            _iconImg = Glass.Icon("Icon", _visualRt, icon, 46f, Color.white);
            _captionLabel = Glass.Label("Caption", _visualRt, caption ?? "", 19, Color.white, TextAnchor.MiddleCenter);

            if (editing)
                BuildEditOutline(rt);

            Configure(radius, accent, icon, caption);
            ApplyVisualState(true);
        }

        static Image CreateAimHalf(string name, Transform parent, float scale, bool clockwise)
        {
            Image img = ControlArt.Image(name, parent, "edge_round", ControlArt.Amber);
            img.rectTransform.sizeDelta = ControlArt.Size("edge_round") * scale;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Radial360;
            img.fillOrigin = (int)Image.Origin360.Right;
            img.fillClockwise = clockwise;
            img.fillAmount = 0f;
            img.enabled = false;
            return img;
        }

        void BuildEditOutline(RectTransform parent)
        {
            _editOutline = UIFactory.Rect("EditOutline", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            _editOutline.sizeDelta = Vector2.zero;
            // Full 360-degree edge_pill ring sliced into 8 dashes so every angle renders crisply.
            for (int i = 0; i < 8; i++)
            {
                Image arc = ControlArt.Image("Dash" + i, _editOutline, "edge_pill", EditDashColor);
                arc.type = Image.Type.Filled;
                arc.fillMethod = Image.FillMethod.Radial360;
                arc.fillOrigin = (int)Image.Origin360.Right;
                arc.fillClockwise = false;
                arc.fillAmount = 0.07f;
                arc.rectTransform.localEulerAngles = new Vector3(0f, 0f, i * 45f);
            }
        }

        public void Configure(float radius, Color accent, string icon, string caption)
        {
            _buttonRadius = Mathf.Max(20f, radius);
            _outerRadius = _isFirePad ? FirePadVisibleRadius : (_isBoost ? _buttonRadius + 8f : _buttonRadius);
            _touchRadius = (_isFirePad ? FirePadVisibleRadius : _buttonRadius) + TouchExtraRadius;
            _accent = accent;

            if (_rt != null)
                _rt.sizeDelta = new Vector2(_touchRadius * 2f, _touchRadius * 2f);

            bool big = _buttonRadius >= 60f;
            float bigRatio = _buttonRadius / BigBaseNativeRadius;
            float smallRatio = _buttonRadius / SmallBaseNativeRadius;

            if (_baseImg != null)
            {
                string baseSprite = big ? "btn_big" : "btn_small";
                _baseImg.sprite = ControlArt.Get(baseSprite);
                _baseImg.rectTransform.sizeDelta = ControlArt.Size(baseSprite) * (big ? bigRatio : smallRatio);
            }

            if (_glowImg != null)
                _glowImg.rectTransform.sizeDelta = ControlArt.Size("glow") * bigRatio;
            if (_tintImg != null)
                _tintImg.rectTransform.sizeDelta = ControlArt.Size("tint") * bigRatio;
            if (_fillImg != null)
                _fillImg.rectTransform.sizeDelta = ControlArt.Size("fill") * bigRatio;

            if (_smileImg != null)
            {
                string smileSprite = big ? "smile_big" : "smile_small";
                _smileImg.sprite = ControlArt.Get(smileSprite);
                _smileImg.rectTransform.sizeDelta = ControlArt.Size(smileSprite) * (big ? bigRatio : smallRatio);
            }

            if (_isBoost)
            {
                // Standard Boost has radius 47 with ring radius 55; scale proportionally when 44.
                float ringRadius = _buttonRadius * (BoostRingNativeRadius / 47f);
                float ringRatio = ringRadius / BoostRingNativeRadius;
                Vector2 trackSize = ControlArt.Size("meter_track") * ringRatio;
                if (_meterTrack != null) _meterTrack.rectTransform.sizeDelta = trackSize;
                if (_meterFill != null) _meterFill.rectTransform.sizeDelta = trackSize;
            }

            if (_isFirePad && _fireReloadRing != null)
            {
                float ringRatio = (_buttonRadius + 5f) / FireRingNativeRadius;
                _fireReloadRing.rectTransform.sizeDelta = ControlArt.Size("fire_ring") * ringRatio;
            }

            bool hasCaption = !string.IsNullOrEmpty(caption);
            if (_iconImg != null)
            {
                bool hasIcon = !string.IsNullOrEmpty(icon);
                _iconImg.enabled = hasIcon;
                if (hasIcon)
                {
                    string key = icon.StartsWith("i_", StringComparison.Ordinal) ? icon : "i_" + icon;
                    _iconImg.sprite = ControlArt.Get(key);
                    float iconDim = hasCaption
                        ? (big ? _buttonRadius * 0.78f : _buttonRadius * 0.74f)
                        : _buttonRadius * 0.84f;
                    _iconImg.rectTransform.sizeDelta = new Vector2(iconDim, iconDim);
                    _iconImg.rectTransform.anchoredPosition = hasCaption
                        ? new Vector2(0f, _buttonRadius * 0.17f)
                        : Vector2.zero;
                }
            }

            if (_captionLabel != null)
            {
                _captionLabel.enabled = hasCaption;
                if (hasCaption)
                {
                    int fontSize = big ? 25 : 19;
                    _captionLabel.text = caption;
                    _captionLabel.fontSize = fontSize;
                    RectTransform lrt = _captionLabel.rectTransform;
                    lrt.anchorMin = new Vector2(0.5f, 0.5f);
                    lrt.anchorMax = new Vector2(0.5f, 0.5f);
                    lrt.pivot = new Vector2(0.5f, 0.5f);
                    lrt.sizeDelta = new Vector2(_buttonRadius * 1.9f, big ? 34f : 26f);
                    float balooDrop = Mathf.Round(fontSize * 0.14f);
                    lrt.anchoredPosition = new Vector2(0f, -_buttonRadius * 0.43f - balooDrop);
                }
            }

            if (_editOutline != null)
            {
                // edge_pill has ring radius 62; scale to hug just outside the visible button radius.
                float outlineScale = (_outerRadius + 3f) / 62f;
                _editOutline.localScale = new Vector3(outlineScale, outlineScale, 1f);
            }

            ApplyVisualState(true);
        }

        public void SetBoostMeter(float fill01, bool ready, bool boosting)
        {
            if (!_isBoost) return;
            float clamped = Mathf.Clamp01(fill01);
            bool changed = Mathf.Abs(clamped - _boostFill) > 0.002f
                        || ready != _boostReady
                        || boosting != _boosting;
            if (!changed) return;

            _boostFill = clamped;
            _boostReady = ready;
            _boosting = boosting;

            if (_meterFill != null)
                _meterFill.fillAmount = _boostFill;
            ApplyVisualState(false);
        }

        /// <summary>The ring around the vehicle's own button fills again after use; until then it is dimmed.</summary>
        public void SetRecharge(float fraction01)
        {
            if (_meterFill != null) _meterFill.fillAmount = Mathf.Clamp01(fraction01);
            bool recharging = fraction01 < 1f;
            if (recharging == _recharging) return;
            _recharging = recharging;
            ApplyVisualState(false);
        }

        public void SetReload(float fraction01, bool ready)
        {
            if (!_isFirePad) return;
            float clamped = Mathf.Clamp01(fraction01);
            if (Mathf.Abs(clamped - _reloadFrac) <= 0.002f && ready == _reloadReady)
                return;

            _reloadFrac = clamped;
            _reloadReady = ready;

            if (_fireReloadRing != null)
            {
                _fireReloadRing.enabled = !ready;
                if (!ready) _fireReloadRing.fillAmount = _reloadFrac;
            }
            if (_visualGroup != null)
                _visualGroup.alpha = ready ? 1f : 0.58f;
        }

        public void SetDriftGlow(bool on)
        {
            _driftGlowTarget = on;
        }

        /// <summary>Consumes tank fire press/hold and outputs current aim state.</summary>
        public bool ConsumeFireInput(out bool hasAim, out float aimAngle)
        {
            hasAim = _fireHasAim;
            aimAngle = _fireAimAngle;

            bool fire = false;
            if (_fireShotQueued)
            {
                _fireShotQueued = false;
                fire = true;
            }
            if (_fireHeld && !_fireAiming && _fireHoldElapsed > FireHoldThresholdSec)
                fire = true;

            return fire;
        }

        public bool IsRaycastLocationValid(Vector2 sp, Camera eventCamera)
        {
            return ContainsScreenPoint(sp, eventCamera)
                && (_panel == null || !_panel.HasNearerButton(this, sp, eventCamera));
        }

        public bool ContainsScreenPoint(Vector2 screenPos, Camera cam)
        {
            if (_rt == null || !gameObject.activeInHierarchy) return false;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_rt, screenPos, cam, out local))
                return false;
            return local.sqrMagnitude <= _touchRadius * _touchRadius;
        }

        public float NormalizedDistanceFromCenter(Vector2 screenPos, Camera cam)
        {
            if (_rt == null || !gameObject.activeInHierarchy || _touchRadius <= 0.001f)
                return float.MaxValue;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_rt, screenPos, cam, out local))
                return float.MaxValue;
            if (local.sqrMagnitude > _touchRadius * _touchRadius)
                return float.MaxValue;
            return local.magnitude / _touchRadius;
        }

        public Vector2 GetScreenCenter(Camera cam)
        {
            if (_rt == null) return Vector2.zero;
            Vector3 world = _rt.TransformPoint(Vector3.zero);
            return RectTransformUtility.WorldToScreenPoint(cam, world);
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.useDragThreshold = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_editing) return;

            if (_isFirePad)
            {
                if (_fireHeld) return;
                Vector2 local;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_rt, eventData.position, eventData.pressEventCamera, out local))
                    return;

                _fireHeld = true;
                _firePointerId = eventData.pointerId;
                _fireDownLocal = local;
                _fireHoldElapsed = 0f;
                _fireAiming = false;

                // A new press starts straight ahead again: without this the direction of the last
                // aimed shot stayed for as long as the button was held.
                _fireHasAim = false;
                _fireAimLingerTimer = 0f;
                _fireAimOffset = Vector2.zero;
                if (_visualRt != null) _visualRt.anchoredPosition = Vector2.zero;
                UpdateFireAimRim();

                _held = true;
                ApplyVisualState(false);
                return;
            }

            if (_panel != null)
                _panel.BeginButtonPointer(this, eventData);
            else
                PressBy(eventData.pointerId);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_editing) return;

            if (_isFirePad)
            {
                if (!_fireHeld || eventData.pointerId != _firePointerId) return;
                Vector2 local;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_rt, eventData.position, eventData.pressEventCamera, out local))
                    return;

                Vector2 delta = local - _fireDownLocal;
                if (!_fireAiming && delta.magnitude > FireAimDragThreshold)
                    _fireAiming = true;

                if (_fireAiming)
                {
                    _fireAimOffset = Vector2.ClampMagnitude(delta, FireAimMaxTravel);
                    // 0 deg = straight ahead (+Y), right (+X) = positive.
                    _fireAimAngle = Mathf.Atan2(_fireAimOffset.x, _fireAimOffset.y) * Mathf.Rad2Deg;
                    _fireHasAim = true;
                    _fireAimLingerTimer = 0f;
                    if (_visualRt != null) _visualRt.anchoredPosition = _fireAimOffset;
                    UpdateFireAimRim();
                }
                return;
            }

            if (_panel != null)
                _panel.MoveButtonPointer(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_editing) return;

            if (_isFirePad)
            {
                if (!_fireHeld || eventData.pointerId != _firePointerId) return;

                if (_fireAiming)
                {
                    // Letting go fires and keeps the aim direction alive for 0.7 s.
                    _fireShotQueued = true;
                    _fireHasAim = true;
                    _fireAimLingerTimer = FireAimLingerSec;
                }
                else if (_fireHoldElapsed <= FireHoldThresholdSec)
                {
                    // Short tap fires once at the target ahead.
                    _fireShotQueued = true;
                }

                _fireHeld = false;
                _fireAiming = false;
                _firePointerId = int.MinValue;
                _held = false;
                UpdateFireAimRim();
                ApplyVisualState(false);
                return;
            }

            if (_panel != null)
                _panel.EndButtonPointer(eventData);
            else
                ReleaseBy(eventData.pointerId);
        }

        internal void PressBy(int pointerId)
        {
            _pressPointerId = pointerId;
            if (_held) return;   // a second finger on a held button: nothing new happens
            _held = true;
            if (OnPressed != null) OnPressed();
            ApplyVisualState(false);
        }

        internal void ReleaseBy(int pointerId)
        {
            if (!_held || _pressPointerId != pointerId) return;
            _held = false;
            _pressPointerId = int.MinValue;
            ApplyVisualState(false);
        }

        public void ReleaseImmediate()
        {
            _held = false;
            _pressPointerId = int.MinValue;
            _pressBlend = 0f;
            _driftGlow = 0f;
            _driftGlowTarget = false;
            _wasBreathing = false;

            _fireHeld = false;
            _fireAiming = false;
            _firePointerId = int.MinValue;
            _fireShotQueued = false;
            _fireHasAim = false;
            _fireAimLingerTimer = 0f;
            _fireHoldElapsed = 0f;
            _fireAimOffset = Vector2.zero;

            if (_visualRt != null)
            {
                _visualRt.anchoredPosition = Vector2.zero;
                _visualRt.localScale = Vector3.one;
            }
            UpdateFireAimRim();
            ApplyVisualState(true);
        }

        /// <summary>Steps unscaled press, breathing, drift glow and tank aim animations.</summary>
        public void Step(float dt)
        {
            bool dirty = false;

            // Press blend: fast in, 0.12 s back out.
            float targetPress = _held ? 1f : 0f;
            if (Mathf.Abs(_pressBlend - targetPress) > 0.001f)
            {
                float rate = _held ? (1f / 0.04f) : (1f / ReleaseAnimDuration);
                _pressBlend = Mathf.MoveTowards(_pressBlend, targetPress, rate * dt);
                dirty = true;
            }

            // Drift glow fade.
            float targetGlow = _driftGlowTarget ? 1f : 0f;
            if (Mathf.Abs(_driftGlow - targetGlow) > 0.001f)
            {
                _driftGlow = Mathf.MoveTowards(_driftGlow, targetGlow, 7f * dt);
                dirty = true;
            }

            // Boost ready slow breathing (1.00 to 1.04).
            bool breathing = _isBoost && _boostReady && !_boosting && !_held && !_editing;
            if (breathing)
            {
                _wasBreathing = true;
                float breath = 1.02f + 0.02f * Mathf.Sin(Time.unscaledTime * 3.6f);
                if (_visualRt != null)
                    _visualRt.localScale = new Vector3(breath, breath, 1f);
            }
            else if ((dirty || _wasBreathing) && _visualRt != null)
            {
                _wasBreathing = false;
                float s = Mathf.Lerp(1f, PressScale, _pressBlend);
                _visualRt.localScale = new Vector3(s, s, 1f);
            }

            // Fire pad hold timer, aim linger and spring back.
            if (_isFirePad)
            {
                if (_fireHeld)
                {
                    _fireHoldElapsed += dt;
                }
                else
                {
                    if (_fireAimLingerTimer > 0f)
                    {
                        _fireAimLingerTimer -= dt;
                        if (_fireAimLingerTimer <= 0f)
                            _fireHasAim = false;
                    }

                    if (_fireAimOffset.sqrMagnitude > 0.04f)
                    {
                        float step = (FireAimMaxTravel / ReleaseAnimDuration) * dt;
                        _fireAimOffset = Vector2.MoveTowards(_fireAimOffset, Vector2.zero, step);
                        if (_visualRt != null) _visualRt.anchoredPosition = _fireAimOffset;
                    }
                }
            }

            if (dirty)
                ApplyVisualState(false);
        }

        void UpdateFireAimRim()
        {
            if (!_isFirePad) return;
            bool show = _fireAiming && _fireAimOffset.sqrMagnitude > 16f;
            float m = show ? Mathf.Clamp01(_fireAimOffset.magnitude / FireAimMaxTravel) : 0f;
            float fill = show ? (16f + 22f * m) / 360f : 0f;
            float alpha = show ? Mathf.Clamp01(m / 0.25f) : 0f;

            if (show && _fireAimRimHost != null)
            {
                float angle = Mathf.Atan2(_fireAimOffset.y, _fireAimOffset.x) * Mathf.Rad2Deg;
                _fireAimRimHost.localEulerAngles = new Vector3(0f, 0f, angle);
            }

            if (_fireAimRimA != null)
            {
                _fireAimRimA.enabled = show;
                if (show)
                {
                    _fireAimRimA.fillAmount = fill;
                    _fireAimRimA.color = new Color(ControlArt.Amber.r, ControlArt.Amber.g, ControlArt.Amber.b, alpha);
                }
            }
            if (_fireAimRimB != null)
            {
                _fireAimRimB.enabled = show;
                if (show)
                {
                    _fireAimRimB.fillAmount = fill;
                    _fireAimRimB.color = new Color(ControlArt.Amber.r, ControlArt.Amber.g, ControlArt.Amber.b, alpha);
                }
            }
        }

        void ApplyVisualState(bool forceScale)
        {
            float lit = _pressBlend;
            if (_isBoost && (_boostReady || _boosting) && !_editing)
                lit = Mathf.Max(lit, 1f);

            float glowAlpha = Mathf.Max(lit * 0.85f, _driftGlow * 0.72f);

            if (_glowImg != null)
                _glowImg.color = new Color(_accent.r, _accent.g, _accent.b, glowAlpha);
            if (_tintImg != null)
                _tintImg.color = new Color(_accent.r, _accent.g, _accent.b, 0.28f * (1f - lit));
            if (_fillImg != null)
                _fillImg.color = new Color(_accent.r, _accent.g, _accent.b, lit);
            if (_smileImg != null)
                _smileImg.color = new Color(_accent.r, _accent.g, _accent.b, 0.95f * (1f - lit));

            Color fg = Color.Lerp(Color.white, ControlArt.Dark, lit);
            if (_recharging) fg.a = 0.45f;
            if (_iconImg != null) _iconImg.color = fg;
            if (_captionLabel != null) _captionLabel.color = fg;

            if (forceScale && _visualRt != null)
            {
                float s = Mathf.Lerp(1f, PressScale, _pressBlend);
                _visualRt.localScale = new Vector3(s, s, 1f);
            }
        }
    }
}
