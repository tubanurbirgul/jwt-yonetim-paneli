namespace YonetimPaneli.Models.ViewModels;

public class OturumlarViewModel
{
    public IReadOnlyList<YenilemeTokeni> Oturumlar { get; init; } = [];
    public Guid? MevcutAileId { get; init; }
}
