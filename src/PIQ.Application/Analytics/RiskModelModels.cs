namespace PIQ.Application.Analytics;

/// <summary>What the platform held to fit on, as the API reports it (<c>WI-0140</c>).</summary>
/// <param name="Members">Members the cohort resolved to.</param>
/// <param name="MembersWithWindows">Members whose record supported at least one window.</param>
/// <param name="Observations">Rows the record supported.</param>
/// <param name="FirstWindowStart">Oldest feature window, or <c>null</c> when there is no row.</param>
/// <param name="LastWindowEnd">Newest feature window, or <c>null</c> when there is no row.</param>
/// <param name="WindowSessions">Sessions each feature window spans.</param>
/// <param name="HorizonSessions">Sessions each forward window spans.</param>
/// <param name="Absences">One line per member the record could not give a row.</param>
public sealed record RiskModelCoverageModel(
    int Members,
    int MembersWithWindows,
    int Observations,
    DateTime? FirstWindowStart,
    DateTime? LastWindowEnd,
    int WindowSessions,
    int HorizonSessions,
    IReadOnlyList<string> Absences);

/// <summary>How the rows were split into a training set and a hold-out (<c>WI-0141</c>).</summary>
/// <param name="TrainingRows">Rows the model was fitted on.</param>
/// <param name="HoldOutRows">Rows it was judged on.</param>
/// <param name="EmbargoedRows">Rows whose outcome overlaps the hold-out and belong to neither.</param>
/// <param name="HoldOutStartsOn">First forward session of the hold-out.</param>
/// <param name="TrainingEndsBy">Last forward session of any training row.</param>
public sealed record RiskModelSplitModel(
    int TrainingRows,
    int HoldOutRows,
    int EmbargoedRows,
    DateTime HoldOutStartsOn,
    DateTime TrainingEndsBy);

/// <summary>One fitted coefficient in the standardisation the model used (<c>WI-0141</c>).</summary>
/// <param name="Feature">Name of the feature.</param>
/// <param name="Coefficient">Coefficient in standardised space.</param>
/// <param name="Mean">Training mean subtracted before scaling.</param>
/// <param name="Scale">Training deviation divided out.</param>
public sealed record RiskModelCoefficientModel(
    string Feature,
    decimal Coefficient,
    decimal Mean,
    decimal Scale);

/// <summary>One hold-out band ordered by the model's own estimate (<c>WI-0141</c>).</summary>
/// <param name="Band">Label of the band.</param>
/// <param name="Rows">Rows in it.</param>
/// <param name="MeanPredicted">Mean estimate, percent.</param>
/// <param name="MeanRealised">Mean recorded forward volatility, percent.</param>
public sealed record RiskModelBucketModel(
    string Band,
    int Rows,
    decimal MeanPredicted,
    decimal MeanRealised);

/// <summary>
/// The model's estimate for one member's latest recorded window (<c>WI-0142</c>, <c>DEC-111</c>).
/// </summary>
/// <remarks>
/// <see cref="EstimatedVolatilityPercent"/> is a prediction of the <em>risk</em> over the next
/// <see cref="RiskModelModel.HorizonSessions"/> sessions, made from the last window of recorded sessions.
/// <see cref="StatedErrorPercent"/> is the hold-out mean absolute error of the model that produced it — the number a
/// reader must carry beside the estimate. The estimate is not a price target, a rating or a recommendation, and the
/// platform serves no field that claims to be one.
/// </remarks>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the member is filed under.</param>
/// <param name="AsOf">Last recorded session of the window the estimate was made from.</param>
/// <param name="WindowStart">First session of that window.</param>
/// <param name="EstimatedVolatilityPercent">Estimated annualised forward volatility, percent.</param>
/// <param name="StatedErrorPercent">Hold-out mean absolute error of the model, in the same units.</param>
/// <param name="TrailingVolatilityPercent">Trailing volatility measured in the window, percent.</param>
/// <param name="TrailingDrawdownPercent">Trailing drawdown measured in the window, percent.</param>
/// <param name="TrailingMomentumPercent">Trailing price change measured in the window, percent.</param>
public sealed record RiskModelEstimateModel(
    Guid OpportunityId,
    string Symbol,
    DateTime AsOf,
    DateTime WindowStart,
    decimal EstimatedVolatilityPercent,
    decimal? StatedErrorPercent,
    decimal TrailingVolatilityPercent,
    decimal TrailingDrawdownPercent,
    decimal TrailingMomentumPercent);

