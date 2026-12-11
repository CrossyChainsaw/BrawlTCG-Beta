using System;
using System.IO;
#if NETCOREAPP
using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
#endif

namespace BrawlTCG.Core
{
    /// <summary>
    /// The learned position judge: from an <see cref="Observation"/>, how likely its player is to win. Trained by
    /// self-play (Tools/RL). Immutable once loaded, so threads can share it; each thread needs its own <see cref="Scratch"/>.
    /// <code>
    /// cards (hand, deck, discard piles, stage)  -> sum of learned vectors        (BagSize)
    /// each legend (card vector + its numbers)   -> two layers, summed per side    (2 x LegendOut)
    /// both + the globals                        -> Trunk1 -> Trunk2 -> win chance
    /// </code>
    /// </summary>
    public sealed class NeuralNet
    {
        const int Magic = 0x4C524254; // "TBRL"

        sealed class Layer
        {
            public int In, Out;
            public float[] W, B; // W: Out rows of In
        }

        public int BagSize { get; private set; }
        public int CardVector { get; private set; }
        float[] _bag;   // one row of BagSize per sparse entry
        float[] _bagBias;
        float[] _cards; // one row of CardVector per card slot
        Layer _legend1, _legend2, _trunk1, _trunk2, _out;

        public sealed class Scratch
        {
            internal readonly float[] Legend, L1, L2, Trunk, T1, T2;
            public readonly Observation Seen = new Observation();

            // Legends already worked out: a move changes one or two, the others come back in every position tried.
            const int Remembered = 128; // a power of 2
            readonly int _key, _size;
            readonly int[] _tag = new int[Remembered];
            readonly float[] _keys, _values;

            /// <summary>Where the legend now in <see cref="Legend"/> is (or goes) in <see cref="Values"/>; <paramref name="known"/> when it is already there.</summary>
            internal int Find(out bool known)
            {
                int hash = 17;
                for (int i = 0; i < _key; i++) hash = hash * 31 + BitConverter.SingleToInt32Bits(Legend[i]);
                hash ^= hash >> 15;
                if (hash == 0) hash = 1; // 0 marks an empty place
                int at = (hash ^ (hash >> 9)) & (Remembered - 1);
                known = _tag[at] == hash && Legend.AsSpan(0, _key).SequenceEqual(_keys.AsSpan(at * _key, _key));
                if (!known)
                {
                    _tag[at] = hash;
                    Array.Copy(Legend, 0, _keys, at * _key, _key);
                }
                return at * _size;
            }

            internal float[] Values => _values;

            public Scratch(NeuralNet net)
            {
                _key = Observation.LegendSize + 2;
                _size = net._legend2.Out;
                _keys = new float[Remembered * _key];
                _values = new float[Remembered * _size];
                Legend = new float[net._legend1.In];
                L1 = new float[net._legend1.Out];
                L2 = new float[net._legend2.Out];
                Trunk = new float[net._trunk1.In];
                T1 = new float[net._trunk1.Out];
                T2 = new float[net._trunk2.Out];
            }
        }

        public static NeuralNet Load(Stream stream)
        {
            using var r = new BinaryReader(stream);
            if (r.ReadInt32() != Magic) throw new InvalidDataException("Not a bot network.");
            int slots = r.ReadInt32(), legend = r.ReadInt32(), globals = r.ReadInt32();
            if (slots != Observation.CardSlots || legend != Observation.LegendSize || globals != Observation.GlobalSize)
                throw new InvalidDataException($"The network was trained for other cards or numbers ({slots}/{legend}/{globals}, " +
                    $"the game has {Observation.CardSlots}/{Observation.LegendSize}/{Observation.GlobalSize}): train it again.");
            var net = new NeuralNet { BagSize = r.ReadInt32(), CardVector = r.ReadInt32() };
            net._bag = Floats(r, Observation.Groups * slots * net.BagSize);
            net._bagBias = Floats(r, net.BagSize);
            net._cards = Floats(r, slots * net.CardVector);
            net._legend1 = ReadLayer(r);
            net._legend2 = ReadLayer(r);
            net._trunk1 = ReadLayer(r);
            net._trunk2 = ReadLayer(r);
            net._out = ReadLayer(r);
            return net;
        }

        static Layer ReadLayer(BinaryReader r)
        {
            var l = new Layer { In = r.ReadInt32(), Out = r.ReadInt32() };
            l.W = Floats(r, l.In * l.Out);
            l.B = Floats(r, l.Out);
            return l;
        }

        /// <summary>Weights are stored as half-size floats (16 bit).</summary>
        static float[] Floats(BinaryReader r, int n)
        {
            var v = new float[n];
            for (int i = 0; i < n; i++) v[i] = HalfToFloat(r.ReadUInt16());
            return v;
        }

        static float HalfToFloat(ushort h)
        {
            int sign = (h >> 15) & 1, exp = (h >> 10) & 31, man = h & 1023;
            double v = exp == 0 ? man * Math.Pow(2, -24) : (1 + man / 1024.0) * Math.Pow(2, exp - 15);
            return (float)(sign == 1 ? -v : v);
        }

