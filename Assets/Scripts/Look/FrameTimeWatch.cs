using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Decides from the frame times of a race, second by second, what to change while the graphics level is
    /// Automatic. Too slow: a lower level or a smaller picture. Nearly smooth: a smaller picture. Smooth for a
    /// while: a slightly bigger one again. A smaller picture that did not help is taken back, because then the
    /// processor is the slow part and not the graphics chip.
    /// Races are restless: every bend shows more or less of the world, and sometimes the phone does something
    /// else for a few seconds. So it takes clear steps, looks at them for some seconds, and is patient with a
    /// level that has run well so far.
    /// Only numbers go in and out, so that a test can play any phone to it (Editor/GraphicsCheck.cs).
    /// </summary>
    public sealed class FrameTimeWatch
    {
        const float SmoothMs = 17.8f; // 60 pictures a second with a little room
        const float SlowMs = 26f;     // fewer than 38
        const float HardlyMs = 35f;   // fewer than 29 (some phones hold games at 30 to save power)
        const float PacedLimitMs = 40f; // Allow brief dips to 25 FPS at the 30 FPS target.
        const float CrawlMs = 45f;    // fewer than 22

        const int CrawlSeconds = 2;
        const int SlowSeconds = 4;
        const int NearlySeconds = 5;
        const int TooBigSeconds = 3;
        const int SmoothSeconds = 12;
        const int TrySeconds = 5;
        const int HopelessSeconds = 15;
        const int KnownFineSeconds = 10;      // a level that ran well for so long ...
        const int PatientSeconds = 3;         // ... gets so much more time before it counts as too slow

        const float Step = 0.10f;
        const float GrowStep = 0.05f;
        const float ComfortScale = 0.60f;     // no smaller than this just to get from 50 to 60 pictures
        const float UltraEnoughScale = 0.80f; // Ultra in an even smaller picture makes no sense
        const float UsefulGain = 0.95f;
        const int FineSeconds = 120;

        int _crawl, _slow, _nearly, _smooth;
        float _recent;              // frame time of the last seconds, smoothed
        int _tryLeft;               // seconds until a smaller picture is judged
        float _trySum;
        bool _tryJammed;
        float _msBefore, _scaleBefore;
        bool _helped, _noSmaller;   // what a smaller picture did in this race
        bool _growing, _noBigger;
        int _hopeless;
        GraphicsLevel _level;
        int _fine;                  // good seconds at this level
        GraphicsLevel? _proved;     // the highest level that ran well for some races since the game was started

        /// <summary>The picture size to use from now on.</summary>
        public float Scale { get; private set; }

        /// <summary>The lower level this device needs, or null.</summary>
        public GraphicsLevel? Lower { get; private set; }

        /// <summary>
        /// True when this level or a higher one ran well for some races before: then the phone is only hot now, and
        /// may try the level again the next time the game is started.
        /// </summary>
        public bool RanWell { get { return _proved.HasValue && _proved.Value >= _level; } }

        /// <summary>Forgets the last race.</summary>
        public void StartRace()
        {
            _tryLeft = 0;
            _helped = _noSmaller = false;
            _growing = _noBigger = false;
            _hopeless = 0;
            Lower = null;
            ResetCounts();
        }

        /// <summary>
        /// One more second of the race. <paramref name="ms"/> is its mean frame time, <paramref name="scale"/>
        /// the picture size it was drawn with and <paramref name="fullScale"/> the normal one of the level.
        /// </summary>
        public void Second(float ms, GraphicsLevel level, float scale, float fullScale, bool steady30 = false)
        {
            // A deliberately paced 33.3 ms frame is on time. Do not shrink its
            // render target to try to reach 60, but still react to real overload.
            float smoothLimit = steady30 ? PacedLimitMs : SmoothMs;
            float slowLimit = steady30 ? PacedLimitMs : SlowMs;
            Scale = scale;
            Lower = null;
            if (level != _level)
            {
                // What a smaller picture did at the other level says nothing about this one.
                StartRace();
                _level = level;
                _fine = 0;
            }
            if (ms <= slowLimit && ++_fine >= FineSeconds && !RanWell) _proved = level;

            // Low is another world and comes with the next race anyway, so there is no hurry.
            bool small = scale < ComfortScale + 0.01f || _noSmaller;
            _hopeless = ms > (steady30 ? PacedLimitMs : HardlyMs) && small ? _hopeless + 1 : Mathf.Max(0, _hopeless - 1);
            if (level == GraphicsLevel.Medium && _hopeless >= HopelessSeconds) Lower = GraphicsLevel.Low;

            if (_tryLeft > 0)
            {
                Try(ms, level);
                return;
            }

            _recent = _recent > 0f ? Mathf.Lerp(_recent, ms, 0.3f) : ms;
            _crawl = ms > CrawlMs ? _crawl + 1 : 0;
            _slow = ms > slowLimit ? _slow + 1 : 0;
            _smooth = ms <= smoothLimit ? _smooth + 1 : 0;
            // One smooth second in between does not make a race smooth: it only takes one of the others away.
            _nearly = ms > smoothLimit ? _nearly + 1 : Mathf.Max(0, _nearly - 1);

            int patience = _fine >= KnownFineSeconds ? PatientSeconds : 0;
            if (_crawl >= CrawlSeconds + patience || _slow >= SlowSeconds + patience)
            {
                TooSlow(level, scale);
                ResetCounts();
            }
            else if (_growing && _nearly >= TooBigSeconds)
            {
                Scale = _scaleBefore; // the bigger picture was too much
                _growing = false;
                _noBigger = true;     // not again in this race, so that it does not go up and down
                ResetCounts();
            }
            else if (_nearly >= NearlySeconds && _slow == 0)
            {
                if (!_noSmaller && scale > ComfortScale + 0.01f)
                    TrySmaller(scale, Mathf.Max(ComfortScale, scale - Step));
                ResetCounts();
            }
            else if (_smooth >= SmoothSeconds)
            {
                _growing = !_noBigger && scale < fullScale - 0.01f;
                if (_growing)
                {
                    _scaleBefore = scale;
                    Scale = Round(Mathf.Min(fullScale, scale + GrowStep));
                }
                ResetCounts();
            }
        }

        void TooSlow(GraphicsLevel level, float scale)
        {
            // Some phones hold games at 30 pictures a second to save power, and sometimes the processor is the
            // slow part: a smaller picture shows it, because it does not help then. A lower level would not either.
            bool hardly = _recent > HardlyMs;
            if (level == GraphicsLevel.High && hardly)
            {
                // Medium looks nearly the same and is far faster: better than a small picture.
                Lower = GraphicsLevel.Medium;
                return;
            }

            // Another world, so a step for the next race, and only when a clearly smaller picture was not
            // enough either.
            if (level == GraphicsLevel.Ultra && ((_helped && scale < UltraEnoughScale + 0.01f) || (_noSmaller && hardly)))
                Lower = GraphicsLevel.High;

            // Far too slow: twice the step, or a phone that starts with a big picture would need a whole race.
            if (!_noSmaller && scale > GraphicsQuality.MinRenderScale + 0.01f)
                TrySmaller(scale, Mathf.Max(GraphicsQuality.MinRenderScale, scale - (hardly ? 2f * Step : Step)));
        }

        void TrySmaller(float scale, float next)
        {
            _msBefore = _recent;
            _scaleBefore = scale;
            _growing = false;
            _trySum = 0f;
            _tryJammed = false;
            _tryLeft = TrySeconds;
            Scale = Round(next);
        }

        void Try(float ms, GraphicsLevel level)
        {
            // The first second after a change does not count: the new pictures are set up in it.
            if (--_tryLeft < TrySeconds - 1)
            {
                _trySum += ms;
                if (ms > CrawlMs && _msBefore <= CrawlMs) _tryJammed = true;
            }
            if (_tryLeft > 0) return;

            if (_tryJammed)
            {
                // Something else got in the way, so this says nothing: the picture stays small for now.
            }
            else if (_trySum / (TrySeconds - 1) > _msBefore * UsefulGain)
            {
                _noSmaller = true;
                Scale = _scaleBefore;
            }
            else
            {
                _helped = true;
                if (level == GraphicsLevel.High && _msBefore > SlowMs) Lower = GraphicsLevel.Medium;
            }
            ResetCounts();
        }

        void ResetCounts()
        {
            _crawl = _slow = _nearly = _smooth = 0;
            _recent = 0f;
        }

        static float Round(float scale)
        {
            return Mathf.Round(scale * 100f) * 0.01f;
        }
    }
}
