using TactIQ.Application.Simulation;
namespace TactIQ.Application.Live;

public interface ILiveMatchService
{
    Task<LiveStateDto> StartAsync(string userId, Guid matchId, StartLiveRequest request, CancellationToken ct = default);

    LiveStateDto? GetState(string userId, Guid matchId);

    Task<LiveStateDto> UpdateTacticsAsync(string userId, Guid matchId, TacticsUpdateRequest request, CancellationToken ct = default);

    LiveStateDto SetPaused(string userId, Guid matchId, bool paused);

    /// <summary>Switches between 1x, 2x and 4x while the match is running.</summary>
    LiveStateDto SetSpeed(string userId, Guid matchId, int speedMultiplier);
    LiveStateDto TalkAtHalfTime(string userId, Guid matchId, TalkTone tone);

    /// <summary>Plays the decisive moment the match stands at with the manager's answer.</summary>
    Task<LiveStateDto> AnswerMomentAsync(string userId, Guid matchId, MomentAnswerRequest request);

    /// <summary>Sets the manager's order of penalty takers before a shoot-out.</summary>
    LiveStateDto SetShootoutOrder(string userId, Guid matchId, ShootoutOrderRequest request);

    /// <summary>Skips to the final whistle, simulating every remaining minute at once.</summary>
    Task<LiveStateDto> FinishNowAsync(string userId, Guid matchId, CancellationToken ct = default);
}
