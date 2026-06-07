namespace BabeMacro.Core.Models;

public readonly record struct ClientPoint(int X, int Y)
{
    public static ClientPoint Empty { get; } = new(0, 0);
}

public readonly record struct ClientSize(int Width, int Height)
{
    public bool IsEmpty => Width <= 0 || Height <= 0;
}

public readonly record struct ClientRect(int X, int Y, int Width, int Height)
{
    public static ClientRect Empty { get; } = new(0, 0, 0, 0);

    public int Right => X + Width;
    public int Bottom => Y + Height;
    public bool IsEmpty => Width <= 0 || Height <= 0;

    public ClientPoint Center => new(X + Width / 2, Y + Height / 2);

    public ClientRect Clamp(ClientSize size)
    {
        var x = Math.Clamp(X, 0, Math.Max(0, size.Width - 1));
        var y = Math.Clamp(Y, 0, Math.Max(0, size.Height - 1));
        var width = Math.Clamp(Width, 1, Math.Max(1, size.Width - x));
        var height = Math.Clamp(Height, 1, Math.Max(1, size.Height - y));
        return new ClientRect(x, y, width, height);
    }
}
