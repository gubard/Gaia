using Gaia.Models;

namespace Gaia.Helpers;

public static class TypeHelper
{
    private static readonly Dictionary<Type, TypeInfo> TypeInfoCache = [];

    public static TypeInfo GetInfo(Type type)
    {
        return TypeInfoCache.GetOrAdd(type, t => new TypeInfo(t));
    }
}

public static class TypeHelper<T>
{
    public static readonly TypeInfo Info = new TypeInfo(typeof(T));
}
