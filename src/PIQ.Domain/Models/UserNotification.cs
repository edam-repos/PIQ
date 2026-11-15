namespace PIQ.Domain.Models;

/// <summary>
/// A notification the platform asks a person to see (WI-0029). Recalibrations that change what an opportunity means
/// must not land silently inside a score, so a material event produces one of these rows and the API exposes it.
/// </summary>
/// <remarks>
/// The notification carries the recalibration it came from, so "why am I being told this" is answered by the same
/// record that explains the score movement. Reading it is recorded — with an instant and a reader — because a
/// notification nobody saw is not a notification.
/// </remarks>
public class UserNotification
{
    /// <summary>Authoritative identifier for the notification.</summary>
    public Guid NotificationId { get; set; }

    /// <summary>Opportunity the notification concerns.</summary>
    public Guid OpportunityId { get; set; }

    /// <summary>Recalibration that produced the notification, when one did.</summary>
    public Guid? RecalibrationId { get; set; }

    /// <summary>Short headline shown in a list.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Full text explaining what changed and why.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>Severity classification of the notification.</summary>
    public string Severity { get; set; } = string.Empty;

    /// <summary>Whether a person has acknowledged the notification.</summary>
    public bool IsRead { get; set; }

    /// <summary>Instant the notification was raised (UTC).</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Instant a person acknowledged it (UTC), when one did.</summary>
    public DateTime? ReadAt { get; set; }
}
