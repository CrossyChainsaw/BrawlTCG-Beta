using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using BrawlTCG.Core;

/// <summary>Training positions, written as plain arrays that train.py reads straight into memory.</summary>
sealed class Samples
{
    readonly List<int> _sparseCount = new List<int>(), _legendCount = new List<int>();
    readonly List<ushort> _sparseIndex = new List<ushort>();
    readonly List<byte> _sparseValue = new List<byte>(), _legendSlot = new List<byte>(), _legendMine = new List<byte>();
    readonly List<Half> _legends = new List<Half>(), _globals = new List<Half>();
    readonly List<float> _target = new List<float>(), _outcome = new List<float>();

    public int Count => _target.Count;

    public sealed class Position
    {
        public int[] SparseIndex; public byte[] SparseValue; public byte[] LegendSlot, LegendMine; public Half[] Legends, Globals;
        public float Target, Outcome;
    }

    public static Position Keep(Observation o)
    {
        var p = new Position
        {
            SparseIndex = o.SparseIndex.AsSpan(0, o.SparseCount).ToArray(), SparseValue = new byte[o.SparseCount],
            LegendSlot = new byte[o.LegendCount], LegendMine = new byte[o.LegendCount],
            Legends = new Half[o.LegendCount * Observation.LegendSize], Globals = new Half[Observation.GlobalSize],
        };
        for (int i = 0; i < o.SparseCount; i++) p.SparseValue[i] = (byte)Math.Min(255, o.SparseValue[i]);
        for (int i = 0; i < o.LegendCount; i++) { p.LegendSlot[i] = (byte)o.LegendSlot[i]; p.LegendMine[i] = o.LegendMine[i] ? (byte)1 : (byte)0; }
        for (int i = 0; i < p.Legends.Length; i++) p.Legends[i] = (Half)o.Legends[i];
        for (int i = 0; i < p.Globals.Length; i++) p.Globals[i] = (Half)o.Globals[i];
        return p;
    }

    public void Add(Position p)
    {
        _sparseCount.Add(p.SparseIndex.Length);
        foreach (int i in p.SparseIndex) _sparseIndex.Add((ushort)i);
        _sparseValue.AddRange(p.SparseValue);
        _legendCount.Add(p.LegendSlot.Length);
        _legendSlot.AddRange(p.LegendSlot);
        _legendMine.AddRange(p.LegendMine);
        _legends.AddRange(p.Legends);
        _globals.AddRange(p.Globals);
        _target.Add(p.Target);
        _outcome.Add(p.Outcome);
    }

    public void Save(string path)
    {
        using var f = File.Create(path);
        Span<int> head = stackalloc int[] { Count, _sparseIndex.Count, _legendSlot.Count, Observation.CardSlots, Observation.LegendSize, Observation.GlobalSize };
        f.Write(MemoryMarshal.AsBytes(head));
        Put(f, _sparseCount); Put(f, _legendCount); Put(f, _sparseIndex); Put(f, _sparseValue); Put(f, _legendSlot); Put(f, _legendMine);
        Put(f, _legends); Put(f, _globals); Put(f, _target); Put(f, _outcome);
    }

    static void Put<T>(Stream f, List<T> list) where T : struct
    {
        Span<T> all = CollectionsMarshal.AsSpan(list);
        const int Chunk = 1 << 24;
        for (int i = 0; i < all.Length; i += Chunk) f.Write(MemoryMarshal.AsBytes(all.Slice(i, Math.Min(Chunk, all.Length - i))));
    }
}
