using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// A Zoo floor pad: step on it (any CharacterController) and press the interact key to use it.
// Subclasses give the label text and what happens on use.
public abstract class ZooPad : MonoBehaviour
{
    public KeyCode interactKey = KeyCode.F;
    [SerializeField] bool activated = false;
    Key inputKey;
    TMP_Text text;

    // The pad's label, shown on its child text.
    protected abstract string Prompt();
    protected abstract void Interact();

    protected virtual void Start()
    {
        Enum.TryParse(interactKey.ToString(), out inputKey);
        text = GetComponentInChildren<TMP_Text>();
        if (text != null) text.text = Prompt();
    }

    void Update()
    {
        if (activated && Keyboard.current != null && Keyboard.current[inputKey].wasPressedThisFrame) Interact();
    }

    void OnTriggerEnter(Collider other) { if (other is CharacterController) activated = true; }
    void OnTriggerExit(Collider other) { if (other is CharacterController) activated = false; }
}
