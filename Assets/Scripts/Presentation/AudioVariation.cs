using UnityEngine;

// Shared rules for varied one-shot sounds, so repeated hits never sound identical.
public static class AudioVariation
{
    // Pitch range for a hit: up to a quarter higher or lower.
    public const float MinimumPitch = .75f, MaximumPitch = 1.25f;

    public static float RandomPitch() => Random.Range(MinimumPitch, MaximumPitch);

    // One of the assigned clips at random; unassigned slots never take part. Null when none are set.
    public static AudioClip PickAny(AudioClip first, AudioClip second, AudioClip third)
    {
        int count = (first != null ? 1 : 0) + (second != null ? 1 : 0) + (third != null ? 1 : 0);
        if (count == 0) return null;
        int pick = Random.Range(0, count);
        if (first != null && pick-- == 0) return first;
        if (second != null && pick-- == 0) return second;
        return third;
    }
}
