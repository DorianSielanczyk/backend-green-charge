namespace GreenCharge.API.DTOs;

public record ReservedSlotResponse(DateTimeOffset StartsAt, DateTimeOffset EndsAt, bool IsMine);
