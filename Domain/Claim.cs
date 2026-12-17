namespace Domain;

public class Claim
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Reference { get; set; } = "";
    public decimal Amount { get; set; }
    public string Status { get; private set; } = "Pending";
    public Guid Version { get; private set; } = Guid.NewGuid();
    public Guid? SubmittedByUserId { get; set; }
    public AppUser? SubmittedByUser { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public bool Decide(bool approve)
    {
        if (Status != "Pending")
        return false;

        Status = approve ? "Approved" : "Rejected";
        Version = Guid.NewGuid();
        return true;
    }
}