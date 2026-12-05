namespace GreenCharge.API.Data.Entities;

public class Charger
{
    public long Id { get; set; }
    public required string Name { get; set; }
    public required string Location { get; set; }

    public List<Reservation> Reservations { get; set; } = [];
}