        /// <summary>The viewer's chance to win as a log-odds number (0 = even).</summary>
        public float Judge(Observation x, Scratch s)
        {
            float[] trunk = s.Trunk;
            Array.Copy(_bagBias, trunk, BagSize);
            for (int i = 0; i < x.SparseCount; i++)
                AddScaled(_bag, x.SparseIndex[i] * BagSize, x.SparseValue[i], trunk, 0, BagSize);
            Relu(trunk, BagSize);

            int lo = _legend2.Out;
            Array.Clear(trunk, BagSize, 2 * lo);
            for (int i = 0; i < x.LegendCount; i++)
            {
                // The numbers first, as the key: they and the card decide the result.
                Array.Copy(x.Legends, i * Observation.LegendSize, s.Legend, 0, Observation.LegendSize);
                s.Legend[Observation.LegendSize] = x.LegendMine[i] ? 1 : 0;
                s.Legend[Observation.LegendSize + 1] = x.LegendSlot[i];
                int at = s.Find(out bool known);
                if (!known)
                {
                    Array.Copy(_cards, x.LegendSlot[i] * CardVector, s.Legend, 0, CardVector);
                    Array.Copy(x.Legends, i * Observation.LegendSize, s.Legend, CardVector, Observation.LegendSize);
                    s.Legend[CardVector + Observation.LegendSize] = x.LegendMine[i] ? 1 : 0;
                    Forward(_legend1, s.Legend, s.L1);
                    Forward(_legend2, s.L1, s.L2);
                    Array.Copy(s.L2, 0, s.Values, at, lo);
                }
                AddScaled(s.Values, at, 1, trunk, BagSize + (x.LegendMine[i] ? 0 : lo), lo);
            }
            Array.Copy(x.Globals, 0, trunk, BagSize + 2 * lo, Observation.GlobalSize);
            Forward(_trunk1, trunk, s.T1);
            Forward(_trunk2, s.T1, s.T2);
            return Dot(_out.W, 0, s.T2, _out.In) + _out.B[0];
        }

        static void Forward(Layer l, float[] input, float[] output)
        {
            for (int o = 0; o < l.Out; o++)
            {
                float v = Dot(l.W, o * l.In, input, l.In) + l.B[o];
                output[o] = v > 0 ? v : 0;
            }
        }

        static void Relu(float[] v, int n)
        {
            for (int i = 0; i < n; i++) if (v[i] < 0) v[i] = 0;
        }

#if NETCOREAPP
        static float Dot(float[] a, int ao, float[] b, int n)
        {
            var va = MemoryMarshal.Cast<float, Vector256<float>>(a.AsSpan(ao, n));
            var vb = MemoryMarshal.Cast<float, Vector256<float>>(b.AsSpan(0, n));
            Vector256<float> s0 = Vector256<float>.Zero, s1 = s0, s2 = s0, s3 = s0;
            int i = 0;
            if (Fma.IsSupported)
                for (; i + 4 <= va.Length && i + 4 <= vb.Length; i += 4)
                {
                    s0 = Fma.MultiplyAdd(va[i], vb[i], s0);
                    s1 = Fma.MultiplyAdd(va[i + 1], vb[i + 1], s1);
                    s2 = Fma.MultiplyAdd(va[i + 2], vb[i + 2], s2);
                    s3 = Fma.MultiplyAdd(va[i + 3], vb[i + 3], s3);
                }
            for (; i < va.Length; i++) s0 = Vector256.Add(s0, Vector256.Multiply(va[i], vb[i]));
            float total = Vector256.Sum(Vector256.Add(Vector256.Add(s0, s1), Vector256.Add(s2, s3)));
            for (i = va.Length * 8; i < n; i++) total += a[ao + i] * b[i];
            return total;
        }

        static void AddScaled(float[] from, int fo, float scale, float[] to, int to0, int n)
        {
            var vf = MemoryMarshal.Cast<float, Vector<float>>(from.AsSpan(fo, n));
            var vt = MemoryMarshal.Cast<float, Vector<float>>(to.AsSpan(to0, n));
            for (int i = 0; i < vf.Length; i++) vt[i] += vf[i] * scale;
            for (int i = vf.Length * Vector<float>.Count; i < n; i++) to[to0 + i] += from[fo + i] * scale;
        }
#else
        static float Dot(float[] a, int ao, float[] b, int n)
        {
            float s0 = 0, s1 = 0, s2 = 0, s3 = 0;
            int i = 0;
            for (; i + 4 <= n; i += 4)
            {
                s0 += a[ao + i] * b[i];
                s1 += a[ao + i + 1] * b[i + 1];
                s2 += a[ao + i + 2] * b[i + 2];
                s3 += a[ao + i + 3] * b[i + 3];
            }
            for (; i < n; i++) s0 += a[ao + i] * b[i];
            return s0 + s1 + s2 + s3;
        }

        static void AddScaled(float[] from, int fo, float scale, float[] to, int to0, int n)
        {
            for (int i = 0; i < n; i++) to[to0 + i] += from[fo + i] * scale;
        }
#endif
    }
}
