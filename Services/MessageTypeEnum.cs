namespace App.Services;

/// <summary>Presentation severity; a warning can still be a successful operation.</summary>
public enum MessageTypeEnum
{
    Success,
    Warning,
    Error
}
