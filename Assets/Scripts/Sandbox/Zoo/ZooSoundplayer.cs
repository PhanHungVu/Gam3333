using UnityEngine;

// Zoo pad that plays a sound clip.
public class ZooSoundplayer : ZooPad
{
    public AudioClip clip;
    public float volume = 1f;
    AudioSource audioSource;

    protected override void Start()
    {
        audioSource = GetComponent<AudioSource>();
        base.Start();
    }

    protected override string Prompt() => clip != null
        ? "Step on me and press " + interactKey + "\n to play " + clip.name
        : "No Audio Clip Assigned";

    protected override void Interact()
    {
        if (clip == null || audioSource == null) return;
        Debug.Log("Playing sound: " + clip.name);
        audioSource.PlayOneShot(clip, volume);
    }
}
