namespace ArchiViewer.Geometry.Primitives;

/// <summary>
/// Vecteur 2D. Les opérations reproduisent exactement celles de System.Windows.Vector
/// (division par multiplication de l’inverse, normalisation en deux temps) pour que les
/// tracés restent identiques au pixel près à ceux de l’ancienne application.
/// </summary>
public readonly record struct Vector2D(double X, double Y)
{
    public static Vector2D UnitX { get; } = new(1, 0);

    public double Length => Math.Sqrt(X * X + Y * Y);

    public double LengthSquared => X * X + Y * Y;

    /// <summary>Vecteur unitaire de même direction (NaN pour un vecteur nul, comme WPF).</summary>
    public Vector2D Normalized()
    {
        var scaled = this / Math.Max(Math.Abs(X), Math.Abs(Y));
        return scaled / scaled.Length;
    }

    /// <summary>Perpendiculaire obtenue par rotation d’un quart de tour (-Y, X).</summary>
    public Vector2D Perpendicular() => new(-Y, X);

    public static double Dot(Vector2D first, Vector2D second) => first.X * second.X + first.Y * second.Y;

    public static Vector2D operator +(Vector2D first, Vector2D second) => new(first.X + second.X, first.Y + second.Y);

    public static Vector2D operator -(Vector2D first, Vector2D second) => new(first.X - second.X, first.Y - second.Y);

    public static Vector2D operator -(Vector2D vector) => new(-vector.X, -vector.Y);

    public static Vector2D operator *(Vector2D vector, double scalar) => new(vector.X * scalar, vector.Y * scalar);

    public static Vector2D operator *(double scalar, Vector2D vector) => vector * scalar;

    public static Vector2D operator /(Vector2D vector, double scalar) => vector * (1.0 / scalar);
}
