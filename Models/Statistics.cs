using System;

namespace MarkingBridge.Models
{
    public class Statistics
    {
        private readonly object _lock = new();
        private int _okCount;
        private int _ngCount;

        public int OkCount
        {
            get { lock (_lock) return _okCount; }
        }

        public int NgCount
        {
            get { lock (_lock) return _ngCount; }
        }

        public int Total
        {
            get { lock (_lock) return _okCount + _ngCount; }
        }

        public double Rate
        {
            get
            {
                lock (_lock)
                {
                    var total = _okCount + _ngCount;
                    return total > 0 ? (double)_okCount / total * 100 : 0.0;
                }
            }
        }

        public void AddOk()
        {
            lock (_lock) _okCount++;
        }

        public void AddNg()
        {
            lock (_lock) _ngCount++;
        }

        public void Reset()
        {
            lock (_lock)
            {
                _okCount = 0;
                _ngCount = 0;
            }
        }

        public StatisticsSnapshot GetSnapshot()
        {
            lock (_lock)
            {
                var total = _okCount + _ngCount;
                return new StatisticsSnapshot
                {
                    OkCount = _okCount,
                    NgCount = _ngCount,
                    Total = total,
                    Rate = total > 0 ? (double)_okCount / total * 100 : 0.0
                };
            }
        }
    }

    public class StatisticsSnapshot
    {
        public int OkCount { get; init; }
        public int NgCount { get; init; }
        public int Total { get; init; }
        public double Rate { get; init; }
    }
}
