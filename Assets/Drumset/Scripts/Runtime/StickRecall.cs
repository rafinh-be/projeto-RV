namespace Drumset
{
    /// <summary>
    /// Decides when a dropped stick should return to its home pose: not held, resting, and far from home
    /// for long enough. Pure timer; the caller supplies speed, distance and the time step.
    /// </summary>
    public sealed class StickRecall
    {
        private readonly float _restSeconds;
        private readonly float _minDistance;
        private readonly float _restSpeed;
        private float _resting;

        public StickRecall(float restSeconds = 2f, float minDistance = 0.75f, float restSpeed = 0.05f)
        {
            _restSeconds = restSeconds;
            _minDistance = minDistance;
            _restSpeed = restSpeed;
        }

        /// <summary>Returns true once, when the stick has rested far from home long enough.</summary>
        public bool Update(bool held, float speed, float distanceFromHome, float dt)
        {
            bool candidate = !held && speed < _restSpeed && distanceFromHome > _minDistance;
            if (!candidate)
            {
                _resting = 0f;
                return false;
            }

            if (dt > 0f) _resting += dt;
            if (_resting >= _restSeconds)
            {
                _resting = 0f;
                return true;
            }
            return false;
        }
    }
}