/// <summary>
/// The recorded risk-model read (<c>WI-0140</c> … <c>WI-0142</c>): what the platform held, how it split it, what the fit
/// found, how wrong it was on the hold-out, and the estimate it makes for each member's latest window.
/// </summary>
/// <param name="IsAssessable">Whether the record supported a fit and a hold-out.</param>
/// <param name="Reason">Why no estimate is served, or <c>null</c> when one is.</param>
/// <param name="Coverage">What the platform held.</param>
/// <param name="Split">How it was divided, when a fit was possible.</param>
/// <param name="Coefficients">The fitted coefficients, when a fit was possible.</param>
/// <param name="HoldOutMeanAbsoluteError">Hold-out mean absolute error, percentage points.</param>
/// <param name="HoldOutRootMeanSquaredError">Hold-out root mean squared error, percentage points.</param>
/// <param name="BaselineMeanAbsoluteError">Hold-out error of always predicting the training mean.</param>
/// <param name="HoldOutBias">Mean signed error, positive meaning the model over-stated risk.</param>
/// <param name="Buckets">The hold-out in bands ordered by the model's estimate.</param>
/// <param name="Estimates">One estimate per member whose window the model could be asked about.</param>
/// <param name="Note">What the result is and is not, or <c>null</c>.</param>
/// <param name="EvidenceFingerprint">Digest of the rows, the split, the coefficients and the penalty.</param>
/// <param name="MissingOpportunityIds">Requested identifiers with no recorded opportunity.</param>
public sealed record RiskModelModel(
    bool IsAssessable,
    string? Reason,
    RiskModelCoverageModel Coverage,
    RiskModelSplitModel? Split,
    IReadOnlyList<RiskModelCoefficientModel> Coefficients,
    decimal? HoldOutMeanAbsoluteError,
    decimal? HoldOutRootMeanSquaredError,
    decimal? BaselineMeanAbsoluteError,
    decimal? HoldOutBias,
    IReadOnlyList<RiskModelBucketModel> Buckets,
    IReadOnlyList<RiskModelEstimateModel> Estimates,
    string? Note,
    string EvidenceFingerprint,
    IReadOnlyList<Guid> MissingOpportunityIds);

/// <summary>One earlier window that resembles the asked-about window, as the API serves it (<c>WI-0143</c>).</summary>
/// <param name="WindowStart">First session of the earlier window.</param>
/// <param name="WindowEnd">Last session of the earlier window.</param>
/// <param name="PathDistance">Root-mean-square difference of the re-based paths, percentage points.</param>
/// <param name="OutcomeEnd">Last forward session the record holds after it.</param>
/// <param name="ForwardReturnPercent">Recorded forward price move, percent.</param>
/// <param name="ForwardVolatilityPercent">Recorded forward annualised volatility, percent.</param>
public sealed record RecordedAnalogueModel(
    DateTime WindowStart,
    DateTime WindowEnd,
    decimal PathDistance,
    DateTime OutcomeEnd,
    decimal ForwardReturnPercent,
    decimal ForwardVolatilityPercent);

/// <summary>The recorded analogue search of one opportunity, as the API serves it (<c>WI-0143</c>).</summary>
/// <param name="IsAssessable">Whether the record held enough earlier windows to compare.</param>
/// <param name="Reason">Why no comparison was possible, or <c>null</c>.</param>
/// <param name="WindowStart">First session of the asked-about window.</param>
/// <param name="WindowEnd">Last recorded session of it.</param>
/// <param name="WindowSessions">Sessions each window spans.</param>
/// <param name="HorizonSessions">Sessions each recorded outcome spans.</param>
/// <param name="Candidates">Earlier windows compared.</param>
/// <param name="Analogues">The nearest ones, closest first.</param>
/// <param name="MedianForwardReturnPercent">Median recorded forward move over them.</param>
/// <param name="MeanForwardVolatilityPercent">Mean recorded forward volatility over them.</param>
/// <param name="Note">What the result is and is not.</param>
/// <param name="EvidenceFingerprint">Digest of the asked-about window and every analogue.</param>
public sealed record AnalogueModel(
    bool IsAssessable,
    string? Reason,
    DateTime? WindowStart,
    DateTime? WindowEnd,
    int WindowSessions,
    int HorizonSessions,
    int Candidates,
    IReadOnlyList<RecordedAnalogueModel> Analogues,
    decimal? MedianForwardReturnPercent,
    decimal? MeanForwardVolatilityPercent,
    string Note,
    string EvidenceFingerprint);
