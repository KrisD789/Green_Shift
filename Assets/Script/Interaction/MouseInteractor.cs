using UnityEngine;

public class MouseInteractor : MonoBehaviour
{
    [SerializeField] private LayerMask interactableLayer; // เลือก Layer ที่คลิกได้ (กันคลิกทะลุกำแพง)

    private void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 100f, interactableLayer))
            {
                if (hit.collider.TryGetComponent(out IInteractable target))
                {
                    target.Interact();
                }
            }
        }
    }
}