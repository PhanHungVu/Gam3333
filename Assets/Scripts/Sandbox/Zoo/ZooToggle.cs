using UnityEngine;

// Zoo pad that shows or hides an object.
public class ZooToggle : ZooPad
{
    public GameObject toggleObject;

    protected override void Start()
    {
        base.Start();
        if (toggleObject != null) toggleObject.SetActive(false);
    }

    protected override string Prompt() => toggleObject != null
        ? "Step on me and press " + interactKey + "\n to toggle " + toggleObject.name
        : "No GameObject Assigned";

    protected override void Interact()
    {
        if (toggleObject == null) return;
        Debug.Log("Toggling " + toggleObject.name);
        toggleObject.SetActive(!toggleObject.activeSelf);
    }
}
