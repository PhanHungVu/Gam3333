using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Something that can end gameplay in its scene (the mission outcome, for example).
public interface IGameplayLock
{
    bool LocksGameplay { get; }
}

// The pause menu the local player opens with Escape. Toggle returns true when it handled the key.
public interface IPauseMenu
{
    bool Toggle();
}

// The one place lower systems ask "may gameplay run right now?". Higher layers (mission flow,
// pause UI) register themselves here, so Combat, Weapons, Player and Enemy never reference them.
public static class GameplayGate
{
    static readonly Dictionary<Scene, IGameplayLock> sceneLocks = new Dictionary<Scene, IGameplayLock>();
    static Func<bool> pauseSource;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() => sceneLocks.Clear();

    public static void RegisterSceneLock(Scene scene, IGameplayLock gameplayLock)
    {
        if (gameplayLock != null) sceneLocks[scene] = gameplayLock;
    }

    public static void UnregisterSceneLock(Scene scene, IGameplayLock gameplayLock)
    {
        if (sceneLocks.TryGetValue(scene, out var current) && ReferenceEquals(current, gameplayLock)) sceneLocks.Remove(scene);
    }

    // True once the scene's gameplay has ended (mission won or lost).
    public static bool IsSceneLocked(Scene scene)
        => sceneLocks.TryGetValue(scene, out var gameplayLock) && Alive(gameplayLock) && gameplayLock.LocksGameplay;

    // The pause UI reports whether it currently swallows gameplay input (open, or released this frame)
    // and, optionally, whether it is open right now.
    public static void SetPauseSource(Func<bool> blocksGameplay, Func<bool> isOpen = null)
    {
        pauseSource = blocksGameplay;
        pauseOpenSource = isOpen;
    }
    public static bool IsPaused => pauseSource != null && pauseSource();
    public static bool IsPauseMenuOpen => pauseOpenSource != null && pauseOpenSource();
    static Func<bool> pauseOpenSource;

    // Unity objects behind an interface compare by reference; check for destroyed objects explicitly.
    public static bool Alive(object value) => value is Object unityObject ? unityObject != null : value != null;
}
