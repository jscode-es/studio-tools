#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;

namespace Studio.Runtime.Diagnostics
{
    /// <summary>Rolling statistics over the last frames: average FPS and the average and worst frame time.</summary>
    public sealed class FrameStats
    {
        private readonly float[] _samples;
        private int _next;
        private int _count;

        public FrameStats(int windowSize = 120)
        {
            if (windowSize < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(windowSize));
            }

            _samples = new float[windowSize];
        }

        public int SampleCount => _count;

        /// <summary>Records the duration of one frame, in seconds. Non-positive values are ignored.</summary>
        public void Add(float frameSeconds)
        {
            if (!(frameSeconds > 0f))
            {
                return;
            }

            _samples[_next] = frameSeconds;
            _next = (_next + 1) % _samples.Length;
            if (_count < _samples.Length)
            {
                _count++;
            }
        }

        public float AverageFrameMilliseconds
        {
            get
            {
                if (_count == 0)
                {
                    return 0f;
                }

                var sum = 0f;
                for (var i = 0; i < _count; i++)
                {
                    sum += _samples[i];
                }

                return sum / _count * 1000f;
            }
        }

        public float WorstFrameMilliseconds
        {
            get
            {
                var worst = 0f;
                for (var i = 0; i < _count; i++)
                {
                    if (_samples[i] > worst)
                    {
                        worst = _samples[i];
                    }
                }

                return worst * 1000f;
            }
        }

        public float AverageFps
        {
            get
            {
                var average = AverageFrameMilliseconds;
                return average > 0f ? 1000f / average : 0f;
            }
        }

        public void Reset()
        {
            _next = 0;
            _count = 0;
        }
    }
}
#endif
