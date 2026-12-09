namespace RPG.Core
{
    /// <summary>
    /// A clock that can be pinned to a fixed step.
    ///
    /// Batchmode has no frame-rate limiter, so a frame can be 0.2 ms: the character
    /// controller crawls, the animator barely advances, and any "walk five seconds"
    /// measurement is meaningless. Probes set Manual and drive the sim themselves at
    /// 1/60 s. In normal play Manual is false and this is just Time.deltaTime.
    /// </summary>
    public static class SimClock
    {
        public static bool Manual;
        public static float Step = 1f / 60f;

        public static float Delta => Manual ? Step : UnityEngine.Time.deltaTime;
    }
}
