using UnityEngine;
using UnityEngine.Events;

public class ClaickTricker : MonoBehaviour, IInteractable
{
    public UnityEvent OnClicked;

    public void Interact()
    {
        OnClicked?.Invoke();
    }
}
