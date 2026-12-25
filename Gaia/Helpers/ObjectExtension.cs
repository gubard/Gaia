using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Gaia.Models;

namespace Gaia.Helpers;

public static class ObjectExtension
{
    // Below this number of (queries * target length) a plain vectorized linear IndexOf
    // is cheaper than building a hash lookup.
    private const int IndexLookupThreshold = 1024;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Option<T> ToOption<T>(this T? value)
        where T : class
    {
        return value is null ? Option<T>.None : new Option<T>(value);
    }

    public static Memory<T> Concat<T>(
        this IEnumerable<Memory<T>> source,
        params IEnumerable<Memory<T>> items
    )
    {
        Memory<T>[] array = [.. source, .. items];

        return ConcatCore(default, array);
    }

    public static Memory<T> Concat<T>(this Memory<T> source, params IEnumerable<Memory<T>> items)
    {
        return ConcatCore(source, Materialize(items));
    }

    public static Memory<T> Concat<T>(this ReadOnlyMemory<T> source, params Span<T> items)
    {
        var length = checked(source.Length + items.Length);

        if (length == 0)
        {
            return Memory<T>.Empty;
        }

        var result = GC.AllocateUninitializedArray<T>(length);
        source.Span.CopyTo(result);
        items.CopyTo(result.AsSpan(source.Length));

        return result;
    }

    public static Memory<T> Concat<T>(this IEnumerable<Memory<T>> source)
    {
        return ConcatCore(default, Materialize(source));
    }

    public static Memory<T> Concat<T>(this Memory<T>[] source)
    {
        return ConcatCore(default, source);
    }

