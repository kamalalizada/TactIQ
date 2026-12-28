using TactIQ.Application.Seasons;
using TactIQ.Application.Simulation;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Live;

public enum LiveMatchStatus
{
    Running = 0,
    Paused = 1,
    Finished = 2,
    /// <summary>Stopped after the first half for the manager's team talk.</summary>
    HalfTime = 3
}

/// <summary>A tone the manager can take at half-time, with what it tends to do.</summary>
public record TalkOptionDto(TalkTone Tone, string Label, string Hint);

public record HalfTimeTalkRequest(TalkTone Tone);

public record StartLiveRequest(
    TacticalStyle Style = TacticalStyle.Balanced,
    string Formation = "4-4-2",
    int SpeedMultiplier = 1);

public record SubstitutionRequest(Guid PlayerOutId, Guid PlayerInId);

public record TacticsUpdateRequest(
    TacticalStyle? Style,
    string? Formation,
    SubstitutionRequest? Substitution,
    TeamInstructionsDto? Instructions = null);

public record SetSpeedRequest(int SpeedMultiplier);

public record LiveEventDto(
    int Minute,
    MatchEventType EventType,
    Guid TeamId,
    string Description,
    Guid? PlayerId = null,
    Guid? AssistPlayerId = null);

/// <summary>A single broadcast frame: where the match stands right now.</summary>
/// <summary>A player as they stand in this match, not as the squad stores them.</summary>
public record LivePlayerDto(
    Guid Id,
    string Name,
    Position Position,
    /// <summary>The role the player belongs in.</summary>
    PlayerRole Role,
    /// <summary>The role being filled tonight, which may not be their own.</summary>
    PlayerRole PlayedRole,
    int ShirtNumber,
    /// <summary>Tonight's rating, already reduced if the role is not theirs.</summary>
    int Overall,
    /// <summary>Remaining stamina, 0-100, which falls as the match runs.</summary>
    int Stamina,
    bool OnPitch,
    bool SentOff,
    bool Injured,
    int YellowCards,
    /// <summary>Taken off; he cannot come back on.</summary>
    bool SubbedOff,
    double Form = 6.5,
    int Morale = 65);

public record LiveStateDto(
    Guid MatchId,
    Guid SeasonId,
    Guid CompetitionId,
    int Minute,
    LiveMatchStatus Status,
    Guid HomeTeamId,
    string HomeTeamName,
    int HomeGoals,
    Guid AwayTeamId,
    string AwayTeamName,
    int AwayGoals,
    TacticalStyle UserStyle,
    string UserFormation,
    int SubstitutionsUsed,
    int SubstitutionsRemaining,
    int SpeedMultiplier,
    /// <summary>The managed side as it stands right now, for the bench sheet.</summary>
    IReadOnlyList<LivePlayerDto> Squad,
    IReadOnlyList<LiveEventDto> Events,
    /// <summary>Both sides' numbers so far.</summary>
    TeamStatLine HomeStats,
    TeamStatLine AwayStats,
    /// <summary>How each channel is going right now.</summary>
    IReadOnlyList<LaneDuelDto> Lanes,
    /// <summary>The eleven on the pitch for each side, for drawing them.</summary>
    IReadOnlyList<PitchPlayerDto> HomePitch,
    IReadOnlyList<PitchPlayerDto> AwayPitch,
    /// <summary>The attacking moves of the minute just played, step by step.</summary>
    IReadOnlyList<PlayMoment> Moments,
    /// <summary>The managed side's instructions as they stand in this match.</summary>
    TeamInstructionsDto UserInstructions,
    /// <summary>The tones on offer while the match stands at half-time; empty otherwise.</summary>
    IReadOnlyList<TalkOptionDto>? TalkOptions = null,
    /// <summary>The talk given at half-time, once it has been.</summary>
    TalkTone? HalfTimeTalk = null,
    /// <summary>What it did for the second half, in per cent.</summary>
    int? HalfTimeTalkPercent = null,
    string? HomeTeamLogoUrl = null,
    string? AwayTeamLogoUrl = null);

/// <summary>A player on the pitch as the live view draws him.</summary>
public record PitchPlayerDto(Guid Id, string Name, int ShirtNumber, PlayerRole PlayedRole);

/// <summary>
/// One channel as it stands: the chance, in per cent, that an attack by each
/// side down it beats the other's cover. The lines change as legs tire,
/// players come on and the managers change their instructions.
/// </summary>
public record LaneDuelDto(Lane Lane, double HomeChance, double AwayChance);
