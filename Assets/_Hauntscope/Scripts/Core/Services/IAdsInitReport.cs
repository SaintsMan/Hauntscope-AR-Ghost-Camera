using System;

namespace Hauntscope.Core.Services
{
    // How each attempt to start the ads SDK ended: "ok", "limited" (UMP did not answer, ads started non-personalised
    // where no consent is needed), "no_consent" (the player's answer) or "error" (the consent request failed where
    // consent may be needed and will be retried). Kept apart from IAdsService so analytics can listen without a cycle.
    public interface IAdsInitReport
    {
        // The result and the attempt it came from (1 for the first).
        event Action<string, int> Reported;

        // The consent request failed or timed out: the reason (timeout, request_<code>, form_<code>) and the attempt.
        event Action<string, int> ConsentFailed;
    }
}
