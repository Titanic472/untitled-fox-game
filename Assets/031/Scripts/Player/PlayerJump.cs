namespace Game031
{
    internal sealed class PlayerJump
    {
        private float buffer = -1f;
        private float grace;
        private bool canCut;

        public void Queue(float duration) => buffer = duration;

        public void ClearBuffer() => buffer = -1f;

        public void Reset()
        {
            ClearBuffer();
            grace = 0f;
            canCut = false;
        }

        public float Step(float speed, bool grounded, bool held, float dt,
            float coyoteTime, float jumpSpeed, float cutFactor)
        {
            if (grounded)
                grace = coyoteTime;

            if (buffer >= 0f && (grounded || grace > 0f))
            {
                speed = jumpSpeed;
                ClearBuffer();
                grace = 0f;
                canCut = true;
            }

            // A tap released before landing also produces a short jump.
            if (canCut && (!held || speed <= 0f))
            {
                if (speed > 0f)
                    speed *= cutFactor;
                canCut = false;
            }

            if (!grounded && grace > 0f)
                grace -= dt;
            if (buffer >= 0f)
                buffer -= dt;
            return speed;
        }
    }
}
