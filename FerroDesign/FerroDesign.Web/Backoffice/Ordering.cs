namespace FerroDesign.Web.Backoffice;

/// <summary>Saves the order in which a list was arranged on screen.</summary>
public static class Ordering
{
    /// <param name="current">Everything in the list, in its present order.</param>
    /// <param name="ids">The new order. Unknown ids are ignored; items that are not mentioned stay behind, in their present order.</param>
    public static void Apply<T>(IReadOnlyList<T> current, IReadOnlyList<int> ids, Func<T, int> id, Action<T, int> setPosition)
    {
        var mentioned = ids.Distinct().SelectMany(wanted => current.Where(item => id(item) == wanted)).ToList();
        var position = 0;
        foreach (var item in mentioned.Concat(current.Except(mentioned)))
        {
            setPosition(item, position++);
        }
    }
}
