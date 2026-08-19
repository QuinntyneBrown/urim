namespace Raffle.Api.Domain;

public class Attendee
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public required string PhoneNumber { get; set; }
    public required string Background { get; set; }
    public DateTimeOffset JoinedAt { get; set; }
    public AttendeeStatus Status { get; set; } = AttendeeStatus.Active;
}
