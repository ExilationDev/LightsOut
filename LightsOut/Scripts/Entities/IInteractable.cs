namespace LightsOut.Scripts.Entities;

public interface IInteractable
{
    bool IsHighlighted { get; set; }
    bool CanInteract { get; }
    float InteractionRange { get; }

    void Interact(Player player);
}
