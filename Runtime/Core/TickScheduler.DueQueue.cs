using System.Collections.Generic;

namespace Mwm.Tick
{
    public sealed partial class TickScheduler
    {
        // An indexed heap removes cancelled work immediately and reuses storage between steps.
        private sealed class DueQueue
        {
            private readonly List<Entry> _heap = new List<Entry>();

            public int Count => _heap.Count;
            public Entry First => _heap[0];

            public void Add(Entry entry)
            {
                int index = _heap.Count;
                _heap.Add(entry);
                MoveUp(index, entry);
            }

            public void Remove(Entry entry)
            {
                int index = entry.HeapIndex;
                int lastIndex = _heap.Count - 1;
                var replacement = _heap[lastIndex];
                _heap.RemoveAt(lastIndex);
                entry.HeapIndex = -1;
                if (index == lastIndex)
                    return;

                if (index > 0 && ComesBefore(replacement, _heap[(index - 1) / 2]))
                    MoveUp(index, replacement);
                else
                    MoveDown(index, replacement);
            }

            private void MoveUp(int index, Entry entry)
            {
                while (index > 0)
                {
                    int parent = (index - 1) / 2;
                    if (!ComesBefore(entry, _heap[parent]))
                        break;

                    Set(index, _heap[parent]);
                    index = parent;
                }

                Set(index, entry);
            }

            private void MoveDown(int index, Entry entry)
            {
                while (index < _heap.Count / 2)
                {
                    int firstChild = index * 2 + 1;
                    int child = firstChild;
                    int secondChild = firstChild + 1;
                    if (secondChild < _heap.Count && ComesBefore(_heap[secondChild], _heap[firstChild]))
                        child = secondChild;
                    if (!ComesBefore(_heap[child], entry))
                        break;

                    Set(index, _heap[child]);
                    index = child;
                }

                Set(index, entry);
            }

            private void Set(int index, Entry entry)
            {
                _heap[index] = entry;
                entry.HeapIndex = index;
            }

            private static bool ComesBefore(Entry x, Entry y) =>
                x.Due < y.Due || (x.Due == y.Due && x.Order < y.Order);
        }
    }
}
