namespace ERP.BuildingBlocks.Messaging;

public enum SagaStatus
{
    Started,
    InProgress,
    Compensating,
    Completed,
    Aborted
}

/// <summary>
/// V17.2 Durable Saga State Machine: theo dõi vòng đời Saga liên-service (Started -> InProgress -> Completed / Compensating -> Aborted).
/// </summary>
public sealed class OrderSagaStateMachine
{
    public Guid SagaId { get; }
    public Guid OrganizationId { get; }
    public string SagaType { get; }
    public string CorrelationRef { get; }
    public SagaStatus Status { get; private set; }
    public string CurrentStep { get; private set; }
    public string? LastError { get; private set; }
    public DateTime StartedAtUtc { get; }
    public DateTime UpdatedAtUtc { get; private set; }

    private OrderSagaStateMachine(Guid sagaId, Guid organizationId, string sagaType, string correlationRef)
    {
        SagaId = sagaId;
        OrganizationId = organizationId;
        SagaType = sagaType;
        CorrelationRef = correlationRef;
        Status = SagaStatus.Started;
        CurrentStep = "INIT";
        StartedAtUtc = DateTime.UtcNow;
        UpdatedAtUtc = StartedAtUtc;
    }

    public static OrderSagaStateMachine Start(Guid organizationId, string sagaType, string correlationRef, Guid? sagaId = null)
    {
        if (string.IsNullOrWhiteSpace(sagaType)) throw new ArgumentException("SagaType is required.", nameof(sagaType));
        if (string.IsNullOrWhiteSpace(correlationRef)) throw new ArgumentException("CorrelationRef is required.", nameof(correlationRef));
        return new OrderSagaStateMachine(sagaId ?? Guid.NewGuid(), organizationId, sagaType.Trim().ToUpperInvariant(), correlationRef.Trim());
    }

    public void Advance(string nextStep)
    {
        if (Status is SagaStatus.Completed or SagaStatus.Aborted or SagaStatus.Compensating)
            throw new InvalidOperationException($"Cannot advance saga in terminal/compensating state '{Status}'.");
        if (string.IsNullOrWhiteSpace(nextStep))
            throw new ArgumentException("Next step is required.", nameof(nextStep));
        Status = SagaStatus.InProgress;
        CurrentStep = nextStep.Trim().ToUpperInvariant();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void MarkCompensating(string reason)
    {
        if (Status is SagaStatus.Completed or SagaStatus.Aborted)
            throw new InvalidOperationException($"Cannot compensate saga already in '{Status}'.");
        Status = SagaStatus.Compensating;
        LastError = string.IsNullOrWhiteSpace(reason) ? "Saga compensation triggered." : reason.Trim();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Complete()
    {
        if (Status is SagaStatus.Compensating or SagaStatus.Aborted)
            throw new InvalidOperationException($"Cannot complete saga in state '{Status}'.");
        Status = SagaStatus.Completed;
        CurrentStep = "COMPLETED";
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Abort(string reason)
    {
        if (Status == SagaStatus.Completed)
            throw new InvalidOperationException("Cannot abort a completed saga.");
        Status = SagaStatus.Aborted;
        CurrentStep = "ABORTED";
        LastError = string.IsNullOrWhiteSpace(reason) ? LastError : reason.Trim();
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
