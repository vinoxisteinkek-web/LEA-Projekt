using TMPro;
using UnityEngine;

public class PlayerInteractionScript : MonoBehaviour
{
    public TextMeshProUGUI interactText;

    private InteractableScript currentInteractable;

    private void Start()
    {
        interactText.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (currentInteractable != null)
        {
            if (InputBindings.GetDown(GameAction.Interact))
            {
                currentInteractable.Interact();
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        InteractableScript interactable = other.GetComponent<InteractableScript>();

        if (interactable != null)
        {
            if (interactable.CanInteract())
            {
                currentInteractable = interactable;

                interactText.text = InputBindings.FormatPrompt(Loc.Get(interactable.interactionText));
                interactText.gameObject.SetActive(true);
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        InteractableScript interactable = other.GetComponent<InteractableScript>();

        if (interactable != null && currentInteractable == interactable)
        {
            ClearInteraction();
        }
    }

    // Interaktion manuell beenden
    public void ClearInteraction()
    {
        currentInteractable = null;
        interactText.gameObject.SetActive(false);
    }
}