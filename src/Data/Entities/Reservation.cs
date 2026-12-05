namespace GreenCharge.API.Data.Entities;

public class Reservation
{
    public long Id { get; set; }
    public long ChargerId { get; set; }
    public required string UserId { get; set; }
    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset EndsAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public Charger Charger { get; set; } = null!;
}
