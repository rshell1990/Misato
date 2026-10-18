using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Trigger volume at the end of the tutorial run. Once the player has been
/// introduced to every control it sends them on to the next area; until then
/// it stays inert so nobody skips the tour by running to the end.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public sealed class TutorialExit : MonoBehaviour
{
    [Tooltip("Scene loaded when the finished player reaches the exit. Leave empty to do nothing.")]
    public string nextScene = "SampleScene";

    private bool triggered;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (triggered)
            return;
        if (other.GetComponentInParent<Player>() == null)
            return;

        TutorialDirector director = other.GetComponentInParent<TutorialDirector>();
        if (director == null || !director.IsComplete)
            return;

        triggered = true;
        if (string.IsNullOrEmpty(nextScene))
            return;

        if (Application.CanStreamedLevelBeLoaded(nextScene))
            SceneManager.LoadScene(nextScene);
        else
            Debug.LogError($"Cannot load '{nextScene}': add it to the enabled build scenes.", this);
    }
}
