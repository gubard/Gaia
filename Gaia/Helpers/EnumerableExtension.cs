using System.Runtime.CompilerServices;

namespace Gaia.Helpers;

public static class EnumerableExtension
{
    public static Memory<T> WhereNotNullAsMemory<T>(this Memory<T?> memory)
        where T : class
    {
        var result = new Memory<T>(new T[memory.Length]);
        var currentIndex = 0;

        for (var i = 0; i < memory.Length; i++)
        {
            var item = memory.Span[i];

            if (item is null)
            {
                continue;
            }

            result.Span[currentIndex] = item;
            currentIndex++;
        }

        return result.Slice(0, currentIndex);
    }

    public static IEnumerable<T> WhereNotNull<T>(this IEnumerable<T?> enumerable)
        where T : class
    {
        foreach (var item in enumerable)
        {
            if (item is null)
            {
                continue;
            }

            yield return item;
        }
    }

    public static IEnumerable<T> WhereNotNullStruct<T>(this IEnumerable<T?> enumerable)
        where T : struct
    {
        foreach (var item in enumerable)
        {
            if (item is null)
            {
                continue;
            }

            yield return item.Value;
        }
    }

    public static IEnumerable<T> ForEach<T>(this IEnumerable<T> enumerable, Action<T> action)
    {
        foreach (var item in enumerable)
        {
            action(item);

            yield return item;
        }
    }

    public static ConfiguredValueTaskAwaitable<IEnumerable<T>> ToEnumerableAsync<T>(
        this ConfiguredCancelableAsyncEnumerable<T> enumerable
    )
    {
        return enumerable.ToEnumerableCore().ConfigureAwait(false);
    }

    private static async ValueTask<IEnumerable<T>> ToEnumerableCore<T>(
        this ConfiguredCancelableAsyncEnumerable<T> enumerable
    )
    {
        var result = new List<T>();

        await foreach (var item in enumerable)
        {
            result.Add(item);
        }

        return result;
    }

    public static ConfiguredValueTaskAwaitable<T[]> ToArrayAsync<T>(
        this ConfiguredCancelableAsyncEnumerable<T> enumerable
    )
    {
        return enumerable.ToArrayCore().ConfigureAwait(false);
    }

    private static async ValueTask<T[]> ToArrayCore<T>(
        this ConfiguredCancelableAsyncEnumerable<T> enumerable
    )
    {
        var result = new List<T>();

        await foreach (var item in enumerable)
        {
            result.Add(item);
        }

        return [.. result];
    }
}
