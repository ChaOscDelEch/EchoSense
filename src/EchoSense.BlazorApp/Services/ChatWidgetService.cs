namespace EchoSense.BlazorApp.Services;

/// <summary>
/// Service for managing the global chat widget across all pages
/// </summary>
public interface IChatWidgetService
{
    /// <summary>
    /// Opens the chat widget with specific conversation context
    /// </summary>
    void OpenChat(Guid? conversationId, Guid? audioFileId, string? fileName, string? initialAnalysis);

    /// <summary>
    /// Closes the chat widget
    /// </summary>
    void CloseChat();

    /// <summary>
    /// Event triggered when chat should be opened
    /// </summary>
    event Action<Guid?, Guid?, string?, string?>? OnOpenChat;

    /// <summary>
    /// Event triggered when chat should be closed
    /// </summary>
    event Action? OnCloseChat;
}

public class ChatWidgetService : IChatWidgetService
{
    public event Action<Guid?, Guid?, string?, string?>? OnOpenChat;
    public event Action? OnCloseChat;

    public void OpenChat(Guid? conversationId, Guid? audioFileId, string? fileName, string? initialAnalysis)
    {
        OnOpenChat?.Invoke(conversationId, audioFileId, fileName, initialAnalysis);
    }

    public void CloseChat()
    {
        OnCloseChat?.Invoke();
    }
}
