namespace ERP.BuildingBlocks.Messaging
{
    public class OutboxMessage
    {
        public long OutboxMessageId { get; set; }
        public Guid MessageId { get; set; } = Guid.NewGuid();
        public string EventName { get; set; } = string.Empty;
        public string? AggregateType { get; set; }
        public string? AggregateId { get; set; }
        public Guid? CorrelationId { get; set; }
        public string Payload { get; set; } = "{}";
        public DateTime OccurredOnUtc { get; set; } = DateTime.UtcNow;
        public string Status { get; set; } = "Pending";
    }

    public class InboxMessage
    {
        public long InboxMessageId { get; set; }
        public Guid MessageId { get; set; }
        public string EventName { get; set; } = string.Empty;
        public string ConsumerName { get; set; } = string.Empty;
        public string? Payload { get; set; }
        public DateTime ReceivedOnUtc { get; set; } = DateTime.UtcNow;
        public string Status { get; set; } = "Processed";
    }
}
