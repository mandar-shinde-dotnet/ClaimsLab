using Domain;

namespace Infrastructure;

public class ConsoleNotificationService : INotificationService
{
    public void Send(string message)
    {
        Console.WriteLine(message);
    }
}