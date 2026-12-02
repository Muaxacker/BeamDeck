using System.Security.Cryptography;

namespace BeamDeck.Desktop.Services;

public sealed class PairingService
{
    private readonly object _lock = new();
    private string _currentToken;
    private DateTimeOffset _createdAt;

    public event Action<string>? TokenRotated;

    public PairingService(string? initialToken = null)
    {
        _currentToken = string.IsNullOrWhiteSpace(initialToken) ? GenerateToken() : initialToken;
        _createdAt = DateTimeOffset.UtcNow;
    }

    public string CurrentToken
    {
        get { lock (_lock) return _currentToken; }
    }

    public DateTimeOffset CreatedAt
    {
        get { lock (_lock) return _createdAt; }
    }

    public bool ValidateToken(string? candidate)
    {
        if (string.IsNullOrWhiteSpace(candidate))
            return false;

        lock (_lock)
        {
            var expectedBytes = System.Text.Encoding.UTF8.GetBytes(_currentToken);
            var actualBytes = System.Text.Encoding.UTF8.GetBytes(candidate);
            return CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
        }
    }

    public string RotateToken()
    {
        string next;
        lock (_lock)
        {
            next = GenerateToken();
            _currentToken = next;
            _createdAt = DateTimeOffset.UtcNow;
        }
        AppLogger.Info("Pairing", "Pairing token rotated.");
        TokenRotated?.Invoke(next);
        return next;
    }

    private static string GenerateToken() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
}
