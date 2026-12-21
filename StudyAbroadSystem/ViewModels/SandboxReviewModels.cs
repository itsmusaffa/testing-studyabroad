using StudyAbroadSystem.Models;

namespace StudyAbroadSystem.ViewModels;

// Read-only, minimal internal data; this is not a payment or settlement state.
public sealed class SandboxReviewRow
{
    public long IntentId { get; init; }
    public int BookingId { get; init; }
    public string TransactionId { get; init; } = "";
    public long AmountPaisa { get; init; }
    public BookingStatus BookingStatus { get; init; }
    public bool SnapshotDoesNotMatchBooking { get; init; }
    public bool RateDecisionChanged { get; init; }
    public bool SnapshotAmountMismatch { get; init; }
    public bool StudentCurrentlyIneligible { get; init; }
    public bool TutorCurrentlyIneligible { get; init; }
    public bool BookingStartPassed { get; init; }
    public DateTimeOffset? ClaimedAtUtc { get; init; }
    public bool EvidenceRecorded { get; init; }
}

public sealed class SandboxReviewPage
{
    public List<SandboxReviewRow> Rows { get; init; } = [];
    public long? NextBeforeId { get; init; }
}
