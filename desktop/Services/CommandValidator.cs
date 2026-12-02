using System.Text.Json;

namespace BeamDeck.Desktop.Services;

public sealed record CommandRequest(
    string? CommandId,
    string Action,
    int? Slide,
    int Dx,
    int Dy,
    bool? Active,
    int? Size);

public sealed record CommandResult(
    string Type,
    string? CommandId,
    bool Success,
    string Message)
{
    public static CommandResult Ok(string? commandId, string message) =>
        new("command_result", commandId, true, message);

    public static CommandResult Fail(string? commandId, string message) =>
        new("command_result", commandId, false, message);
}

public static class CommandValidator
{
    private static readonly HashSet<string> AllowedActions = new(StringComparer.Ordinal)
    {
        "next", "prev", "start", "startCurrent", "end", "first",
        "blackScreen", "goto", "laserToggle", "laserMove", "laserSize",
        "leftClick", "rightClick"
    };

    public static bool TryParseAndValidate(string json, out CommandRequest? request, out string error)
    {
        request = null;
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(json))
        {
            error = "Empty command payload.";
            return false;
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                error = "Command payload must be a JSON object.";
                return false;
            }

            var root = doc.RootElement;
            string? commandId = null;
            if (root.TryGetProperty("commandId", out var idProp) && idProp.ValueKind == JsonValueKind.String)
            {
                commandId = idProp.GetString();
                if (commandId is { Length: > 64 })
                {
                    error = "commandId exceeds 64 characters.";
                    return false;
                }
            }

            if (!root.TryGetProperty("action", out var actionProp) || actionProp.ValueKind != JsonValueKind.String)
            {
                error = "Missing or invalid 'action' field.";
                return false;
            }

            var action = actionProp.GetString() ?? string.Empty;
            if (!AllowedActions.Contains(action))
            {
                error = $"Unknown action '{action}'.";
                return false;
            }

            int? slide = null;
            if (root.TryGetProperty("slide", out var slideProp) && slideProp.ValueKind != JsonValueKind.Null)
            {
                if (!slideProp.TryGetInt32(out var sVal) || sVal < 1 || sVal > 10000)
                {
                    error = "Slide index must be an integer between 1 and 10000.";
                    return false;
                }
                slide = sVal;
            }

            if (action == "goto" && !slide.HasValue)
            {
                error = "'goto' requires a valid 'slide' number.";
                return false;
            }

            int dx = 0, dy = 0;
            if (root.TryGetProperty("dx", out var dxProp) && dxProp.ValueKind != JsonValueKind.Null)
            {
                if (!dxProp.TryGetInt32(out dx) || dx < -500 || dx > 500)
                {
                    error = "dx must be between -500 and 500.";
                    return false;
                }
            }
            if (root.TryGetProperty("dy", out var dyProp) && dyProp.ValueKind != JsonValueKind.Null)
            {
                if (!dyProp.TryGetInt32(out dy) || dy < -500 || dy > 500)
                {
                    error = "dy must be between -500 and 500.";
                    return false;
                }
            }

            bool? active = null;
            if (root.TryGetProperty("active", out var actProp) && actProp.ValueKind != JsonValueKind.Null)
            {
                if (actProp.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                {
                    error = "'active' must be a boolean.";
                    return false;
                }
                active = actProp.GetBoolean();
            }

            int? size = null;
            if (root.TryGetProperty("size", out var sizeProp) && sizeProp.ValueKind != JsonValueKind.Null)
            {
                if (!sizeProp.TryGetInt32(out var szVal) || szVal < 16 || szVal > 96)
                {
                    error = "Laser size must be between 16 and 96.";
                    return false;
                }
                size = szVal;
            }

            request = new CommandRequest(commandId, action, slide, dx, dy, active, size);
            return true;
        }
        catch (JsonException)
        {
            error = "Malformed JSON payload.";
            return false;
        }
    }
}
