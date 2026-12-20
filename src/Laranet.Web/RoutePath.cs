namespace Laranet.Web;

internal static class RoutePath
{
    public static string Combine(string prefix, string pattern)
    {
        var left = prefix.TrimEnd('/');
        var right = pattern.TrimStart('/');

        if (left.Length == 0)
        {
            return "/" + right;
        }

        return right.Length == 0 ? left : $"{left}/{right}";
    }
}
