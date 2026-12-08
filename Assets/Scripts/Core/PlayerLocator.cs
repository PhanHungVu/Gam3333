using UnityEngine;

// The single way any system finds the local player (the object tagged "Player"), so enemies,
// spawners, navigation and mission objectives never need a player type or their own search.
public static class PlayerLocator
{
    public const string Tag = "Player";
    static Transform cached;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() => cached = null;

    // The active tagged player, or null. Remembers the last result while it stays valid.
    public static Transform Find()
    {
        if (cached != null && cached.gameObject.activeInHierarchy && cached.CompareTag(Tag)) return cached;
        var found = GameObject.FindWithTag(Tag);
        cached = found != null ? found.transform : null;
        return cached;
    }

    // For components that poll every frame: searches at most once per interval until a player is found.
    public static Transform Poll(ref Transform player, ref float nextSearch, float interval = .5f)
    {
        if (player != null || Time.unscaledTime < nextSearch) return player;
        nextSearch = Time.unscaledTime + interval;
        player = Find();
        return player;
    }
}
