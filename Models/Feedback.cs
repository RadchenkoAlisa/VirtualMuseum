namespace VirtualMuseum.Models;

public class Feedback
{
    public int Id { get; set; }
    public int VisitorId { get; set; }
    public string Name { get; set; } = "";
    public string Message { get; set; } = "";
    public int Rating { get; set; } = 5;
    public DateTime Date { get; set; } = DateTime.Now;
}
