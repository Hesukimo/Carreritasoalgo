using Unity.Netcode;

public class PlayerStatsReporter : NetworkBehaviour
{
    [Rpc(SendTo.Owner)]
    public void ReportRoundRpc(bool won, float durationSeconds, int itemHits)
    {
        if (PlayerStatsService.Instance != null)
            PlayerStatsService.Instance.RecordRound(won, durationSeconds, itemHits);
    }
}
