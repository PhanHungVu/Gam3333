using UnityEngine;

// Contracts the Combat system offers to the systems above it. Combat code talks to these
// interfaces only, so it never needs to know whether an actor is the player or an enemy.

// A body that moves under its own control (the player mech, an enemy). Lets combat, cameras
// and movement tell characters from scenery without knowing what kind of character it is.
public interface ICharacterBody
{
    Vector3 Velocity { get; }
}

// Can be shoved away from an attack: a melee push on an enemy, an enemy charge on the player.
public interface IKnockbackReceiver
{
    bool ApplyKnockback(Vector3 direction, float speed, float duration);
}

// An attacker whose melee strikes shove survivors and launch the bodies of kills (the player).
// CombatBlast asks the attacker for it when resolving a melee hit.
public interface IMeleeImpactSource
{
    bool TryMeleePush(CombatHealth victim, Vector3 incoming, out Vector3 push, out Vector3 killingLaunch);
    void PushSurvivor(CombatHealth victim, Vector3 push);
}

// Runs when its actor dies, before the corpse ragdoll is built (an enemy dropping its carried
// part, for example). The ragdoll hides the part that was dropped.
public interface IDeathDropHandler
{
    bool isActiveAndEnabled { get; }
    Part ResolveDeathDrop();
    Part DroppedCarriedPart { get; }
}
