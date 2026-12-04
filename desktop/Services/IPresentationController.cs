namespace BeamDeck.Desktop.Services;

public interface IPresentationController
{
    Task<PresentationState> GetStateAsync(CancellationToken ct = default);
    Task<CommandResult> ExecuteCommandAsync(string clientId, CommandRequest request, CancellationToken ct = default);
    Task<string?> EnsureSlideImageAsync(int index, CancellationToken ct = default);
    void OnClientDisconnected(string clientId);
    void CheckLaserInactivity();
}
