using UnityEngine;

namespace Digitia.Lab.Telemetry
{
    /// <summary>Fixed-capacity ring buffer of samples, indexed oldest (0) to newest (Count-1).</summary>
    public sealed class TelemetrySeries<T>
    {
        readonly T[] buffer;
        int start;

        public TelemetrySeries(int capacity) => buffer = new T[Mathf.Max(1, capacity)];

        public int Capacity => buffer.Length;
        public int Count { get; private set; }

        public T this[int index] => buffer[(start + index) % buffer.Length];

        public T Latest => Count == 0 ? default : this[Count - 1];

        public void Add(T value)
        {
            if (Count < buffer.Length)
            {
                buffer[(start + Count) % buffer.Length] = value;
                Count++;
            }
            else
            {
                buffer[start] = value;
                start = (start + 1) % buffer.Length;
            }
        }

        public void Clear()
        {
            start = 0;
            Count = 0;
        }
    }
}
