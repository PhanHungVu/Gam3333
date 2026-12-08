// Zoo pad that returns to the main menu.
public class ZooBacktoMain : ZooPad
{
    public SceneManagerScript sceneManager;

    protected override string Prompt() => sceneManager != null ? "Back to Menu" : "No GameObject Assigned";

    protected override void Interact()
    {
        if (sceneManager != null) sceneManager.LoadScene("MainMenuScene");
    }
}