    public static ReadOnlyMemory<T> AsReadOnlyMemory<T>(this IEnumerable<T> source)
    {
        return source.ToArray();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ReadOnlyMemory<T> AsReadOnlyMemory<T>(this T[] source)
    {
        return source;
    }

    public static Memory<TTaget> WhereAsMemory<TTaget>(
        this ReadOnlyMemory<TTaget> source,
        Func<TTaget, bool> selector
    )
    {
        var index = 0;
        var result = new TTaget[source.Length];

        foreach (var value in source.Span)
        {
            if (selector(value))
            {
                result[index] = value;
                index++;
            }
        }

        return result.AsMemory(0, index);
    }

    public static Memory<TTaget> WhereAsMemory<TTaget>(
        this Memory<TTaget> source,
        Func<TTaget, bool> selector
    )
    {
        var index = 0;
        var result = new TTaget[source.Length];

        foreach (var value in source.Span)
        {
            if (selector(value))
            {
                result[index] = value;
            }
        }

        return result.AsMemory(0, index);
    }

    public static Memory<TResult> SelectAsMemory<TTaget, TResult>(
        this ReadOnlyMemory<TTaget> source,
        Func<TTaget, TResult> selector
    )
    {
        return SelectCore(source.Span, selector);
    }

    public static Memory<TResult> SelectAsMemory<TTaget, TResult>(
        this Memory<TTaget> source,
        Func<TTaget, TResult> selector
    )
    {
        return SelectCore(source.Span, selector);
    }

    public static Memory<TResult> AsType<TTaget, TResult>(this Memory<TTaget> source)
        where TResult : class
    {
        var span = source.Span;

        if (span.IsEmpty)
        {
            return Memory<TResult>.Empty;
        }

        var result = new TResult[span.Length];
        var index = 0;

        foreach (var value in span)
        {
            if (value is TResult item)
            {
                result[index++] = item;
            }
        }

        return result.AsMemory(0, index);
    }

    public static Memory<T> Reverse<T>(this ReadOnlyMemory<T> source)
    {
        if (source.IsEmpty)
        {
            return Memory<T>.Empty;
        }

        var result = source.ToArray();
        result.AsSpan().Reverse();

        return result;
    }

    public static Memory<T> Reverse<T>(this Memory<T> source)
    {
        source.Span.Reverse();

        return source;
    }

    public static bool All<T>(this Span<T> source, Func<T, bool> predicate)
    {
        foreach (var t in source)
        {
            if (!predicate(t))
            {
                return false;
            }
        }

        return true;
    }

    public static bool Any<T>(this Span<T> source, Func<T, bool> predicate)
    {
        foreach (var t in source)
        {
            if (predicate(t))
            {
                return true;
            }
        }

        return false;
    }

    public static Span<int> SelectIndexOf(this Span<string> source, ReadOnlySpan<char> target)
    {
        if (source.IsEmpty)
        {
            return Span<int>.Empty;
        }

        var result = GC.AllocateUninitializedArray<int>(source.Length);

        for (var i = 0; i < result.Length; i++)
        {
            result[i] = target.IndexOf(source[i]);
        }

        return result;
    }

    public static Span<int> SelectIndexOf<T>(this Span<T> source, ReadOnlySpan<T> target)
    {
        return SelectIndexOfCore(source, target);
    }

    public static Span<int> SelectIndexOf<T>(this Span<T> source, Span<T> target)
    {
        return SelectIndexOfCore(source, target);
    }

    public static Span<int> SelectIndexOf<TTaget, TResult>(
        this Span<TTaget> source,
        Span<TResult> target,
        Func<TTaget, TResult> selector
    )
    {
        if (source.IsEmpty)
        {
            return Span<int>.Empty;
        }

        var result = GC.AllocateUninitializedArray<int>(source.Length);
        var lookup = new FirstIndexLookup<TResult>(target, source.Length);

        for (var i = 0; i < result.Length; i++)
        {
            result[i] = lookup.IndexOf(selector(source[i]));
        }

        return result;
    }

    public static Span<TResult> SelectAsSpan<TTaget, TResult>(
        this Span<TTaget> source,
        Func<TTaget, TResult> selector
    )
    {
        return SelectCore(source, selector).AsSpan();
    }

    public static Span<T> DistinctAsSpan<T>(this Span<T> source)
    {
        if (source.IsEmpty)
        {
            return Span<T>.Empty;
        }

        var result = source.ToArray();

        return result.AsSpan(0, DistinctInPlace(result));
    }

    public static Span<T> SelectManyAsSpan<T>(this Span<IEnumerable<T>> source)
    {
        return SelectManyCore(source);
    }

    public static Span<T> SelectManyAsSpan<T>(this Span<T[]> source)
    {
        if (source.IsEmpty)
        {
            return Span<T>.Empty;
        }

        var length = 0;

        foreach (var array in source)
        {
            length = checked(length + array.Length);
        }

        if (length == 0)
        {
            return Span<T>.Empty;
        }

        var result = GC.AllocateUninitializedArray<T>(length);
        var currentIndex = 0;

        foreach (var array in source)
        {
            array.AsSpan().CopyTo(result.AsSpan(currentIndex));
            currentIndex += array.Length;
        }

        return result;
    }

    public static Memory<T> SelectManyAsMemory<T>(this Memory<IEnumerable<T>> source)
    {
        return SelectManyCore(source.Span);
    }

    public static Memory<T> SelectManyAsMemory<T>(this Memory<Memory<T>> source)
    {
        return ConcatCore(default, source.Span);
    }

    public static Memory<T> SelectManyAsMemory<T>(this IEnumerable<Memory<T>> source)
    {
        return ConcatCore(default, Materialize(source));
    }

    public static Memory<T> Distinct<T>(this Memory<T> source)
    {
        if (source.Length <= 1)
        {
            return source;
        }

        var result = source.ToArray();

        return result.AsMemory(0, DistinctInPlace(result));
    }

    public static Memory<TResult> SelectAsMemory<TTaget, TResult>(
        this Span<TTaget> source,
        Func<TTaget, TResult> selector
    )
    {
        return SelectCore(source, selector);
    }

    public static Memory<T> Concat<T>(this T[] array, ReadOnlyMemory<T> other)
    {
        var length = checked(array.Length + other.Length);

        if (length == 0)
        {
            return Memory<T>.Empty;
        }

        var result = GC.AllocateUninitializedArray<T>(length);
        Array.Copy(array, result, array.Length);
        other.Span.CopyTo(result.AsSpan(array.Length));

        return result;
    }

    public static Memory<T> ConcatAsMemory<T>(this IEnumerable<T> source, Memory<T> memory)
    {
        var items = source as ICollection<T> ?? source.ToArray();
        var length = checked(items.Count + memory.Length);

        if (length == 0)
        {
            return Memory<T>.Empty;
        }

        var result = GC.AllocateUninitializedArray<T>(length);
        items.CopyTo(result, 0);
        memory.Span.CopyTo(result.AsSpan(items.Count));

        return result;
    }

    public static Memory<T> ConcatAsMemory<T>(this Memory<T> source, IEnumerable<T> memory)
    {
        var items = memory as ICollection<T> ?? memory.ToArray();
        var length = checked(source.Length + items.Count);

        if (length == 0)
        {
            return Memory<T>.Empty;
        }

        var result = GC.AllocateUninitializedArray<T>(length);
        source.Span.CopyTo(result);
        items.CopyTo(result, source.Length);

        return result;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static T[] SetItem<T>(this T[] array, int index, T value)
    {
        array[index] = value;

        return array;
    }

    public static int Sum<T>(this ReadOnlySpan<T> span, Func<T, int> selector)
    {
        var sum = 0;

        foreach (var item in span)
        {
            sum += selector(item);
        }

        return sum;
    }

    public static int Sum<T>(this Memory<T> source, Func<T, int> selector)
    {
        return Sum(source.Span, selector);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ReadOnlyMemory<T> ToReadOnlyMemory<T>(this T[] array)
    {
        return array;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static T ThrowIfNullStruct<T>(
        this T? obj,
        [CallerArgumentExpression(nameof(obj))] string paramName = ""
    )
        where T : struct
    {
        if (!obj.HasValue)
        {
            ThrowArgumentNull(paramName);
        }

        return obj.GetValueOrDefault();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static T ThrowIfNull<T>(
        this T? obj,
        [CallerArgumentExpression(nameof(obj))] string paramName = ""
    )
    {
        if (obj is null)
        {
            ThrowArgumentNull(paramName);
        }

        return obj;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static T? As<T>(this object? obj)
        where T : class
    {
        return obj as T;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static T Cast<T>(this object obj)
        where T : class
    {
        return (T)obj;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<T> ToEnumerable<T>(this T obj)
        where T : class
    {
        return [obj];
    }

    [DoesNotReturn]
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowArgumentNull(string paramName)
    {
        throw new ArgumentNullException(paramName);
    }

    private static Memory<T>[] Materialize<T>(IEnumerable<Memory<T>> source)
    {
        return source as Memory<T>[] ?? source.ToArray();
    }

    private static TResult[] SelectCore<TSource, TResult>(
        ReadOnlySpan<TSource> source,
        Func<TSource, TResult> selector
    )
    {
        if (source.IsEmpty)
        {
            return [];
        }

        var result = new TResult[source.Length];

        for (var i = 0; i < result.Length; i++)
        {
            result[i] = selector(source[i]);
        }

        return result;
    }

    private static Memory<T> ConcatCore<T>(Memory<T> head, ReadOnlySpan<Memory<T>> tail)
    {
        var length = head.Length;

        foreach (var item in tail)
        {
            length = checked(length + item.Length);
        }

        if (length == 0)
        {
            return Memory<T>.Empty;
        }

        var result = GC.AllocateUninitializedArray<T>(length);
        head.Span.CopyTo(result);
        var currentIndex = head.Length;

        foreach (var item in tail)
        {
            item.Span.CopyTo(result.AsSpan(currentIndex));
            currentIndex += item.Length;
        }

        return result;
    }

    private static T[] SelectManyCore<T>(ReadOnlySpan<IEnumerable<T>> source)
    {
        if (source.IsEmpty)
        {
            return [];
        }

        // Sequences whose count is unknown are materialized once; everything else
        // is copied straight into the result without intermediate arrays.
        T[]?[]? materialized = null;
        var length = 0;

        for (var i = 0; i < source.Length; i++)
        {
            var sequence = source[i];

            if (!sequence.TryGetNonEnumeratedCount(out var count))
            {
                var array = sequence.ToArray();
                (materialized ??= new T[source.Length][])[i] = array;
                count = array.Length;
            }

            length = checked(length + count);
        }

        if (length == 0)
        {
            return [];
        }

        var result = new T[length];
        var currentIndex = 0;

        for (var i = 0; i < source.Length; i++)
        {
            if (materialized?[i] is { } array)
            {
                array.AsSpan().CopyTo(result.AsSpan(currentIndex));
                currentIndex += array.Length;

                continue;
            }

            switch (source[i])
            {
                case T[] items:
                    items.AsSpan().CopyTo(result.AsSpan(currentIndex));
                    currentIndex += items.Length;

                    break;
                case List<T> list:
                    CollectionsMarshal.AsSpan(list).CopyTo(result.AsSpan(currentIndex));
                    currentIndex += list.Count;

                    break;
                case ICollection<T> collection:
                    collection.CopyTo(result, currentIndex);
                    currentIndex += collection.Count;

                    break;
                default:
                    foreach (var item in source[i])
                    {
                        result[currentIndex++] = item;
                    }

                    break;
            }
        }

        return result;
    }

    // Removes duplicates in place keeping the first occurrence order; returns the new length.
    private static int DistinctInPlace<T>(T[] array)
    {
        if (array.Length <= 1)
        {
            return array.Length;
        }

        var comparer = EqualityComparer<T>.Default;
        var count = 0;

        if (array.Length <= 16)
        {
            for (var i = 0; i < array.Length; i++)
            {
                var value = array[i];

                if (array.AsSpan(0, count).IndexOf(value, comparer) < 0)
                {
                    array[count++] = value;
                }
            }

            return count;
        }

        var seen = new HashSet<T>(array.Length, comparer);

        for (var i = 0; i < array.Length; i++)
        {
            var value = array[i];

            if (seen.Add(value))
            {
                array[count++] = value;
            }
        }

        return count;
    }

    private static int[] SelectIndexOfCore<T>(ReadOnlySpan<T> source, ReadOnlySpan<T> target)
    {
        if (source.IsEmpty)
        {
            return [];
        }

        var result = GC.AllocateUninitializedArray<int>(source.Length);
        var lookup = new FirstIndexLookup<T>(target, source.Length);

        for (var i = 0; i < result.Length; i++)
        {
            result[i] = lookup.IndexOf(source[i]);
        }

        return result;
    }

    // Null keys never reach the dictionary: they are tracked via _nullIndex.
#pragma warning disable CS8714
    private readonly ref struct FirstIndexLookup<T>
    {
        private readonly ReadOnlySpan<T> _target;
        private readonly Dictionary<T, int>? _map;
        private readonly int _nullIndex;

        public FirstIndexLookup(ReadOnlySpan<T> target, int queryCount)
        {
            _target = target;
            _nullIndex = -1;

            if ((long)queryCount * target.Length <= IndexLookupThreshold)
            {
                return;
            }

            _map = new Dictionary<T, int>(target.Length);

            for (var i = 0; i < target.Length; i++)
            {
                var value = target[i];

                if (value is null)
                {
                    if (_nullIndex < 0)
                    {
                        _nullIndex = i;
                    }

                    continue;
                }

                _map.TryAdd(value, i);
            }
        }

        public int IndexOf(T value)
        {
            if (_map is null)
            {
                return _target.IndexOf(value);
            }

            if (value is null)
            {
                return _nullIndex;
            }

            return _map.TryGetValue(value, out var index) ? index : -1;
        }
    }
#pragma warning restore CS8714
}
