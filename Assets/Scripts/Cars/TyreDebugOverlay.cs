using System.Text;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Lightweight OnGUI telemetry panel for tuning the tyre handling model in the Editor and
    /// development builds. Finds the player car automatically and draws nothing if none exists.
    /// </summary>
    public class TyreDebugOverlay : MonoBehaviour
    {
        static readonly GUIContent GripFrontLabel = new GUIContent("Grip F");
        static readonly GUIContent GripRearLabel = new GUIContent("Grip R");

        readonly StringBuilder _sb = new StringBuilder(160);
        readonly GUIContent _textContent = new GUIContent();

        CarController _playerCar;
        bool _hadPlayerCar;
        float _nextSearchTime;
        GUIStyle _labelStyle;
        GUIStyle _barLabelStyle;
        int _cachedFontSize;

        void EnsurePlayerCar()
        {
            if (_playerCar != null && _playerCar.IsPlayer) return;

            if (_hadPlayerCar)
            {
                _hadPlayerCar = false;
                _nextSearchTime = 0f;
            }
            _playerCar = null;

            if (Time.unscaledTime < _nextSearchTime) return;
            _nextSearchTime = Time.unscaledTime + 0.5f;

            if (TryGetComponent(out CarController own) && own.IsPlayer)
            {
                _playerCar = own;
                _hadPlayerCar = true;
                return;
            }

            var cars = FindObjectsByType<CarController>(FindObjectsSortMode.None);
            for (int i = 0; i < cars.Length; i++)
            {
                if (cars[i] != null && cars[i].IsPlayer)
                {
                    _playerCar = cars[i];
                    _hadPlayerCar = true;
                    return;
                }
            }
        }

        void EnsureStyles(int fontSize)
        {
            if (_labelStyle == null)
            {
                _labelStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.UpperLeft,
                    wordWrap = false,
                    clipping = TextClipping.Clip,
                    richText = false
                };
                _labelStyle.normal.textColor = Color.white;
                _labelStyle.padding = new RectOffset(0, 0, 0, 0);
                _labelStyle.margin = new RectOffset(0, 0, 0, 0);

                _barLabelStyle = new GUIStyle(_labelStyle)
                {
                    alignment = TextAnchor.MiddleLeft
                };
            }

            if (_cachedFontSize != fontSize)
            {
                _cachedFontSize = fontSize;
                _labelStyle.fontSize = fontSize;
                _barLabelStyle.fontSize = fontSize;
            }
        }

        void OnGUI()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            if (Event.current.type != EventType.Repaint) return;

            EnsurePlayerCar();
            if (_playerCar == null) return;

            int fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height / 40f), 11, 48);
            EnsureStyles(fontSize);

            Rect safe = Screen.safeArea;
            float pad = Mathf.Round(fontSize * 0.45f);
            float lineH = Mathf.Round(fontSize * 1.3f);
            float textH = lineH * 4f;
            float barRowH = lineH;
            float barH = Mathf.Max(6f, Mathf.Round(fontSize * 0.65f));

            float panelW = Mathf.Min(fontSize * 19f, Mathf.Max(120f, safe.width - pad * 2f));
            float panelH = pad * 2f + textH + barRowH * 2f + pad * 0.5f;

            float x = safe.xMin + pad;
            float safeTop = Screen.height - safe.yMax;
            float y = safeTop + Mathf.Round(Screen.height * 0.14f);
            y = Mathf.Min(y, Mathf.Max(0f, Screen.height - panelH));

            bool useTyre = _playerCar.Vehicle == VehicleType.Car && PhysicsSettings.UseTyreModel;
            float[] loads = _playerCar.WheelLoadN;
            float loadFL = loads != null && loads.Length > 0 ? loads[0] * 0.001f : 0f;
            float loadFR = loads != null && loads.Length > 1 ? loads[1] * 0.001f : 0f;
            float loadRL = loads != null && loads.Length > 2 ? loads[2] * 0.001f : 0f;
            float loadRR = loads != null && loads.Length > 3 ? loads[3] * 0.001f : 0f;

            _sb.Clear();
            _sb.Append(useTyre ? "TYRE  " : "CLASSIC  ");
            AppendFixed1(_sb, _playerCar.SpeedKmh);
            _sb.Append(" km/h  ");
            _sb.Append(_playerCar.IsDrifting ? "DRIFT: ON\n" : "DRIFT: OFF\n");

            _sb.Append("Slip F:");
            AppendFixed1(_sb, _playerCar.SlipFrontDeg, true);
            _sb.Append("  R:");
            AppendFixed1(_sb, _playerCar.SlipRearDeg, true);
            _sb.Append(" deg\n");

            _sb.Append("Load FL:");
            AppendFixed1(_sb, loadFL);
            _sb.Append("  FR:");
            AppendFixed1(_sb, loadFR);
            _sb.Append(" kN\n");

            _sb.Append("Load RL:");
            AppendFixed1(_sb, loadRL);
            _sb.Append("  RR:");
            AppendFixed1(_sb, loadRR);
            _sb.Append(" kN");

            _textContent.text = _sb.ToString();

            Color prevColor = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.62f);
            GUI.DrawTexture(new Rect(x, y, panelW, panelH), Texture2D.whiteTexture);
            GUI.color = prevColor;

            float innerX = x + pad;
            float innerW = Mathf.Max(40f, panelW - pad * 2f);
            GUI.Label(new Rect(innerX, y + pad, innerW, textH), _textContent, _labelStyle);

            float labelW = fontSize * 4.2f;
            float barRow1Y = y + pad + textH + pad * 0.25f;
            float barRow2Y = barRow1Y + barRowH;

            DrawGripBar(innerX, barRow1Y, innerW, barRowH, labelW, barH, GripFrontLabel, _playerCar.GripUseFront);
            DrawGripBar(innerX, barRow2Y, innerW, barRowH, labelW, barH, GripRearLabel, _playerCar.GripUseRear);
        }

        void DrawGripBar(float x, float y, float totalWidth, float rowHeight, float labelWidth, float barHeight, GUIContent label, float usage)
        {
            GUI.Label(new Rect(x, y, labelWidth, rowHeight), label, _barLabelStyle);

            float barX = x + labelWidth;
            float barW = Mathf.Max(16f, totalWidth - labelWidth);
            float barY = y + (rowHeight - barHeight) * 0.5f;

            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.2f);
            GUI.DrawTexture(new Rect(barX, barY, barW, barHeight), Texture2D.whiteTexture);

            float clamped = Mathf.Clamp01(usage);
            if (clamped > 0.001f)
            {
                GUI.color = GripBarColor(clamped);
                GUI.DrawTexture(new Rect(barX, barY, barW * clamped, barHeight), Texture2D.whiteTexture);
            }
            GUI.color = prev;
        }

        static Color GripBarColor(float usage)
        {
            if (usage >= 0.95f) return new Color(0.95f, 0.25f, 0.22f, 0.95f);
            if (usage >= 0.70f) return new Color(0.98f, 0.80f, 0.18f, 0.95f);
            return new Color(0.25f, 0.88f, 0.35f, 0.95f);
        }

        static void AppendFixed1(StringBuilder sb, float value, bool showSign = false)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                sb.Append("--");
                return;
            }

            float clamped = Mathf.Clamp(value, -99999f, 99999f);
            int tenths = Mathf.RoundToInt(clamped * 10f);
            if (tenths < 0)
            {
                sb.Append('-');
                tenths = -tenths;
            }
            else if (showSign)
            {
                sb.Append('+');
            }

            AppendUnsignedInt(sb, tenths / 10);
            sb.Append('.');
            sb.Append((char)('0' + (tenths % 10)));
        }

        static void AppendUnsignedInt(StringBuilder sb, int value)
        {
            if (value == 0)
            {
                sb.Append('0');
                return;
            }

            int start = sb.Length;
            while (value > 0)
            {
                sb.Append((char)('0' + (value % 10)));
                value /= 10;
            }

            int end = sb.Length - 1;
            while (start < end)
            {
                char tmp = sb[start];
                sb[start] = sb[end];
                sb[end] = tmp;
                start++;
                end--;
            }
        }
    }
}
