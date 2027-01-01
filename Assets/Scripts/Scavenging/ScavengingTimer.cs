namespace CatchUp
{
    internal sealed class ScavengingTimer
    {
        private readonly GameManager game;
        private readonly GameSessionData session;
        private bool warningStarted;

        internal ScavengingTimer(GameManager game)
        {
            this.game = game;
            session = game.Session;
        }

        internal void Tick(float delta, bool requestedExit)
        {
            if (game.IsPaused || game.State != GameState.Scavenging || session.HasDeparted)
                return;

            session.RemainingSeconds -= delta;
            if (session.RemainingSeconds <= 0f)
            {
                game.Depart(false);
                return;
            }
            if (requestedExit)
            {
                game.Depart(true);
                return;
            }

            if (!warningStarted && session.RemainingSeconds <= 10f)
            {
                warningStarted = true;
                AudioManager.Instance.CueScavengingWarning();
            }
        }
    }
}
