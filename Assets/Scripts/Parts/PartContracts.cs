using UnityEngine;

// Contracts the Parts system offers to the systems above it.

// An actor that carries parts: anything with health (the player, enemies, dummies).
// A loose part rolls fresh loot stats; a part already carried by an actor keeps its authored values.
public interface IPartCarrier { }

// The visual rig of a weapon part. Sockets look up per-rig attachment corrections with it.
public interface IWeaponRig
{
    MechWeaponAnimationSet Animations { get; }
}

// A world-space pickup prompt that replaces the detector's own screen popups while it shows a part.
public interface IPickupPromptView
{
    bool isActiveAndEnabled { get; }
    bool HasView { get; }
}
