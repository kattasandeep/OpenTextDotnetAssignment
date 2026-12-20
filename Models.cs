public record Document(int Id, string FileName);

public delegate Task ProcessDocumentDelegate(Document document);

public class DocumentEventArgs : EventArgs
{
    public int DocumentId { get; init; }
    public DateTime Timestamp { get; init; }
}

public interface IDocumentProcessingQueue
{
    void Enqueue(Document document);
    Task StartAsync();
    void Stop();
}
