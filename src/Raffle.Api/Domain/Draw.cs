namespace Raffle.Api.Domain;

public class Draw
{
    public Guid Id { get; set; }
    public Guid PrizeId { get; set; }
    public Guid AttendeeId { get; set; }
    public DateTimeOffset ConfirmedAt { get; set; }
}
