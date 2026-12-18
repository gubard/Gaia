namespace Gaia.Models;

public readonly record struct TypeInfo
{
    public TypeInfo(Type type)
    {
        Name = type.Name;
    }

    public readonly string Name;
}
