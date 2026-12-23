namespace TactIQ.Application.Simulation;

/// <summary>
/// The lines the event feed shows, in Azerbaijani. Names are never given a
/// case ending: a suffix has to agree with the last vowel of the name, and a
/// wrong one reads worse than a sentence built so that none is needed.
/// </summary>
public class Commentary(Random random)
{
    private string Pick(params string[] lines) => lines[random.Next(lines.Length)];

    private static string WithAssist(string line, MatchPlayer? assist) =>
        assist is null ? line : $"{line} Ötürmə: {assist.Name}.";

    public string Goal(MatchPlayer shooter, MatchPlayer? assist, string team) => WithAssist(Pick(
        $"QOL! {team}: {shooter.Name} dəqiq vurdu.",
        $"QOL! {shooter.Name} qapıçıya şans vermədi ({team}).",
        $"QOL! {team}: {shooter.Name} topu küncə göndərdi.",
        $"QOL! {shooter.Name} soyuqqanlı vurdu ({team})."), assist);

    public string Header(MatchPlayer shooter, MatchPlayer? assist, string team) => WithAssist(Pick(
        $"QOL! {team}: {shooter.Name} başla vurdu.",
        $"QOL! {shooter.Name} havada hamıdan yüksəyə qalxdı ({team})."), assist);

    public string FreeKickGoal(MatchPlayer shooter, string team) => Pick(
        $"QOL! {team}: {shooter.Name} cərimə zərbəsini birbaşa qapıya göndərdi.",
        $"QOL! {shooter.Name} cərimə zərbəsindən divarın üstündən vurdu ({team}).");

    public string PenaltyGoal(MatchPlayer shooter, string team) => Pick(
        $"QOL! {team}: {shooter.Name} penaltini dəqiq vurdu.",
        $"QOL! {shooter.Name} penaltidən səhv etmədi ({team}).");

    public string OwnGoal(MatchPlayer defender, string beneficiary) => Pick(
        $"Öz qapısına qol! {defender.Name} topu öz toruna göndərdi. Hesab {beneficiary} xeyrinə dəyişdi.",
        $"Öz qapısına qol! {defender.Name} topu uzaqlaşdırmaq istədi, amma öz qapısına vurdu.");

    public string Save(MatchPlayer shooter, MatchPlayer keeper) => Pick(
        $"{shooter.Name} vurdu, {keeper.Name} topu tutdu.",
        $"{shooter.Name} vurdu, qapıçı {keeper.Name} zərbəni dəf etdi.",
        $"{keeper.Name} yaxşı oynadı: zərbəni {shooter.Name} vurmuşdu.");

    public string Wide(MatchPlayer shooter) => Pick(
        $"{shooter.Name} vurdu, top qapıdan yan keçdi.",
        $"{shooter.Name} vurdu, top üstdən keçdi.",
        $"{shooter.Name} vurdu, amma dəqiq alınmadı.");

    public string Blocked(MatchPlayer shooter, MatchPlayer blocker) =>
        $"{shooter.Name} vurdu, {blocker.Name} zərbənin qarşısını aldı.";

    public string PenaltyAwarded(MatchPlayer offender) => Pick(
        $"Penalti! {offender.Name} cərimə meydançasında qaydanı pozdu.",
        $"Hakim penalti nöqtəsini göstərir: {offender.Name} qayda pozdu.");

    public string PenaltySaved(MatchPlayer shooter, MatchPlayer keeper) =>
        $"{shooter.Name} penaltini vurdu, {keeper.Name} topu tutdu!";

    public string PenaltyMissed(MatchPlayer shooter) =>
        $"{shooter.Name} penaltini vura bilmədi, top yan keçdi.";

    public string Yellow(MatchPlayer p) => Pick(
        $"Sarı vərəqə: {p.Name}.",
        $"{p.Name} kobud oyuna görə sarı vərəqə aldı.");

    public string SecondYellow(MatchPlayer p) =>
        $"İkinci sarı vərəqə! {p.Name} meydanı tərk edir.";

    public string StraightRed(MatchPlayer p) =>
        $"Birbaşa qırmızı vərəqə! {p.Name} meydanı tərk edir.";

    public string Injury(MatchPlayer p) => Pick(
        $"{p.Name} zədələndi.",
        $"{p.Name} yerə yıxıldı, davam edə bilmir.");

    public string Strain(MatchPlayer p) => Pick(
        $"{p.Name} heç kimlə toqquşmadan yerə oturdu, əzələsindən tutur.",
        $"{p.Name} qaçarkən dayandı, davam edə bilmir.");

    public string Substitution(MatchPlayer incoming, MatchPlayer outgoing, string team) =>
        $"Əvəzetmə ({team}): {incoming.Name} meydana çıxır, {outgoing.Name} meydanı tərk edir.";

    /// <summary>For one-off calls with no random choice to make.</summary>
    public static string SubstitutionLine(MatchPlayer incoming, MatchPlayer outgoing, string team) =>
        $"Əvəzetmə ({team}): {incoming.Name} meydana çıxır, {outgoing.Name} meydanı tərk edir.";
}
