using System;
using System.Collections.Generic;
using UnityEngine;

namespace Skybreak.AI.RiftWarden
{
    /// <summary>
    /// Work that is done in small portions before it is needed, so no single frame has to do all of it. Whoever needs the next
    /// item takes it with <see cref="Next"/>; anything not ready by then is made on the spot, so the result is always the same.
    /// </summary>
    public sealed class Ahead<T>
    {
        readonly IEnumerator<T> source; readonly Queue<T> ready = new Queue<T>();
        public Ahead(IEnumerable<T> items) { source = items.GetEnumerator(); }
        /// <summary>Makes one more item. False when there is nothing left to make.</summary>
        public bool Step() { if (!source.MoveNext()) return false; ready.Enqueue(source.Current); return true; }
        public T Next() { if (ready.Count == 0 && !Step()) throw new InvalidOperationException("Nothing left to take."); return ready.Dequeue(); }
        /// <summary>Hands back everything that was made and never taken.</summary>
        public void Drop(Action<T> discard) { while (ready.Count > 0) discard(ready.Dequeue()); }
    }

    /// <summary>Removes a large group of objects a few at a time. They disappear at once; only the cleaning up is spread out.</summary>
    public sealed class SlowRemoval : MonoBehaviour
    {
        const int EachFrame = 6; readonly Stack<UnityEngine.Object> waiting = new Stack<UnityEngine.Object>();
        public static void Of(GameObject group, IEnumerable<Mesh> meshes)
        {
            group.SetActive(false); var work = new GameObject("Clearing " + group.name).AddComponent<SlowRemoval>();
            foreach (var m in meshes) if (m != null) work.waiting.Push(m);
            foreach (var t in group.GetComponentsInChildren<Transform>(true)) work.waiting.Push(t.gameObject);    // parents first, so children leave the stack before them
        }
        void Update()
        {
            for (int i = 0; i < EachFrame && waiting.Count > 0; i++) { var next = waiting.Pop(); if (next != null) Destroy(next); }
            if (waiting.Count == 0) Destroy(gameObject);
        }
        void OnDestroy() { while (waiting.Count > 0) { var next = waiting.Pop(); if (next != null) Destroy(next); } }
    }
}
