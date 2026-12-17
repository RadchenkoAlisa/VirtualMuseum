namespace VirtualMuseum.Models;

public class Visitor
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Login { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public DateTime RegisteredAt { get; set; } = DateTime.Now;
    public List<int> FavoriteExhibitIds { get; set; } = new();
    public List<int> PlannedTourIds { get; set; } = new();
    public List<int> VisitedExhibitIds { get; set; } = new();
}
